using System;
using System.Collections.Generic;
using DisplayKit.Elements;
using DisplayKit.Enums;
using DisplayKit.Interfaces;
using DisplayKit.Messages;
using DisplayKit.WritersReaders;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles.Spectating;

namespace DisplayKit.LabAPI.Elements;

public sealed class DisplayCanvas : StyledElement<DisplayCanvas>, IDisposable
{
    public readonly struct BatchScope : IDisposable
    {
        private readonly DisplayCanvas _canvas;

        internal BatchScope(DisplayCanvas canvas)
        {
            _canvas = canvas;
        }

        public void Dispose()
        {
            _canvas.EndBatch();
        }
    }

    private sealed class PeriodicUpdater(float interval, Action<DisplayCanvas> callback)
    {
        public float Interval { get; } = interval;

        public Action<DisplayCanvas> Callback { get; } = callback;

        public float Elapsed { get; set; }
    }

    private readonly Dictionary<int, DisplayElementBase> _elementsById = new Dictionary<int, DisplayElementBase>();

    private readonly Dictionary<int, Queue<byte[]>> _pendingPackets = new Dictionary<int, Queue<byte[]>>();

    private readonly Dictionary<int, bool> _pendingVisibility = new Dictionary<int, bool>();

    private readonly Dictionary<int, bool> _knownVisibility = new Dictionary<int, bool>();

    private readonly HashSet<int> _mirroredConnections = new HashSet<int>();

    private readonly Dictionary<uint, bool> _dummyObservers = new Dictionary<uint, bool>();

    private readonly List<PeriodicUpdater> _updaters = new List<PeriodicUpdater>();

    private int _batchDepth;

    private int _deferredAddDepth;

    private bool _autoSpawnGlobal;

    private bool _mirrorToSpectators = DisplayKitService.DefaultMirrorToSpectators;

    private Func<Player, bool>? _observerFilter;

    public override DisplayCanvas RootCanvas => this;

    public new DisplayKit.Elements.DisplayCanvas Raw { get; }

    public bool IsDestroyed { get; private set; }

    public bool AutoDestroyOnRoundRestart { get; set; } = true;

    public bool IsGlobal => _autoSpawnGlobal;

    public bool MirrorToSpectators
    {
        get
        {
            return _mirrorToSpectators;
        }
        set
        {
            SetSpectatorMirror(value);
        }
    }

    public int? SortOrder
    {
        get
        {
            return Raw.SortOrder;
        }
        set
        {
            if (Raw.SortOrder != value)
            {
                Raw.SortOrder = value;
            }
        }
    }

    public CanvasVisibility DefaultVisibility
    {
        get
        {
            return Raw.DefaultVisibility;
        }
        set
        {
            Raw.DefaultVisibility = value;
        }
    }

    public int ObserverCount => Raw.Observers.Count + _dummyObservers.Count;

    internal bool HasAnyObservers => Raw.Observers.Count > 0;

    public event Action<Player>? OnPlayerConstructed;

    public event Action<DisplayCanvas>? OnDestroyed;

    public static DisplayCanvas Create(Action<DisplayCanvas>? configure = null)
    {
        DisplayKitService.EnsureInitialized();
        DisplayCanvas canvas = new DisplayCanvas(DisplayKit.Elements.DisplayCanvas.Create());
        DisplayKitService.Register(canvas);
        configure?.Invoke(canvas);
        return canvas;
    }

    private DisplayCanvas(DisplayKit.Elements.DisplayCanvas raw)
        : base((IDisplayElement)raw, (DisplayCanvas)null, (DisplayElementBase?)null)
    {
        Raw = raw;
        StaticUnityMethods.OnLateUpdate -= raw.Update;
        ReferenceHub.OnPlayerAdded -= raw.OnPlayerAdded;
        raw.IsGloballySpawned = false;
        raw.OnPlayerCanvasConstructed += HandleRawPlayerConstructed;
        if (raw.Id.HasValue)
        {
            _elementsById[raw.Id.Value] = this;
        }
    }

    public DisplayCanvas WithSortOrder(int? sortOrder)
    {
        SortOrder = sortOrder;
        return this;
    }

    public DisplayCanvas WithDefaultVisibility(CanvasVisibility visibility)
    {
        DefaultVisibility = visibility;
        return this;
    }

    public DisplayCanvas WithSpectatorMirror(bool enabled = true)
    {
        SetSpectatorMirror(enabled);
        return this;
    }

    public DisplayCanvas PersistAcrossRounds(bool persist = true)
    {
        AutoDestroyOnRoundRestart = !persist;
        return this;
    }

