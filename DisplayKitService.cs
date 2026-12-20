using System;
using System.Collections.Generic;
using CentralAuth;
using DisplayKit.LabAPI.Animation;
using DisplayKit.LabAPI.Elements;
using LabApi.Events;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles.Spectating;
using UnityEngine;

namespace DisplayKit.LabAPI;

public static class DisplayKitService
{
    private static readonly List<DisplayCanvas> ActiveList = new List<DisplayCanvas>();

    private static readonly Dictionary<int, DisplayCanvas> ById = new Dictionary<int, DisplayCanvas>();

    private static bool _initialized;

    public static IReadOnlyList<DisplayCanvas> ActiveCanvases => ActiveList;

    public static bool DefaultMirrorToSpectators { get; set; } = true;

    public static void Initialize()
    {
        if (!_initialized)
        {
            _initialized = true;
            StaticUnityMethods.OnUpdate += OnUnityUpdate;
            StaticUnityMethods.OnLateUpdate += OnUnityLateUpdate;
            PlayerEvents.Joined += new LabEventHandler<PlayerJoinedEventArgs>(OnPlayerJoined);
            PlayerEvents.Left += new LabEventHandler<PlayerLeftEventArgs>(OnPlayerLeft);
            PlayerEvents.ChangedRole += new LabEventHandler<PlayerChangedRoleEventArgs>(OnPlayerChangedRole);
            SpectatorRole.OnServerSpectatorChanged += OnServerSpectatorChanged;
            ServerEvents.RoundRestarted += new LabEventHandler(OnRoundRestarted);
        }
    }

    public static void Shutdown()
    {
        if (_initialized)
        {
            DestroyAll();
            DisplayAnimator.CancelAll();
            StaticUnityMethods.OnUpdate -= OnUnityUpdate;
            StaticUnityMethods.OnLateUpdate -= OnUnityLateUpdate;
            PlayerEvents.Joined -= new LabEventHandler<PlayerJoinedEventArgs>(OnPlayerJoined);
            PlayerEvents.Left -= new LabEventHandler<PlayerLeftEventArgs>(OnPlayerLeft);
            PlayerEvents.ChangedRole -= new LabEventHandler<PlayerChangedRoleEventArgs>(OnPlayerChangedRole);
            SpectatorRole.OnServerSpectatorChanged -= OnServerSpectatorChanged;
            ServerEvents.RoundRestarted -= new LabEventHandler(OnRoundRestarted);
            _initialized = false;
        }
    }

    public static DisplayCanvas Create(Action<DisplayCanvas>? configure = null)
    {
        return DisplayCanvas.Create(configure);
    }

    public static DisplayCanvas CreateGlobal(Action<DisplayCanvas>? configure = null)
    {
        DisplayCanvas displayCanvas = DisplayCanvas.Create(configure);
        displayCanvas.SpawnGlobal();
        return displayCanvas;
    }

    public static DisplayCanvas CreateFor(Player player, Action<DisplayCanvas>? configure = null)
    {
        DisplayCanvas displayCanvas = DisplayCanvas.Create(configure);
        displayCanvas.Spawn(player);
        return displayCanvas;
    }

    public static bool TryGetCanvas(int canvasId, out DisplayCanvas? canvas)
    {
        return ById.TryGetValue(canvasId, out canvas);
    }

    public static void DestroyAll()
    {
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            ActiveList[i].Destroy();
        }
    }

    internal static void Register(DisplayCanvas canvas)
    {
        EnsureInitialized();
        ActiveList.Add(canvas);
        if (canvas.Id.HasValue)
        {
            ById[canvas.Id.Value] = canvas;
        }
    }

    internal static void Unregister(DisplayCanvas canvas)
    {
        ActiveList.Remove(canvas);
        if (canvas.Id.HasValue)
        {
            ById.Remove(canvas.Id.Value);
        }
    }

    internal static void EnsureInitialized()
    {
        if (!_initialized)
        {
            Initialize();
        }
    }

    internal static bool IsValidTarget(Player? player, out NetworkConnectionToClient? connection)
    {
        return IsValidHub(player?.ReferenceHub, out connection);
    }

    internal static bool IsValidHub(ReferenceHub? hub, out NetworkConnectionToClient? connection)
    {
        connection = null;
        if ((object)hub == null || hub.Mode != ClientInstanceMode.ReadyClient)
        {
            return false;
        }
        connection = hub.connectionToClient;
        return connection != null;
    }

    internal static bool IsDummyHub(ReferenceHub? hub)
    {
        if ((object)hub != null)
        {
            return hub.Mode == ClientInstanceMode.Dummy;
        }
        return false;
    }

    internal static bool TryResolvePlayer(NetworkConnectionToClient? connection, out Player? player)
    {
        player = null;
        if ((object)connection?.identity == null)
        {
            return false;
        }
        if (!ReferenceHub.TryGetHub(connection.identity.gameObject, out var hub))
        {
            return false;
        }
        return Player.TryGet(hub.gameObject, out player);
    }

    private static void OnUnityUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        DisplayAnimator.Tick(dt);
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            if (i < ActiveList.Count)
            {
                ActiveList[i].InternalUpdate(dt);
            }
        }
    }

    private static void OnUnityLateUpdate()
    {
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            if (i < ActiveList.Count)
            {
                ActiveList[i].Flush();
            }
        }
    }

    private static void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        if (ev.Player == null)
        {
            return;
        }
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            if (i < ActiveList.Count)
            {
                ActiveList[i].InternalHandlePlayerJoined(ev.Player);
            }
        }
    }

    private static void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
        ReferenceHub hub = ev.Player?.ReferenceHub;
        NetworkConnectionToClient conn = hub?.connectionToClient;
        if ((object)hub == null && conn == null)
        {
            return;
        }
        int? connId = conn?.connectionId;
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            if (i < ActiveList.Count)
            {
                ActiveList[i].InternalHandleConnectionClosed(connId, hub);
            }
        }
    }

    private static void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev)
    {
        if (!IsValidTarget(ev.Player, out NetworkConnectionToClient conn) || conn == null)
        {
            return;
        }
        if (ev.Player.Role.GetRoleBase() is SpectatorRole)
        {
            ReferenceHub hub = ev.Player.ReferenceHub;
            for (int i = ActiveList.Count - 1; i >= 0; i--)
            {
                if (i < ActiveList.Count)
                {
                    ActiveList[i].InternalSyncSpectator(hub);
                }
            }
            return;
        }
        int connId = conn.connectionId;
        for (int i2 = ActiveList.Count - 1; i2 >= 0; i2--)
        {
            if (i2 < ActiveList.Count)
            {
                ActiveList[i2].InternalClearMirroredFor(connId);
            }
        }
    }

    private static void OnServerSpectatorChanged(ReferenceHub spectatorHub, ReferenceHub? newTargetHub)
    {
        if (!IsValidHub(spectatorHub, out NetworkConnectionToClient _))
        {
            return;
        }
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            if (i < ActiveList.Count)
            {
                ActiveList[i].InternalHandleSpectatorTargetChanged(spectatorHub, newTargetHub);
            }
        }
    }

    private static void OnRoundRestarted()
    {
        DisplayAnimator.CancelAll();
        for (int i = ActiveList.Count - 1; i >= 0; i--)
        {
            if (i < ActiveList.Count && ActiveList[i].AutoDestroyOnRoundRestart)
            {
                ActiveList[i].Destroy();
            }
        }
    }
}
