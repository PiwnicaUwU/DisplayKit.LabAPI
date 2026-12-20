# DisplayKit.LabAPI

Build responsive, Flexbox-based HUDs, panels, progress bars, animations, and toast notifications without dealing directly with low-level network synchronization or manual observer tracking.

---

## Features

- **Fluent Builder API** - Chainable styling, layout, and child-element construction (`WithBox`, `WithRow`, `WithColumn`, `WithText`, `WithProgressBar`, `WithSpacer`, `WithDivider`).
- **Automatic Lifecycle Management** - `DisplayKitService` initializes automatically on the first `Create*()` call. Canvases clean up automatically on round restart by default (opt out via `.PersistAcrossRounds(true)`).
- **Network Optimization** - Built-in state deduplication prevents redundant packets when assigning identical text or styles, and `canvas.Batch()` bundles multiple updates into a single network packet.
- **Smart Observer & State Handling** - Automatically queues style/visibility updates while a client is still in the `Constructing` state. Supports global canvases, per-player `Spawn`/`Despawn`, and predicate-based observers (`SpawnWhere` + `RefreshObservers`).
- **Styling Primitives** - Ergonomic helpers for units (`UiLength`), colors & glassmorphism presets (`UiColor`), spacing (`UiEdges`), screen anchors (`UiAnchor`), and reusable style templates (`UiStyle`).
- **Built-in Animations** - Tweening, delays, easing functions, and fluent extensions (`FadeIn`, `FadeOut`, `FadeTo`, `ScaleTo`, `After`) synced at a configurable rate (`DisplayAnimator.SyncRateHz`, default `20 Hz`).
- **Ready-to-Use Components** - Includes `ProgressBar`, `CardPanel`, and `ToastManager` out of the box.

---

## Requirements