    public DisplayCanvas WithAutoUpdate(float intervalSeconds, Action<DisplayCanvas> callback)
    {
        if (intervalSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException("intervalSeconds");
        }
        _updaters.Add(new PeriodicUpdater(intervalSeconds, callback));
        return this;
    }

    public BatchScope Batch()
    {
        _batchDepth++;
        return new BatchScope(this);
    }

    internal void EndBatch()
    {
        if (_batchDepth > 0)
        {
            _batchDepth--;
        }
        if (_batchDepth == 0)
        {
            Flush();
        }
    }

    public void Flush()
    {
        if (IsDestroyed || _batchDepth > 0 || Raw.Observers.Count == 0)
        {
            return;
        }
        int changes = 0;
        NetworkWriterPooled writer = null;
        Raw.CheckChanges(ref changes, ref writer);
        if (changes == 0 || writer == null)
        {
            return;
        }
        try
        {
            ArraySegment<byte> data = writer.ToArraySegment();
            WriteInt32LittleEndian(data.Array, data.Offset + 2, Raw.Id.Value);
            WriteInt32LittleEndian(data.Array, data.Offset + 6, changes);
            SendPacketToObservers(data);
        }
        finally
        {
            NetworkWriterPool.Return(writer);
        }
    }

    public DisplayCanvas SpawnGlobal()
    {
        EnsureAlive();
        _autoSpawnGlobal = true;
        _observerFilter = null;
        _mirroredConnections.Clear();
        _dummyObservers.Clear();
        Spawn(Player.ReadyList);
        return this;
    }

    public DisplayCanvas SpawnWhere(Func<Player, bool> filter)
    {
        EnsureAlive();
        _observerFilter = filter ?? throw new ArgumentNullException("filter");
        _autoSpawnGlobal = false;
        RefreshObservers();
        return this;
    }