- **[LabApiExtensions](https://github.com/KadavasKingdom/LabApiExtensions)**

---

## Installation

1. Clone or add `DisplayKit.LabAPI` to your solution (or build and reference `DisplayKit.LabAPI.dll`).
2. Add the required namespaces to your plugin files:

```csharp
using DisplayKit.Enums;
using DisplayKit.LabAPI;
using DisplayKit.LabAPI.Animation;
using DisplayKit.LabAPI.Components;
using DisplayKit.LabAPI.Elements;
using DisplayKit.LabAPI.Styling;
using LabApi.Features.Wrappers;
using UnityEngine;
using UnityEngine.UIElements;
```

---

## Quick Start

### Creating a Player HUD

```csharp
DisplayText statusText = null!;
ProgressBar bar = null!;

DisplayCanvas hud = DisplayKitService.CreateFor(player, c => c
    .WithSortOrder(10)
    .FullScreen()
    .WithBox(panel => panel
        .Anchor(UiAnchor.BottomLeft, 24.Px(), 24.Px())
        .Column()
        .Width(280.Px())
        .Padding(12.Px(), 16.Px())
        .Background(UiColor.GlassPanel)
        .Border(1f, UiColor.GlassBorder, 10.Px())
        .WithText(out statusText, "READY", t => t
            .Font(FontType.RobotoBold)
            .FontSize(14f)
            .Color(Color.white)
            .MarginBottom(8.Px()))
        .WithProgressBar(out bar, 1f, b => b
            .WithSize(UiLength.Full, 14.Px())
            .WithColors(UiColor.AccentGreen)
            .WithPercentageLabel())));
```

### Batching Updates & Auto-Update

Always wrap multi-property updates in `canvas.Batch()` so all changes are flushed in a single network packet:

```csharp
hud.WithAutoUpdate(0.5f, canvas =>
{
    using var _ = canvas.Batch();
    statusText.Text("ACTIVE");
    bar.AnimateTo(0.65f, duration: 0.25f, Easing.EaseOutQuad);
});
```

### Toast Notifications

```csharp
ToastManager toasts = ToastManager.CreateFor(player, UiAnchor.TopRight, sortOrder: 500);
toasts.MaxVisible = 4;

toasts.Show("Objective Complete", "Generator #2 is now online.", ToastKind.Success, duration: 4f);
```

---

## Core Concepts & Best Practices

1. **Always call `.FullScreen()` on root canvases** - Anchors (`UiAnchor`) and absolute positioning resolve relative to the root canvas dimensions.
2. **Use `using var _ = canvas.Batch();`** - When updating multiple elements or style properties at once (e.g., inside `WithAutoUpdate` or event handlers), batching avoids sending separate packets per property.
3. **Deduplication is automatic** - Setting a text or style property to its current value is a no-op and produces no network traffic.
4. **Round restart cleanup** - Canvases have `AutoDestroyOnRoundRestart = true` by default. Call `.PersistAcrossRounds(true)` if a canvas should survive round restarts.

---

## API Reference

### `DisplayKitService` (`DisplayKit.LabAPI`)

Central entry point for creating and tracking active canvases.

| Member | Description |
| :--- | :--- |
| `ActiveCanvases` | Read-only list of all currently active `DisplayCanvas` instances. |
| `Initialize()` / `Shutdown()` | Manual lifecycle control (auto-initializes on first `Create*()`). |
| `Create(configure?)` | Creates a canvas without spawning it for any players yet. |
| `CreateGlobal(configure?)` | Creates a canvas spawned globally for all current and future players. |
| `CreateFor(player, configure?)` | Creates a canvas spawned for a specific `Player`. |
| `TryGetCanvas(canvasId, out canvas)` | Looks up an active canvas by its numeric ID. |
| `DestroyAll()` | Destroys all active canvases. |

---

### `DisplayCanvas` (`DisplayKit.LabAPI.Elements`)

Inherits from `StyledElement<DisplayCanvas>` and implements `IDisposable`.

- **Configuration:** `SortOrder`, `DefaultVisibility`, `AutoDestroyOnRoundRestart`, `WithSortOrder(int?)`, `WithDefaultVisibility(CanvasVisibility)`, `PersistAcrossRounds(bool)`, `WithAutoUpdate(float intervalSeconds, Action<DisplayCanvas> callback)`
- **Synchronization:** `Batch()` (returns `BatchScope`), `Flush()`
- **Observers & Spawning:** `SpawnGlobal()`, `SpawnWhere(Func<Player, bool> filter)`, `RefreshObservers()`, `Spawn(Player / IEnumerable<Player>)`, `Despawn(Player / IEnumerable<Player>)`, `DespawnAll()`, `IsSpawnedFor(Player)`, `IsConstructedFor(Player)`, `IsVisibleFor(Player)`, `GetObservers()`, `ObserverCount`, `IsGlobal`
- **Visibility:** `Show()`, `Hide()`, `SetVisibility(bool)`, `Show(Player)`, `Hide(Player)`, `SetVisibility(Player, bool)`
- **Lookup & Lifecycle:** `FindById(int)`, `FindById<T>(int)`, `Destroy()`, `Dispose()`, `IsDestroyed`
- **Events:** `OnPlayerConstructed` (`Action<Player>`), `OnDestroyed` (`Action<DisplayCanvas>`)

---

### Elements (`DisplayKit.LabAPI.Elements`)

- **`DisplayElementBase`** (base for `DisplayCanvas`, `DisplayBox`, `DisplayText`):
  - Tree & metadata: `RootCanvas`, `Parent`, `Children`, `Id`, `Name`, `Tag`, `IsRemoved`
  - Child creation: `AddBox(...)`, `AddRow(...)`, `AddColumn(...)`, `AddText(...)`, `AddSpacer(grow)`, `AddDivider(color?, thickness, vertical)`, `AddComponent<TComponent>(factory)`
  - Query & removal: `Find(name)`, `Find<T>(name)`, `Remove()`, `ClearChildren()`
- **`DisplayText`**:
  - `Content` (`get`/`set`), `Text(string)`, `ClearText()`, `Color(Color)`, `Color(string hex)`

---

### Fluent Styling (`StyledElement<TSelf>`)

All methods return `TSelf` and work on `DisplayCanvas`, `DisplayBox`, and `DisplayText`:

- **Meta & Inline Children:** `Named`, `WithTag`, `Apply(UiStyle)`, `Configure`, `If(condition, whenTrue, whenFalse?)`, `WithBox`, `WithRow`, `WithColumn`, `WithText`, `WithSpacer`, `WithDivider`, `WithProgressBar`
- **Display:** `Opacity`, `Display`, `Collapsed`, `Visibility`, `Visible`, `Hidden`, `Overflow`
- **Position & Anchors:** `Position`, `Absolute`, `Relative`, `Top`, `Bottom`, `Left`, `Right`, `Inset`, `Anchor(UiAnchor, offsetX?, offsetY?)`, `FullScreen`
- **Sizing:** `Width`, `Height`, `Size`, `FullWidth`, `FullHeight`, `FullSize`, `MinWidth`, `MinHeight`, `MaxWidth`, `MaxHeight`
- **Flexbox:** `FlexDirection`, `Row`, `RowReverse`, `Column`, `ColumnReverse`, `FlexWrap`, `FlexGrow`, `FlexShrink`, `FlexBasis`, `Flex`, `AlignItems`, `JustifyContent`, `AlignSelf`, `AlignContent`, `CenterContent`
- **Spacing:** `Margin`, `MarginTop/Bottom/Left/Right`, `Padding`, `PaddingTop/Bottom/Left/Right`
- **Background & Borders:** `Background`, `BorderColor`, `BorderTop/Bottom/Left/RightColor`, `BorderWidth`, `BorderTop/Bottom/Left/RightWidth`, `BorderRadius`, `BorderTopLeft/TopRight/BottomLeft/BottomRightRadius`, `Rounded(px)`, `Border(width, color, radius?)`
- **Transforms:** `TransformOrigin`, `Translate`, `Scale`, `Rotate`
- **Typography** *(inherited down the UI Toolkit tree)*: `Font(FontType)`, `FontStyle`, `Bold`, `Italic`, `BoldItalic`, `TextAlign`, `TextWrap`, `TextOverflow`, `FontSize`, `LetterSpacing`, `WordSpacing`, `ParagraphSpacing`, `TextColor`, `TextOutlineColor`, `TextShadow`

---

### Styling Helpers (`DisplayKit.LabAPI.Styling`)

- **`UiLength`**: `Auto`, `None`, `Initial`, `Null`, `Zero`, `Full` (`100%`), `Half` (`50%`), plus `int`/`float` extensions: `.Px()`, `.Percent()`, `.PxLength()`, `.PercentLength()`.
- **`UiEdges`**: `UiEdges.All(v)`, `UiEdges.Symmetric(v, h)`, `UiEdges.Only(top, right, bottom, left)`.
- **`UiColor`**:
  - Presets: `Transparent`, `GlassDark`, `GlassPanel`, `GlassBorder`, `AccentBlue`, `AccentGreen`, `AccentAmber`, `AccentRed`, `TextMuted`
  - Factories & extensions: `Black(alpha)`, `White(alpha)`, `Rgb(r, g, b)`, `Rgba(r, g, b, a)`, `Hex("#RRGGBB" / "#RRGGBBAA")`, `color.WithAlpha(a)`
- **`UiAnchor`**: `TopLeft`, `TopCenter`, `TopRight`, `MiddleLeft`, `MiddleCenter`, `MiddleRight`, `BottomLeft`, `BottomCenter`, `BottomRight`, `StretchTop`, `StretchBottom`, `StretchLeft`, `StretchRight`, `FullScreen`.
- **`UiStyle`**: Reusable style definitions via `UiStyle.Create(el => ...)`, `style.Combine(other)`, and `element.Apply(style)`.

---

### Animations (`DisplayKit.LabAPI.Animation`)

- **`DisplayAnimator`**: `SyncRateHz` (default `20f`), `Tween(target, channel, duration, onUpdate, easing?, onComplete?)`, `Delay(target, seconds, callback, channel?)`, `Cancel(target, channel)`, `CancelAll(target)`.
- **`Easing`**: `Linear`, `EaseInQuad`, `EaseOutQuad`, `EaseInOutQuad`, `EaseInCubic`, `EaseOutCubic`, `EaseInOutCubic`, `EaseOutSine`, `EaseOutBack`.
- **Fluent Extensions** (on `StyledElement<TSelf>`):
  - `FadeTo(targetOpacity, duration, easing?, onComplete?)`
  - `FadeIn(duration = 0.25f, easing?, onComplete?)`
  - `FadeOut(duration = 0.25f, removeOnComplete = false, easing?, onComplete?)`
  - `ScaleTo(targetScale, duration, easing?, onComplete?)`
  - `After(delaySeconds, action)`

---

### Built-in Components (`DisplayKit.LabAPI.Components`)

- **`ProgressBar`** - `new ProgressBar(parent, initialProgress = 0f, vertical = false)` or `.WithProgressBar(out bar, ...)`
  - Properties: `Root`, `Fill`, `Label`, `Progress`
  - Methods: `WithColors(fillColor, trackColor?)`, `WithSize(width, height)`, `WithPercentageLabel(formatter?, fontSize = 12f)`, `SetProgress(value)`, `AnimateTo(targetValue, duration = 0.25f, easing?)`
- **`CardPanel`** - `new CardPanel(parent, title, subtitle?, accentColor?)`
  - Properties: `Root`, `Header`, `Title`, `Subtitle`, `Body`
  - Methods: `ConfigureBody(Action<DisplayBox>)`
- **`ToastManager`**
  - Factories: `ToastManager.CreateGlobal(anchor = UiAnchor.TopRight, sortOrder = 500)`, `ToastManager.CreateFor(player, anchor = UiAnchor.TopRight, sortOrder = 500)`
  - Members: `MaxVisible` (default `4`), `Show(title, message, kind = ToastKind.Info, duration = 4f)`, `Destroy()`
  - `ToastKind`: `Info`, `Success`, `Warning`, `Error`

---

### Base Enums (`DisplayKit.Enums`)

- **`CanvasVisibility`**: `Hidden`, `Visible`
- **`FontType`**: `Default`, `LiberationSans`, `Roboto*` (`Regular`, `Italic`, `Bold`, `BoldItalic`, `Light`, `LightItalic`, `Medium`, `MediumItalic`, `Thin`, `ThinItalic`), and `RobotoMono*` (same weights/styles).