    public void RefreshObservers()
    {
        EnsureAlive();
        if (_observerFilter == null)
        {
            return;
        }
        List<Player> toSpawn = new List<Player>();
        List<Player> toDespawn = new List<Player>();
        foreach (Player player in Player.List)
        {
            if (DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) && conn != null)
            {
                bool shouldSee = _observerFilter(player);
                bool alreadyReal = IsRealObserver(conn.connectionId);
                if (shouldSee && !alreadyReal)
                {
                    toSpawn.Add(player);
                }
                else if (!shouldSee && alreadyReal)
                {
                    toDespawn.Add(player);
                }
                continue;
            }
            ReferenceHub dummyHub = player?.ReferenceHub;
            if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
            {
                bool shouldSee2 = _observerFilter(player);
                bool alreadyDummy = _dummyObservers.ContainsKey(dummyHub.netId);
                if (shouldSee2 && !alreadyDummy)
                {
                    toSpawn.Add(player);
                }
                else if (!shouldSee2 && alreadyDummy)
                {
                    toDespawn.Add(player);
                }
            }
        }
        if (toDespawn.Count > 0)
        {
            Despawn(toDespawn);
        }
        if (toSpawn.Count > 0)
        {
            Spawn(toSpawn);
        }
    }

    public DisplayCanvas Spawn(Player player)
    {
        EnsureAlive();
        ReferenceHub dummyHub = player?.ReferenceHub;
        if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
        {
            if (!_autoSpawnGlobal && !_dummyObservers.ContainsKey(dummyHub.netId))
            {
                bool defaultVisible = DefaultVisibility == CanvasVisibility.Visible;
                _dummyObservers[dummyHub.netId] = defaultVisible;
                if (_mirrorToSpectators)
                {
                    MirrorToCurrentSpectatorsOf(dummyHub, defaultVisible);
                }
            }
            return this;
        }
        if (!DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) || conn == null)
        {
            return this;
        }
        int connId = conn.connectionId;
        if (_mirroredConnections.Remove(connId))
        {
            bool defaultVisible2 = DefaultVisibility == CanvasVisibility.Visible;
            if (!_knownVisibility.TryGetValue(connId, out var currentVisible) || currentVisible != defaultVisible2)
            {
                ApplyVisibilityToConnection(connId, conn, defaultVisible2);
            }
            if (_mirrorToSpectators && !_autoSpawnGlobal)
            {
                MirrorToCurrentSpectatorsOf(player.ReferenceHub, connId);
            }
            return this;
        }
        if (Raw.Observers.ContainsKey(connId))
        {
            return this;
        }
        if (Raw.Observers.Count > 0)
        {
            Flush();
        }
        SendConstructToConnection(conn, isMirrored: false);
        if (_mirrorToSpectators && !_autoSpawnGlobal)
        {
            MirrorToCurrentSpectatorsOf(player.ReferenceHub, connId);
        }
        return this;
    }

    public DisplayCanvas Spawn(IEnumerable<Player> players)
    {
        EnsureAlive();
        bool defaultVisible = DefaultVisibility == CanvasVisibility.Visible;
        List<(ReferenceHub, NetworkConnectionToClient)> targets = new List<(ReferenceHub, NetworkConnectionToClient)>();
        foreach (Player player in players)
        {
            ReferenceHub dummyHub = player?.ReferenceHub;
            if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
            {
                if (!_autoSpawnGlobal && !_dummyObservers.ContainsKey(dummyHub.netId))
                {
                    _dummyObservers[dummyHub.netId] = defaultVisible;
                    if (_mirrorToSpectators)
                    {
                        MirrorToCurrentSpectatorsOf(dummyHub, defaultVisible);
                    }
                }
            }
            else
            {
                if (!DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) || conn == null)
                {
                    continue;
                }
                int connId = conn.connectionId;
                if (_mirroredConnections.Remove(connId))
                {
                    if (!_knownVisibility.TryGetValue(connId, out var currentVisible) || currentVisible != defaultVisible)
                    {
                        ApplyVisibilityToConnection(connId, conn, defaultVisible);
                    }
                    if (_mirrorToSpectators && !_autoSpawnGlobal)
                    {
                        MirrorToCurrentSpectatorsOf(player.ReferenceHub, connId);
                    }
                }
                else if (!Raw.Observers.ContainsKey(connId))
                {
                    targets.Add((player.ReferenceHub, conn));
                }
            }
        }
        if (targets.Count == 0)
        {
            return this;
        }
        if (Raw.Observers.Count > 0)
        {
            Flush();
        }
        using NetworkWriterPooled writer = NetworkWriterPool.Get();
        writer.WriteUShort(NetworkMessageId<ConstructCanvasMessage>.Id);
        Raw.InternalSerialize(writer, initial: true);
        ArraySegment<byte> segment = writer.ToArraySegment();
        foreach (var item in targets)
        {
            NetworkConnectionToClient conn2 = item.Item2;
            conn2.Send(segment);
            Raw.Observers[conn2.connectionId] = ObserverStatus.Constructing;
            _knownVisibility[conn2.connectionId] = defaultVisible;
        }
        if (_mirrorToSpectators && !_autoSpawnGlobal)
        {
            foreach (var (hub, conn3) in targets)
            {
                MirrorToCurrentSpectatorsOf(hub, conn3.connectionId);
            }
        }
        return this;
    }

    public bool Despawn(Player player)
    {
        if (IsDestroyed)
        {
            return false;
        }
        ReferenceHub dummyHub = player?.ReferenceHub;
        if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
        {
            if (!_dummyObservers.Remove(dummyHub.netId))
            {
                return false;
            }
            if (_mirrorToSpectators)
            {
                UnmirrorCurrentSpectatorsOf(dummyHub);
            }
            return true;
        }
        if (!DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) || conn == null)
        {
            return false;
        }
        int connId = conn.connectionId;
        if (!IsRealObserver(connId))
        {
            return false;
        }
        DespawnConnection(connId, conn);
        if (_mirrorToSpectators)
        {
            UnmirrorCurrentSpectatorsOf(player.ReferenceHub);
            InternalSyncSpectator(player.ReferenceHub);
        }
        return true;
    }

    public void Despawn(IEnumerable<Player> players)
    {
        if (IsDestroyed)
        {
            return;
        }
        List<(ReferenceHub, NetworkConnectionToClient)> targets = new List<(ReferenceHub, NetworkConnectionToClient)>();
        List<ReferenceHub> despawnedDummies = null;
        foreach (Player player in players)
        {
            ReferenceHub dummyHub = player?.ReferenceHub;
            NetworkConnectionToClient conn;
            if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
            {
                if (_dummyObservers.Remove(dummyHub.netId))
                {
                    if (despawnedDummies == null)
                    {
                        despawnedDummies = new List<ReferenceHub>();
                    }
                    despawnedDummies.Add(dummyHub);
                }
            }
            else if (DisplayKitService.IsValidTarget(player, out conn) && conn != null)
            {
                int connId = conn.connectionId;
                if (IsRealObserver(connId) && Raw.Observers.Remove(connId))
                {
                    CleanupObserverState(connId);
                    targets.Add((player.ReferenceHub, conn));
                }
            }
        }
        if (targets.Count > 0)
        {
            using NetworkWriterPooled writer = NetworkWriterPool.Get();
            writer.WriteUShort(NetworkMessageId<DestroyCanvasMessage>.Id);
            writer.WriteInt(Raw.Id.Value);
            ArraySegment<byte> segment = writer.ToArraySegment();
            foreach (var item in targets)
            {
                item.Item2.Send(segment);
            }
        }
        if (!_mirrorToSpectators)
        {
            return;
        }
        if (despawnedDummies != null)
        {
            foreach (ReferenceHub dummyHub2 in despawnedDummies)
            {
                UnmirrorCurrentSpectatorsOf(dummyHub2);
            }
        }
        foreach (var item2 in targets)
        {
            ReferenceHub hub = item2.Item1;
            UnmirrorCurrentSpectatorsOf(hub);
        }
        foreach (var item3 in targets)
        {
            ReferenceHub hub2 = item3.Item1;
            InternalSyncSpectator(hub2);
        }
    }

    public void DespawnAll()
    {
        if (IsDestroyed)
        {
            return;
        }
        _autoSpawnGlobal = false;
        _observerFilter = null;
        _dummyObservers.Clear();
        if (Raw.Observers.Count == 0)
        {
            return;
        }
        using NetworkWriterPooled writer = NetworkWriterPool.Get();
        writer.WriteUShort(NetworkMessageId<DestroyCanvasMessage>.Id);
        writer.WriteInt(Raw.Id.Value);
        ArraySegment<byte> segment = writer.ToArraySegment();
        foreach (int connId in Raw.Observers.Keys)
        {
            if (NetworkServer.connections.TryGetValue(connId, out var conn))
            {
                conn.Send(segment);
            }
        }
        Raw.Observers.Clear();
        _mirroredConnections.Clear();
        _pendingPackets.Clear();
        _pendingVisibility.Clear();
        _knownVisibility.Clear();
    }

    public bool IsSpawnedFor(Player player)
    {
        ReferenceHub dummyHub = player?.ReferenceHub;
        if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
        {
            return _dummyObservers.ContainsKey(dummyHub.netId);
        }
        if (DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) && conn != null)
        {
            return Raw.Observers.ContainsKey(conn.connectionId);
        }
        return false;
    }

    public bool IsMirroredFor(Player player)
    {
        if (DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) && conn != null)
        {
            return _mirroredConnections.Contains(conn.connectionId);
        }
        return false;
    }

    public bool IsConstructedFor(Player player)
    {
        if (DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) && conn != null && Raw.Observers.TryGetValue(conn.connectionId, out var status))
        {
            return status == ObserverStatus.Constructed;
        }
        return false;
    }

    public bool IsVisibleFor(Player player)
    {
        ReferenceHub dummyHub = player?.ReferenceHub;
        bool dummyVisible;
        if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
        {
            return _dummyObservers.TryGetValue(dummyHub.netId, out dummyVisible) && dummyVisible;
        }
        NetworkConnectionToClient conn;
        bool visible = default(bool);
        return DisplayKitService.IsValidTarget(player, out conn) && conn != null && _knownVisibility.TryGetValue(conn.connectionId, out visible) && visible;
    }

    public List<Player> GetObservers(bool includeMirrored = false)
    {
        List<Player> result = new List<Player>(Raw.Observers.Count + _dummyObservers.Count);
        foreach (int connId in Raw.Observers.Keys)
        {
            if ((includeMirrored || !_mirroredConnections.Contains(connId)) && NetworkServer.connections.TryGetValue(connId, out var conn) && DisplayKitService.TryResolvePlayer(conn, out Player player) && player != null)
            {
                result.Add(player);
            }
        }
        foreach (uint key in _dummyObservers.Keys)
        {
            if (ReferenceHub.TryGetHubNetID(key, out var dummyHub) && Player.TryGet(dummyHub.gameObject, out Player dummyPlayer) && dummyPlayer != null)
            {
                result.Add(dummyPlayer);
            }
        }
        return result;
    }

    public void SetVisibility(bool visible)
    {
        EnsureAlive();
        if (_dummyObservers.Count > 0)
        {
            foreach (uint netId in new List<uint>(_dummyObservers.Keys))
            {
                _dummyObservers[netId] = visible;
            }
        }
        if (Raw.Observers.Count == 0)
        {
            return;
        }
        using NetworkWriterPooled writer = NetworkWriterPool.Get();
        writer.WriteUShort(NetworkMessageId<CanvasVisibilityMessage>.Id);
        writer.WriteInt(Raw.Id.Value);
        writer.WriteBool(visible);
        ArraySegment<byte> segment = writer.ToArraySegment();
        foreach (KeyValuePair<int, ObserverStatus> kvp in Raw.Observers)
        {
            _knownVisibility[kvp.Key] = visible;
            if (kvp.Value == ObserverStatus.Constructed)
            {
                if (NetworkServer.connections.TryGetValue(kvp.Key, out var conn))
                {
                    conn.Send(segment);
                }
            }
            else
            {
                _pendingVisibility[kvp.Key] = visible;
            }
        }
    }

    public bool SetVisibility(Player player, bool visible)
    {
        if (IsDestroyed)
        {
            return false;
        }
        ReferenceHub dummyHub = player?.ReferenceHub;
        if ((object)dummyHub != null && DisplayKitService.IsDummyHub(dummyHub))
        {
            if (!_dummyObservers.ContainsKey(dummyHub.netId))
            {
                return false;
            }
            _dummyObservers[dummyHub.netId] = visible;
            if (_mirrorToSpectators)
            {
                SpectatorNetworking.ForeachSpectatorOf(dummyHub, delegate (ReferenceHub specHub)
                {
                    if (DisplayKitService.IsValidHub(specHub, out NetworkConnectionToClient connection) && connection != null && _mirroredConnections.Contains(connection.connectionId))
                    {
                        ApplyVisibilityToConnection(connection.connectionId, connection, visible);
                    }
                });
            }
            return true;
        }
        if (!DisplayKitService.IsValidTarget(player, out NetworkConnectionToClient conn) || conn == null)
        {
            return false;
        }
        int connId = conn.connectionId;
        if (!ApplyVisibilityToConnection(connId, conn, visible))
        {
            return false;
        }
        if (_mirrorToSpectators && !_mirroredConnections.Contains(connId))
        {
            SpectatorNetworking.ForeachSpectatorOf(player.ReferenceHub, delegate (ReferenceHub specHub)
            {
                if (DisplayKitService.IsValidHub(specHub, out NetworkConnectionToClient connection) && connection != null && _mirroredConnections.Contains(connection.connectionId))
                {
                    ApplyVisibilityToConnection(connection.connectionId, connection, visible);
                }
            });
        }
        return true;
    }

    public void Show()
    {
        SetVisibility(visible: true);
    }

    public void Hide()
    {
        SetVisibility(visible: false);
    }

    public bool Show(Player player)
    {
        return SetVisibility(player, visible: true);
    }

    public bool Hide(Player player)
    {
        return SetVisibility(player, visible: false);
    }

    private void SetSpectatorMirror(bool enabled)
    {
        if (_mirrorToSpectators == enabled)
        {
            return;
        }
        _mirrorToSpectators = enabled;
        if (IsDestroyed || _autoSpawnGlobal)
        {
            return;
        }
        if (enabled)
        {
            foreach (int connId in new List<int>(Raw.Observers.Keys))
            {
                if (!_mirroredConnections.Contains(connId) && NetworkServer.connections.TryGetValue(connId, out var conn) && (object)conn.identity != null && ReferenceHub.TryGetHub(conn.identity.gameObject, out var hub))
                {
                    MirrorToCurrentSpectatorsOf(hub, connId);
                }
            }
            {
                foreach (KeyValuePair<uint, bool> kvp in new List<KeyValuePair<uint, bool>>(_dummyObservers))
                {
                    if (ReferenceHub.TryGetHubNetID(kvp.Key, out var dummyHub))
                    {
                        MirrorToCurrentSpectatorsOf(dummyHub, kvp.Value);
                    }
                }
                return;
            }
        }
        foreach (int connId2 in new List<int>(_mirroredConnections))
        {
            NetworkServer.connections.TryGetValue(connId2, out var conn2);
            DespawnConnection(connId2, conn2);
        }
    }

    internal void InternalHandleSpectatorTargetChanged(ReferenceHub spectatorHub, ReferenceHub? newTargetHub)
    {
        if (IsDestroyed || !_mirrorToSpectators || _autoSpawnGlobal || !DisplayKitService.IsValidHub(spectatorHub, out NetworkConnectionToClient specConn) || specConn == null)
        {
            return;
        }
        int specConnId = specConn.connectionId;
        if (IsRealObserver(specConnId))
        {
            return;
        }
        bool shouldMirror = false;
        bool targetVisible = DefaultVisibility == CanvasVisibility.Visible;
        bool dummyVisible;
        if (DisplayKitService.IsValidHub(newTargetHub, out NetworkConnectionToClient targetConn) && targetConn != null && IsRealObserver(targetConn.connectionId))
        {
            shouldMirror = true;
            if (_knownVisibility.TryGetValue(targetConn.connectionId, out var known))
            {
                targetVisible = known;
            }
        }
        else if ((object)newTargetHub != null && _dummyObservers.TryGetValue(newTargetHub.netId, out dummyVisible))
        {
            shouldMirror = true;
            targetVisible = dummyVisible;
        }
        bool isCurrentlyMirrored = _mirroredConnections.Contains(specConnId);
        if (shouldMirror && !isCurrentlyMirrored)
        {
            SpawnMirrored(specConn, targetVisible);
        }
        else if (shouldMirror && isCurrentlyMirrored)
        {
            ApplyVisibilityToConnection(specConnId, specConn, targetVisible);
        }
        else if (!shouldMirror && isCurrentlyMirrored)
        {
            DespawnConnection(specConnId, specConn);
        }
    }

    internal void InternalSyncSpectator(ReferenceHub spectatorHub)
    {
        if (!IsDestroyed && _mirrorToSpectators && !_autoSpawnGlobal && spectatorHub.roleManager.CurrentRole is SpectatorRole spectatorRole)
        {
            ReferenceHub found;
            ReferenceHub targetHub = ((spectatorRole.SyncedSpectatedNetId != 0 && ReferenceHub.TryGetHubNetID(spectatorRole.SyncedSpectatedNetId, out found)) ? found : null);
            InternalHandleSpectatorTargetChanged(spectatorHub, targetHub);
        }
    }

    internal void InternalClearMirroredFor(int connectionId)
    {
        if (!IsDestroyed && _mirroredConnections.Contains(connectionId))
        {
            NetworkServer.connections.TryGetValue(connectionId, out var conn);
            DespawnConnection(connectionId, conn);
        }
    }

    private void MirrorToCurrentSpectatorsOf(ReferenceHub targetHub, int targetConnId)
    {
        bool known;
        bool targetVisible = (_knownVisibility.TryGetValue(targetConnId, out known) ? known : (DefaultVisibility == CanvasVisibility.Visible));
        MirrorToCurrentSpectatorsOf(targetHub, targetVisible);
    }

    private void MirrorToCurrentSpectatorsOf(ReferenceHub targetHub, bool targetVisible)
    {
        SpectatorNetworking.ForeachSpectatorOf(targetHub, delegate (ReferenceHub specHub)
        {
            if (DisplayKitService.IsValidHub(specHub, out NetworkConnectionToClient connection) && connection != null && !Raw.Observers.ContainsKey(connection.connectionId))
            {
                SpawnMirrored(connection, targetVisible);
            }
        });
    }

    private void UnmirrorCurrentSpectatorsOf(ReferenceHub targetHub)
    {
        SpectatorNetworking.ForeachSpectatorOf(targetHub, delegate (ReferenceHub specHub)
        {
            if (DisplayKitService.IsValidHub(specHub, out NetworkConnectionToClient connection) && connection != null && _mirroredConnections.Contains(connection.connectionId))
            {
                DespawnConnection(connection.connectionId, connection);
            }
        });
    }

    private void SpawnMirrored(NetworkConnectionToClient specConn, bool targetVisible)
    {
        if (Raw.Observers.Count > 0)
        {
            Flush();
        }
        SendConstructToConnection(specConn, isMirrored: true);
        bool defaultVisible = DefaultVisibility == CanvasVisibility.Visible;
        if (targetVisible != defaultVisible)
        {
            ApplyVisibilityToConnection(specConn.connectionId, specConn, targetVisible);
        }
    }

    private bool IsRealObserver(int connectionId)
    {
        if (Raw.Observers.ContainsKey(connectionId))
        {
            return !_mirroredConnections.Contains(connectionId);
        }
        return false;
    }

    public DisplayElementBase? FindById(int elementId)
    {
        if (!_elementsById.TryGetValue(elementId, out DisplayElementBase element))
        {
            return null;
        }
        return element;
    }

    public T? FindById<T>(int elementId) where T : DisplayElementBase
    {
        return FindById(elementId) as T;
    }

    public void Destroy()
    {
        if (!IsDestroyed)
        {
            IsDestroyed = true;
            _autoSpawnGlobal = false;
            _mirrorToSpectators = false;
            _observerFilter = null;
            _updaters.Clear();
            MarkSubtreeRemovedAndCancelAnimations();
            DisplayKitService.Unregister(this);
            Raw.OnPlayerCanvasConstructed -= HandleRawPlayerConstructed;
            Raw.Destroy();
            _mirroredConnections.Clear();
            _dummyObservers.Clear();
            _pendingPackets.Clear();
            _pendingVisibility.Clear();
            _knownVisibility.Clear();
            _elementsById.Clear();
            this.OnDestroyed?.Invoke(this);
            this.OnDestroyed = null;
            this.OnPlayerConstructed = null;
        }
    }

    public void Dispose()
    {
        Destroy();
    }

    internal void InternalRegisterElement(DisplayElementBase element)
    {
        if (element.Id.HasValue)
        {
            _elementsById[element.Id.Value] = element;
        }
    }

    internal void BeginDeferredAdd()
    {
        _deferredAddDepth++;
    }

    internal void EndDeferredAdd(DisplayElementBase rootAdded)
    {
        if (_deferredAddDepth > 0)
        {
            _deferredAddDepth--;
        }
        if (_deferredAddDepth == 0 && !IsDestroyed && HasAnyObservers)
        {
            SendSubtreeAdded(rootAdded);
        }
    }

    internal void InternalRemoveElementSubtree(DisplayElementBase element)
    {
        if (IsDestroyed)
        {
            return;
        }
        if (element.Raw.Id.HasValue && HasAnyObservers)
        {
            using NetworkWriterPooled writer = NetworkWriterPool.Get();
            writer.WriteUShort(NetworkMessageId<RemoveElementMessage>.Id);
            writer.WriteInt(Raw.Id.Value);
            writer.WriteInt(element.Raw.Id.Value);
            SendPacketToObservers(writer.ToArraySegment());
        }
        UnregisterSubtreeIds(element);
    }

    internal void InternalUpdate(float deltaTime)
    {
        if (IsDestroyed || _updaters.Count == 0)
        {
            return;
        }
        for (int i = 0; i < _updaters.Count; i++)
        {
            PeriodicUpdater updater = _updaters[i];
            updater.Elapsed += deltaTime;
            if (updater.Elapsed >= updater.Interval)
            {
                updater.Elapsed %= updater.Interval;
                updater.Callback(this);
            }
        }
    }

    internal void InternalHandlePlayerJoined(Player player)
    {
        if (IsDestroyed)
        {
            return;
        }
        if (_autoSpawnGlobal)
        {
            if (!DisplayKitService.IsDummyHub(player.ReferenceHub))
            {
                Spawn(player);
            }
        }
        else if (_observerFilter != null && _observerFilter(player))
        {
            Spawn(player);
        }
    }

    internal void InternalHandleConnectionClosed(int? connectionId, ReferenceHub? hub)
    {
        if ((object)hub != null && _dummyObservers.Remove(hub.netId) && _mirrorToSpectators)
        {
            UnmirrorCurrentSpectatorsOf(hub);
        }
        if (connectionId.HasValue)
        {
            int connId = connectionId.Value;
            bool num = IsRealObserver(connId);
            Raw.Observers.Remove(connId);
            CleanupObserverState(connId);
            if (num && _mirrorToSpectators && (object)hub != null)
            {
                UnmirrorCurrentSpectatorsOf(hub);
            }
        }
    }

    private void SendConstructToConnection(NetworkConnectionToClient conn, bool isMirrored)
    {
        using NetworkWriterPooled writer = NetworkWriterPool.Get();
        writer.WriteUShort(NetworkMessageId<ConstructCanvasMessage>.Id);
        Raw.InternalSerialize(writer, initial: true);
        conn.Send(writer.ToArraySegment());
        Raw.Observers[conn.connectionId] = ObserverStatus.Constructing;
        _knownVisibility[conn.connectionId] = DefaultVisibility == CanvasVisibility.Visible;
        if (isMirrored)
        {
            _mirroredConnections.Add(conn.connectionId);
        }
    }

    private void DespawnConnection(int connId, NetworkConnectionToClient? conn)
    {
        if (!Raw.Observers.Remove(connId))
        {
            return;
        }
        CleanupObserverState(connId);
        if (conn == null)
        {
            return;
        }
        using NetworkWriterPooled writer = NetworkWriterPool.Get();
        writer.WriteUShort(NetworkMessageId<DestroyCanvasMessage>.Id);
        writer.WriteInt(Raw.Id.Value);
        conn.Send(writer.ToArraySegment());
    }

    private bool ApplyVisibilityToConnection(int connId, NetworkConnectionToClient conn, bool visible)
    {
        if (!Raw.Observers.TryGetValue(connId, out var status))
        {
            return false;
        }
        _knownVisibility[connId] = visible;
        if (status == ObserverStatus.Constructed)
        {
            SendVisibilityPacket(conn, visible);
        }
        else
        {
            _pendingVisibility[connId] = visible;
        }
        return true;
    }

    private void SendSubtreeAdded(DisplayElementBase element)
    {
        if (element.IsRemoved || !element.Raw.Id.HasValue)
        {
            return;
        }
        int? parentId = element.Raw.Parent?.Id;
        if (parentId.HasValue)
        {
            using (NetworkWriterPooled writer = NetworkWriterPool.Get())
            {
                writer.WriteUShort(NetworkMessageId<AddElementMessage>.Id);
                writer.WriteInt(Raw.Id.Value);
                writer.WriteInt(parentId.Value);
                element.Raw.SetDirty(1uL, value: true, notNullable: true);
                writer.WriteElement(element.Raw);
                SendPacketToObservers(writer.ToArraySegment());
            }
            element.Raw.ResetDirty();
            for (int i = 0; i < element.Children.Count; i++)
            {
                SendSubtreeAdded(element.Children[i]);
            }
        }
    }

    private void UnregisterSubtreeIds(DisplayElementBase element)
    {
        if (element.Raw.Id.HasValue)
        {
            int id = element.Raw.Id.Value;
            _elementsById.Remove(id);
            Raw.IdToElement.Remove(id);
        }
        for (int i = 0; i < element.Children.Count; i++)
        {
            UnregisterSubtreeIds(element.Children[i]);
        }
    }

    private void HandleRawPlayerConstructed(NetworkConnectionToClient conn)
    {
        if (IsDestroyed)
        {
            return;
        }
        int connId = conn.connectionId;
        if (_pendingPackets.TryGetValue(connId, out Queue<byte[]> queue))
        {
            while (queue.Count > 0)
            {
                conn.Send(new ArraySegment<byte>(queue.Dequeue()));
            }
            _pendingPackets.Remove(connId);
        }
        if (_pendingVisibility.TryGetValue(connId, out var desiredVisible))
        {
            _pendingVisibility.Remove(connId);
            SendVisibilityPacket(conn, desiredVisible);
            _knownVisibility[connId] = desiredVisible;
        }
        if (DisplayKitService.TryResolvePlayer(conn, out Player player) && player != null)
        {
            this.OnPlayerConstructed?.Invoke(player);
        }
    }

    private void SendPacketToObservers(ArraySegment<byte> data)
    {
        byte[] copyForConstructing = null;
        foreach (KeyValuePair<int, ObserverStatus> kvp in Raw.Observers)
        {
            if (kvp.Value == ObserverStatus.Constructed)
            {
                if (NetworkServer.connections.TryGetValue(kvp.Key, out var conn))
                {
                    conn.Send(data);
                }
                continue;
            }
            if (copyForConstructing == null)
            {
                copyForConstructing = CopySegment(data);
            }
            if (!_pendingPackets.TryGetValue(kvp.Key, out Queue<byte[]> queue))
            {
                queue = new Queue<byte[]>();
                _pendingPackets[kvp.Key] = queue;
            }
            queue.Enqueue(copyForConstructing);
        }
    }

    private void SendVisibilityPacket(NetworkConnectionToClient conn, bool visible)
    {
        using NetworkWriterPooled writer = NetworkWriterPool.Get();
        writer.WriteUShort(NetworkMessageId<CanvasVisibilityMessage>.Id);
        writer.WriteInt(Raw.Id.Value);
        writer.WriteBool(visible);
        conn.Send(writer.ToArraySegment());
    }

    private void CleanupObserverState(int connectionId)
    {
        _mirroredConnections.Remove(connectionId);
        _pendingPackets.Remove(connectionId);
        _pendingVisibility.Remove(connectionId);
        _knownVisibility.Remove(connectionId);
    }

    private static byte[] CopySegment(ArraySegment<byte> segment)
    {
        byte[] copy = new byte[segment.Count];
        Buffer.BlockCopy(segment.Array, segment.Offset, copy, 0, segment.Count);
        return copy;
    }

    private static void WriteInt32LittleEndian(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
        buffer[offset + 2] = (byte)(value >> 16);
        buffer[offset + 3] = (byte)(value >> 24);
    }
}
