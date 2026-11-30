# Changelog

## 0.10.0 — 2026-11-30

Every built-in control shows hover, press and disabled the same way, and alarms use one look for every priority. Existing screens change look: hover and press on every control, disabled controls, the fill of checked boxes and similar marks, and alarm banners and chips.

### Added

- Theme tokens `alarm-chip` and `alarm-chip-fg`: the priority chip on `DvAlarmBanner`. Every built-in theme uses a white chip with dark letters (`#ffffff`, `#111827`); a theme made from scratch with `new DvTheme(...)` defines them too.

### Changed

- One rule for hover and press on every built-in control: buttons of every variant (latching too), segment, list and tree items, tabs, expander headers, the check box and radio box, the toggle track, the slider and knob handle, grid rows and dropdown rows (hover) and keyboard keys (press). Hover lays the text color of that face over it at `overlay.hover`, press lays black at `overlay.press`; the border, text and shape stay. A press now shows on every button on a touch screen. The per-class `:hover`/`:press` rules of the built-in sheet are gone; an element or theme sheet with its own `hover-style`/`press-style` or `.x:hover`/`.x:press` is still drawn as written.
- Disabled elements keep their normal look and are dimmed once to `opacity.disabled` together with everything inside them, instead of per-control disabled colors. `disabled-style` still replaces the look. A disabled read-only input shows no dashed border.
- The danger button (and the `danger` grid button cell) is filled with `alarm-critical` and white `alarm-critical-fg` text, like the primary button is filled, instead of a pale red face with a red border and red text.
- Everything that puts `primary-fg` on a fill now fills with `primary-press`, like the primary button: checked boxes, grid check cells and primary button cells, done step dots, strong-selected segment, list and tree items, select box rows, the picker and filter OK buttons and the keyboard's done key. On `Dark` these were light blue under white text (2.54:1).
- `primary-hover` and `grid-row-hover` are no longer used by built-in drawing (the state layer replaces them); they stay in every theme for your own styles.
- `DvWidgetContext.StateOverlay` presses with black at `overlay.press` (it used the text color) and leaves a disabled widget's fill unchanged, since the painter dims the whole element.
- `DvSelectBox` rows are buttons, so they show hover and press like every other control.
- `Light`: `text-muted` is `#5f6f85`, so muted text on the page background reads at 4.5:1.
- Alarm text is white for every priority in every built-in theme: `alarm-major-fg` is `#ffffff` in all four themes and `alarm-minor-fg` in `Carbon`. `alarm-minor` is `#2563eb` in `Light` and `Dark`, and `alarm-major` in `Graphite` is the same amber as `Light` and `Dark` (`#f59e0b`).
- `DvAlarmList` priority chips draw their text over an outline in a darker shade of the chip color, so white text stays readable on amber.
- The priority chip on `DvAlarmBanner` is the same chip for every priority (`alarm-chip` fill, `alarm-chip-fg` letters) instead of the inverted `alarm-*-fg` fill, which made the major chip dark and the others light.

## 0.9.6 — 2026-11-30

Text without a color now follows the theme. One look change for existing screens: an element with no `color` (from a class, `style` or state style) draws in the theme's `token(text)` instead of a fixed `#222222`.

### Changed

- The default text color is the theme's `token(text)`, so a bare `<DvLabel>` or a plain `<DvButton>` is readable on the dark default theme. `color` is still not inherited from the parent, and an unreadable `color` value now leaves `token(text)`.

### Fixed

- `DvWidgetContext.TextColor` returned the theme's text color for an element whose `color` was set to `#222222` on purpose; it now returns the set color.

## 0.9.5 — 2026-11-27

Lines, arrows, polygons and ellipses for any screen, colored by the theme and by values. One API change: `ComputedStyle.BorderDashed` becomes `ComputedStyle.BorderStyle`; markup is unchanged.

### Added

- Shapes for any screen: `DvPolyline` (a line or polyline, arrow heads with `arrow`, line ends with `cap`), `DvPolygon` (closed) and `DvEllipse`, placed by `points` in px from the box's top-left. Their fill and outline are the style keys `background` and `border` (also as attributes of the same names, lowest priority), so they take theme tokens, bindings, classes, state styles and transitions. Only the drawn shape is pressed (`dvml-widgets.md` → Shapes).
- Style keys `border-width` and `border-color`, and `border-style: dotted` (also inside `border`), for every element.
- DVML020 also reports a literal `grid-row` `grid-col` `row-span` `col-span` value that is not a whole number from 1 to 1000 (`grid-row="2.5"`); at run time such a value is ignored with a Trace warning.

### Changed

- `ComputedStyle.BorderDashed` is replaced by `ComputedStyle.BorderStyle` (`BorderLine.Solid`, `Dashed`, `Dotted`).

### Documentation

- Grid placement docs checked against the code: a full row for a row-only child (column 1, overlapping), hidden children taking no cell, unreadable values keeping the value under them, `auto / N` not supported, gaps kept around empty `auto` tracks, component instances passing the cell attributes one by one, `DvRepeat` as a grid with bound cells, state styles not moving a child, and turning a pointer into a cell with `HitTester.TryGetDrawnRect` and the grid's scroll offset; unsupported CSS grid features in `llm-rules.md`; the `grid-row`/`grid-column` Trace warning in `dvml-diagnostics.md`; a question → page line in `llms.txt`.

## 0.9.4 — 2026-11-27

### Fixed

- A grid with no children now has its tracks: `LayoutBox.GridTracks` was `null` for an empty grid (the layout skipped the grid step when there were no children), so a screen editor could not draw the cells of a grid it had just placed.

## 0.9.3 — 2026-11-27

Grid children can name their cell and span rows or columns. One layout change for existing screens: grid template tracks stay even when empty, so a grid with more `rows` than children now keeps the empty rows.

### Added

- Grid cell placement: a child of a grid (`DvGrid`, `display:grid`) takes a cell with style `grid-row`/`grid-column` (as CSS: `3`, `2 / span 2`, `2 / 4`, `span 2`) or the common attributes `grid-row` `grid-col` `row-span` `col-span`. Lines count from 1. Children without a cell are placed in order and skip taken cells; placing past the template adds `auto` tracks; children given the same cell overlap. Component instances pass these attributes to their root (`dvml-layout.md` → Grid placement and spans).
- For screen editors: `LayoutBox.GridTracks` (every column and row track of a grid box, empty ones included, as `GridTrack(Start, Size)` from the box's top-left) and `LayoutBox.GridArea` (the cell a grid child occupies, from 1, also when placed automatically).

### Changed

- Grid tracks in the template stay even when no child is in them: `rows="1fr 1fr 1fr"` with one child still makes three rows (before, only rows with children were made).

## 0.9.2 — 2026-11-27

Devinno screens in WPF windows, and window title bars and menus that match the theme. Nothing changes for existing apps: `Devinno.UI.Wpf` is a new package and `ThemeWindow` is off unless turned on.

### Added

- New package `Devinno.UI.Wpf`: `ViewControl` puts a `DvApp` in a WPF window with the same members as the WinForms control (`App`, `TouchMode`, `ThemeWindow`, `MarkUpdated`, `MarkRepaint`, `HandlerError`). It paints with the CPU into a `WriteableBitmap` at the monitor's pixel density (no GPU mode), edits through a WPF `TextBox`/`PasswordBox` over the field (OS IME), and closes the app when its window closes. `ThemeWindow` colors the title bar and adds theme-colored styles for `Menu`, `ContextMenu`, `ToolBar` and `StatusBar`. Targets `net9.0-windows10.0.19041.0` (`dvml-app.md` → ViewControl (WPF)). Demo: `samples/Devinno.UI.Demo.Wpf`.
- `ViewControl.ThemeWindow` (Devinno.UI.WinForms): the form's title bar and border, and the app's WinForms menus (`MenuStrip`, `ContextMenuStrip`, `ToolStrip`, `StatusStrip` with the default `ManagerRenderMode`), take their colors from `DvApp.Theme` and follow theme changes. Only colors change; the title bar and its buttons stay the OS's own. Custom title bar colors need Windows 11 (Windows 10 switches dark/light). Off by default (`dvml-app.md` → ViewControl).

## 0.9.1 — 2026-11-25

Shared values without a property on every screen, screens that follow changing values by themselves, and faster painting of long scrolling lists. Nothing changes for existing screens: `{Static …}` and `AutoRefresh` are new and off unless used, and culled painting draws the same picture.

### Added

- Static bindings: `{Static Plant.Mode}` reads a public static property, `{Bind Static Plant.Auto}` writes it; formats, interpolation, nested paths (`{Static Plant.Pump.Speed}`), repeats and component templates work as for VM bindings. A short type name is looked up in the screen's assembly, then the app's; other types take their namespace (`{Static System.DateTime.Now:HH:mm}`). Not found, ambiguous or read-only targets give an empty value and a Trace warning, and the build reports what it can check as warning DVML023. A write is reported to the screen VM's `IDvValueCommitted` as `"Static Plant.Auto"` (`dvml-language.md` → Static properties).
- `DvApp.AutoRefresh`: set a period once (`TimeSpan.FromMilliseconds(200)`) and the current page, the bars and open dialogs re-read, every period, the bindings their last build read — VM and static — and rebuild only a screen whose values differ, so values changed by timers and communication threads appear without `Invalidate()`. Off by default. Values are compared with `Equals` (the same list object counts as unchanged); data grids are repainted at each check (`llm-rules.md` → Updates and threads).

### Changed

- Painting skips boxes that cannot reach the visible area: rows of a long `DvRepeat` scrolled out of view, content outside a clipping box, and everything outside the region being redrawn. A 1,000-row scrolling list paints in about 2 ms instead of 16 ms. The picture is the same: the area a box may paint into includes its shadows, text that overflows a fixed size, children placed outside it and the `transform` of every state style. Custom widgets, process diagrams, shrunk content and videos are always painted. Building the boxes is unchanged — a long list is still built in full, so use `DvDataGrid` for thousands of rows.

## 0.9.0 — 2026-11-25

For screen editors and data-entry screens: a view model hears the values the screen wrote, input fields move with Tab, and editor tools read process ports, drawn positions and intrinsic sizes without reflection. See Changed before you upgrade: Tab now moves to the next input, and pointer widgets take their own presses.

### Added

- `IDvValueCommitted` (`Devinno.UI`): a view model that implements `OnValueCommitted(string path, object? value)` hears every value the screen wrote, right after the write succeeded — every two-way widget, grid cells and row selection, custom widgets. Code writes, handle writes, rejected or failed writes and `DvVideo position`/`duration` are not reported, so a value polled from a device is not echoed back. `path` starts at the told object: the screen VM, or the item for `{Bind Item.X}` and grid cells. A handler exception is reported as `HandlerError` kind `"committed"` (`dvml-language.md` → After the screen wrote a value).
- `DvInput select-on-focus="true"`: pressing the box selects the whole text, so typing replaces it. Hosts read `DvEditState.SelectAll` when a session starts; the virtual keyboard replaces the selected text on the first key and clears it on Backspace.
- `DvInput escape="commit"`: Esc writes the typed text instead of dropping it (useful for `multiline`). Hosts send Esc to the new `DvSurface.EscapeEdit(sessionId)`, which cancels or commits by the field (`DvEditExit.Escape`). `ViewControl` and the virtual keyboard do.
- `multiline` text longer than its `DvInput` scrolls with the mouse wheel over the box, also when not editing; the position survives rebuilds.
- `ViewControl`: three clicks select the whole text of the edit box.
- For screen editors (all read-only): `ProcessInspector.PortsOf(tag, kind, registry)` returns an equipment symbol's ports (`SymbolPort`: name, `PortSide`, position 0–1, role, face, either-side) for built-in equipment and registered `DvSymbol`s; `ProcessInspector.PipesOf(processBox)` returns each drawn `DvLine` with its points as drawn (real nozzles, automatic and `via` routes). `LayoutBox.ContentScale` / `ContentOffset` are public (a shrunk `DvProcess`), and `HitTester.TryGetDrawnRect(root, box, out rect, out visible)` gives where a box is drawn with scroll offsets and content scale applied. `LayoutEngine.IntrinsicSize(box, availableWidth)` is the size `DvApp` gives a bar or a dialog root.
- `DvSurface.IsPopupOpen`: whether a dropdown or picker popup is showing (any surface of the window answers), for hosts that handle arrow keys or Esc themselves.
- `DvWidgetContext.ToWindow(point)`, `ToWindow(rect)` and `FromWindow(point)`: convert between a custom widget's coordinates and window coordinates (scroll, a shrunk process diagram and the page or bar position applied), in pointer methods and `Paint` — to match points between widgets in different bars and pages.

### Changed

- A custom widget that overrides a pointer method (`OnPointerDown`, `OnPointerHover`, `OnPointerWheel`) receives presses, hover and the wheel itself, even without `onclick` and inside an element that has `onclick`. Before, the enclosing element's `onclick` took the press. A press the widget declines (`false`) still goes to the enclosing `onclick`.
- Tab / Shift+Tab in a `DvInput` commit and start editing the next / previous editable `DvInput` of the screen (markup order; read-only and disabled ones skipped) with its text selected. Before, they only committed. With the virtual keyboard they now continue too, in grid input cells as well; a field reached with Tab, Shift+Tab or a grid's Enter starts with its text selected.

### Fixed

- A display format given to a component parameter is no longer lost: `<DvStat value="{Level:0.0}"/>` shows `72.0` (it showed `72`). The parameter keeps the value and its format; inside the template a binding that is exactly the parameter (`text="{value}"`, `"{value} %"`, a nested component's parameter, a custom widget's `ctx.Text`) uses that format, value attributes (`DvGauge value="{value}"`) read the number, and a format of the template's own wins. Applies to built-in (`DvStat value`, `DvCard badge` …) and user components (`DvParam`).

## 0.8.1 — 2026-11-24

Bindings take a display format, as in C# string interpolation: `text="{Temp:0.0} ℃"`. Numbers in text no longer depend on the PC's language setting.

### Added

- Binding display format `{Path:format}` (`dvml-language.md` → Display format): a .NET format string with the invariant culture, by the same rule as the widget `format` attribute. The path ends at the first `:`, so `{At:HH:mm}` works. It applies wherever the value becomes text — interpolation, element text, `style` and text attributes, including a single binding (`text="{Temp:0.0}"`). A format the value cannot use shows the default text with a Trace warning. Value attributes (`DvGauge value="{Level:0.0}"`) and two-way bindings (`{Bind X:0.0}`) keep the value as is and warn that the format is ignored.
- Build warning DVML022: an empty binding format (`{Temp:}`).

### Changed

- A bound value turned into text is written with the invariant culture: `24.5` on a German or French PC too (it was `24,5`), and dates as `11/24/2026 13:05:09`. Give dates a format (`{At:yyyy-MM-dd HH:mm}`) to choose how they look.

## 0.8.0 — 2026-11-20

A new package, Devinno.UI.Scene3D, shows a glTF 3D model in a screen and moves its parts from bound values. For it, custom widgets can read their child elements as settings. Release builds of apps get much smaller.

### Added

- `DvDefinitionWidget` and `DvDefinition` (`Devinno.UI.Widgets`): a custom widget that names the child tags it reads (`DefinitionTags`) gets them through `DvWidgetContext.Definitions`, in markup order, with attributes read like the widget's own (bindings, `DvRepeat` items, component parameters). Definitions are settings: they get no box and are not drawn. Unknown tags and children of a definition are skipped with a Trace warning.
- Package **Devinno.UI.Scene3D**: `<SceneView>` shows a `.glb` model (for example from Blender). Child elements `Rotate`, `Move`, `Color` and `Clip` turn, move and color parts or pose an animation from bound values (`follow` / `ratio` for meshed parts); `camera` switches to a camera in the model, `value` / `pick` select parts by click, `SceneState` takes values from code on any thread. Register with `registry.UseScene3D()`. Needs desktop OpenGL 3.3; on a GPU host the scene is drawn straight into a texture, on a CPU host in a hidden context. Docs: `docs/llms.txt` and `docs/scene3d.md` in the package.

### Changed

- Release builds and `dotnet publish` of an app that references Devinno.UI no longer copy the native debug symbols of SkiaSharp (`libSkiaSharp.pdb`, 84 MB for each Windows CPU). Debug builds keep them; `<DevinnoNativePdb>true</DevinnoNativePdb>` keeps them in Release. `dvml-code.md` also recommends `RuntimeIdentifier` for apps that ship to one kind of machine.

## 0.7.2 — 2026-11-18

APIs for screen editors built with Devinno.UI: edit markup and inline styles without losing how the text was written, find the element under a click, and give custom widgets the full mouse (other buttons, modifier keys, click count, hover, leave, wheel). See Breaking before you upgrade: assemblies built against 0.7.1 need a rebuild.

### Breaking

- `DvSurface.PointerDown` / `PointerUp` take optional `DvPointerButton button` and `DvModifiers modifiers`; `PointerMove` and `PointerWheel` take optional `DvModifiers modifiers`. Source compiles unchanged, but assemblies built against 0.7.1 that call these methods must be rebuilt (the method signatures changed).
- Inline `style`: a `;` inside quotes or parentheses no longer ends a declaration, so `background-image: url('a;b.png')` reads as one value.
- When the mouse leaves the host control (`ViewControl`, `ViewWindow`), hover styles turn off. Before, the last hovered element kept its hover style.

### Added

- `MarkupDocument` and `MarkupSpan` (`Devinno.UI.Markup`): parse markup and edit it by element — `SetAttribute`, `RemoveAttribute`, `InsertChild`, `RemoveElement` — while the rest of the text (comments, spacing, quotes, attribute order) stays as written. `SpanOf`, `AttributeSpan` and `NodeAt` map between elements and text positions. Each edit returns a new document.
- `StyleParser.GetDeclaration`, `SetDeclaration`, `RemoveDeclaration`: read or change one declaration of an inline style string and keep the others as written.
- `TagSchema`, `AttrDef`, `AttrKind` are public: the built-in tags, their attributes, kinds, defaults, allowed values and bindability, for property panels and completion.
- `HitTester.HitPath(root, point, wholeBox)` returns the boxes under a point from the root down; `LayoutBox.Origin` is public, so a tool maps a click to the markup element (a component instance's root box points to the instance element). `wholeBox: true` hits a widget's whole box, not only its drawn shape.
- `DvPointerButton`, `DvModifiers`, `DvPointerArgs`. Custom widgets: `OnPointerDown` / `OnPointerMove` / `OnPointerUp(ctx, DvPointerArgs)` overloads (the defaults call the existing `SKPoint` methods for the left button), `OnPointerHover`, `OnPointerLeave`, `OnPointerWheel` (return true to take the wheel instead of scrolling). Right and middle buttons go only to a custom widget under the pointer; they never click, scroll, hold or show press styles.
- `DvSurface.PointerLeave()`. `ViewControl` and `ViewWindow` pass the button, modifier keys and mouse leave.
- WinForms demo `-- editor`: a small editor canvas that selects, moves and resizes elements through these APIs.

## 0.7.1 — 2026-11-17

No code changes. The AI docs in the package (`llms.txt` and the `dvml-*.md` pages) now match the 0.7.0 look.

### Fixed

- Theme color table: `Carbon` `state-run` (and `-fg`, `-soft`), `Graphite` `alarm-minor`, `alarm-minor-fg` and `chart-3`, `Light` `lamp-off` show the 0.7.0 values.
- Process diagram colors come from the `process-*` tokens. `Light` and `Carbon` set their own `process-body-on`, so changing `state-run` alone does not recolor running process equipment in those themes (the 0.7.0 notes above say it follows `state-run`; that holds for `Dark` and `Graphite`).
- A theme built from scratch: a missing number token reads 0 and missing style switches read as `rich`, `on`, `strong`. `radius.xs` and `ratio.unit` are listed; `stroke.track`, `stroke.focus`, `focus.gap` and `row.lg` are marked as not read by built-in widgets.
- Selection look (segment, list, tree), dialog, expander, input and button sizes, title and process label weights, instrument texture, needle tip, lamp off color, `show-zone-marks`, trend legend default format and `::part()` pointers match the code.

## 0.7.0 — 2026-11-17

This release changes how every control looks: the theme now decides weights, strokes, heights, texture and selection, not only colors. It has breaking changes for custom widgets and for themes built from a full token dictionary (see Breaking).

### Breaking

- `DvWidgetContext.MeasureText` / `DrawText`: the `bool bold` parameter is now `int weight` (100–900, default 400). Replace `bold: true` with `weight: 700`.
- `ComputedStyle.Bold` is read-only (`FontWeight >= 600`); set `ComputedStyle.FontWeight` instead.
- Built-in widgets now read many more theme tokens (role tokens, style switches, `texture.depth`, `process-*`, see Added). A theme made from a complete dictionary with `new DvTheme(tokens)` lacks them: a missing color token draws magenta and a missing number token reads 0 (text of that size disappears), each with a warning. Start from a built-in theme instead — `DvTheme.Light.With(myColors)` keeps every token you do not override.
- The look changes throughout (see Changed). There is no switch back to the previous look; a theme can bring parts of it back through the tokens (for example `look.selection: strong` for filled selection, `texture.depth` for deeper shading).

### Added

- `font-variant-numeric: tabular-nums` draws every digit 0–9 at the same width, so live values do not shift.
- Theme token `texture.depth` (0–1) sets how deep the rich texture shades (process metal and pipes, tank, knob, progress, ring, lamp gloss, needle shadow, trend glow). Built-in themes use 1, `Light` 0.85.
- `DvTrendChannel format` — number format of the legend's latest value (same rule as `format` on the other widgets).
- `DvTank medium` (`water` `steam` `air` `gas` `oil` `acid`, the same colors as process pipes) and `DvTank color` set the liquid color. Order: zone color (only with `look.normal-color: on`), `color`, `medium`, `tank-fill`.
- Process diagram theme tokens: `process-line` `process-detail` `process-detail-on` `process-body` `process-body-on` `process-body-off` `process-accent` `process-liquid` `process-glass` `process-screen` `process-tag-bg` `process-tag-border` `process-tag-fg` `process-arrow` `process-pipe` `process-pipe-{water,steam,air,gas,oil,acid}`.
- `ThemeLook` (`Texture`, `NormalColor`, `Selection`), enums `LookTexture` (`Flat`|`Rich`) and `LookSelection` (`Quiet`|`Strong`), and `ThemeLook.Of(theme)` read a theme's style switches from code.
- Custom widgets: `DvWidgetContext.Look`, `TokenNumber(name)` and `StateOverlay(fill)` follow the theme the same way built-in widgets do.
- Widget parts with the CSS `::part()` selector: `DvGauge::part(value) { font-size: 28 }`, `.hot::part(value) { color: … }` (gauge, ring, knob, tank, progress, slider).
- Theme role tokens (`weight.*`, `stroke.*`, `font.meta`, `alpha.*`, `overlay.*`, `opacity.disabled`, `control.*`, `row.*`, color roles `selection` `value-input` `value-read` `normal`) and style switches `look.texture` (`flat`|`rich`), `look.normal-color`, `look.selection`. Built-in widgets read these instead of fixed numbers; `look.texture: flat` drops gloss, gradients, shadows and glow on instruments.

### Changed

- Built-in theme values that changed meaning or color (check screens that rely on them):
  - `Carbon`: `state-run` is neutral gray `#9aa0a6` (was green `#5fa77f`; also `state-run-fg`, `state-run-soft`); running lamps and status no longer use green. `normal` points to `state-run` in `Graphite` and `Carbon`.
  - `Graphite`: `alarm-minor` is blue-gray `#52708d` with white text (was yellow `#9c8000` with dark text), so minor and major alarms differ in hue; `chart-3` is `#7d8a97` (was `#2f3a44`).
  - `Light`: `lamp-off` is `#94a3b8` (was `#3a3f47`), `texture.depth` 0.85, and lighter process values (`process-line` `process-pipe` `process-accent` `process-arrow` `process-body*` `process-liquid` `process-detail-on`).
  - `Dark`/`Carbon`: dark process name tags (`process-tag-*`); `Carbon` running process body `#4a5057`.
  - All four themes: `look.selection` is `quiet`; `Graphite`/`Carbon` are `look.texture: flat` and `look.normal-color: off`.

- Input and selection controls share one height (`control.md` 40; small and large buttons `control.sm`/`control.lg`) and one corner radius (`radius.md`); list, tree, tab and expander rows are `row.md`. Button labels stay on one line.
- Weights: buttons and titles 600, tabs, segments, chips and expander headers 500 (were bold). The primary button is a solid color (no gradient).
- Borders are drawn inside the box, as in CSS (crisper 1px edges).
- Editing or open input, select, date and color boxes show an accent border instead of an outer ring. Check boxes, radios and slider thumbs keep their line width on hover (color only); the slider shows a soft halo. The off toggle knob is muted.
- Selection switch `look.selection` (`quiet` in all four built-in themes): the selected segment is a raised chip with bold `primary` text on a track in the screen `background` color, list and tree selection is a soft tint; a theme that sets `strong` fills it with `primary` (the previous look). Segment items reserve the width of the bold text, so moving the selection does not shift them.
- `content-align` belongs only to the tags that draw text (`DvLabel`, `DvButton`, `DvCheckBox`, `DvRadio`, and the horizontal part on `DvInput`). On any other tag it never did anything; the build now reports DVML019 there. Run-time behavior is unchanged.
- Expand glyphs are chevrons everywhere; the tab divider is a hairline.
- Alarm priority has one look everywhere: a chip filled with the priority color and contrast text, with the theme's `alarm-*-icon` before the text when set. Unacknowledged chips blink, acknowledged ones keep their color. The alarm list drops the left priority bar, its ACK button is neutral, and its default row height is `row.md` (40, was 36). `DvStatusItem` blinks at 500 ms like the other alarm displays.
- `DvStatusItem` shows its status as muted text; the lamp is the only color in the line. With `look.normal-color: off` the calm alarm banner is neutral.
- `DvDataGrid`: header and summary edges are hairlines, header text weight 600, numbers use tabular digits, check cells use `radius.xs`, button cells `radius.sm`; a row whose `cell-disabled` is true has no button (was a dimmed button).
- `DvTrend`: horizontal grid lines only; the number of value ticks follows the plot height; the area fill starts at 0 and is drawn only for a single channel when 0 is inside the range; the legend is name (muted), value (tabular, weight 600) and unit (smaller, muted).
- Bar chart bars round only the corners away from the baseline; chart values, the donut total and legend values use tabular digits; the pie legend name is muted. Step bar connectors and the current ring use `stroke.emphasis`.
- `DvTheme.Graphite` and `DvTheme.Carbon` use `look.texture: flat` and `look.normal-color: off`: instruments, cards and lamps are drawn flat, and tank liquid no longer changes color with the zone (limit lines and the value chip carry the state).
- Instrument values (gauge, ring, knob, tank) use tabular digits with a smaller, muted unit (`ratio.unit`); the unit is styled with the new `::part(unit)`. Value weight is 600.
- `DvGauge`: the track is a thin neutral arc (was a 10 px band); `alarm-zones` are a thin band just inside it; tick lines are under the needle and the numbers over it; the needle reaches the start of the ticks.
- `DvRing` default thickness is 1/12 of the size (was 11%); the label is regular weight at `font.label` size.
- `DvTank` zone starts are also a thin dashed line across the body. `DvKnob` indicator is a mark on the outer third of the face (clear of the value text), its value arc has round ends, and its face keeps the metal grain and shadow in every theme (also with `look.texture: flat`).
- `DvProcess` colors come from the `process-*` theme tokens instead of a fixed palette, and a diagram without `look` follows the theme's `look.texture` (rich in `Light`/`Dark`, plain in `Graphite`/`Carbon`; was always plain). Running equipment takes the theme's `state-run` color (green in `Light`/`Dark`). The default steam color is brown-gray instead of red, and flow dashes use the theme `primary`. Rich pipes take their casing from the pipe color; `Light` uses lighter process values for a white background (outlines, pipes, parts, arrows, bodies, an emerald running body, a lighter liquid, dark running details), `Dark` and `Carbon` use dark name tags. Process labels are weight 600.
- `DvStat` accent band is one solid color. With `look.texture: flat` cards, KPI tiles, dialogs and the selected segment have no shadow.
- Disabled check boxes, radios, toggles and sliders are dimmed as one group (CSS `opacity`), so a thumb or knob no longer shows the track through it.
- A unit starting with `%`, `‰` or `°` joins its value without a space (`40%`, `20°C`); other units keep one space (`3 bar`). Applies to gauge, knob, slider, tank, progress, trend legend and soft keyboard range. The slider value sits 8px above the thumb.
- `font-weight` takes 100–900 and draws the font's real face for that weight (the nearest face the installed font has). Synthetic bold is used only when 600 or more is asked for and the font has no bold face. Bold text looks crisper and slightly wider than before.
- Text is placed at subpixel positions with unhinted advance widths, so letter spacing is even at every size (before, some sizes showed uneven gaps). Text widths change by fractions of a pixel.
- Screen text no longer splits a Latin word: a word wider than its line stays whole and overflows (CSS `overflow-wrap: normal`). Korean, Chinese and Japanese still break between characters, and multi-line `DvInput` still breaks long words.
- A theme token's value can be another token (`["gauge-track"] = "token(surface-raised)"`); lookups follow it. A missing target or a cycle draws magenta with a warning.

### Fixed

- Process diagrams: a pipe no longer runs over another line's port stub (both pipes overlapped on one row, e.g. with the rich look and a valve rotated 180°). Port stubs are reserved before the pipes are routed.

## 0.6.0 — 2026-11-10

This release has breaking changes. Build an existing app against it first: most of what you need to change is reported by the build as DVML019 (an attribute the tag does not have, including renamed ones — the message names the new attribute) or DVML020 (a literal value the attribute cannot use).

### Breaking: renamed

Old markup names are not read any more (no aliases); old C# names are compile errors.

| Before | Now | Where |
|---|---|---|
| `header` | `title` | `DvExpander` |
| `title` | `label` | `DvSummaryRow` |
| `IsExpanded` | `Expanded` | `DvExpander` handle (`ExpandedChanged` unchanged) |
| `SelectedNode` | `SelectedItem` | `DvTreeView` handle (`SelectionChanged` unchanged) |
| `fit="shrink"` | `fit="scale-down"` | `DvProcess` (same behavior) |
| `width` | `thickness` | `DvSignal` (`DvVessel width`/`height` unchanged) |
| `enabled` | `cell-disabled` — **the sense flips** | `DvColumn` button cells: the item property now means *disabled*; invert it (`AckDisabled => !CanAck`) |
| `blink-when` | `blink` | `DvLamp` (`blink-when` was an alias) |
| `selection` | `selected-items` | `DvDataGrid` (same meaning as `DvListBox selected-items`) |

Markup loaded at run time (strings, hot reload) also gets a Trace warning, once per screen, for each old name it still uses.

### Breaking: one rule per kind of value

Every attribute of a kind now reads values the same way. Screens that relied on the old, per-widget readings can change.

- **True/false** (every boolean attribute and handle value): true = `true` (any case), a non-zero number or bool `true`; false = `false`, `0`, empty text or a null binding. Any other text (`yes`, `on`) uses the attribute's default with a Trace warning.
  - `disabled="2"` and process `running="-1"` / `open="-1"` are now true.
  - `show-tick-labels`, `show-zone-marks`, `show-ack`, `DvTrend area` and `smooth` are off for `0` and empty text; `smooth=""` is now off.
  - `visible` bound to a string shows only for `true` or a non-zero number; other text shows with a warning. Bind a bool instead (`HasError => !string.IsNullOrEmpty(Error)`).
- **Numbers** are read with the invariant culture everywhere; integer attributes (`hold`, `blink-interval`, process `row`/`rank`) accept decimals and round them. A value that is not a number uses the default with a Trace warning.
- **Colors** (`DvLamp color`, `DvTrendChannel color`, `DvSignal color`, grid `*-color`, `DvColumn on-color`, `alarm-zones`): `#RGB`, `#RRGGBB`, `#RRGGBBAA`, `transparent` or `token(name)`. Color names (`red`) were never supported and are now reported. A token the theme lacks draws magenta (`#FF00FF`).
- **Words** (enum attributes) are compared ignoring case and surrounding spaces; an unknown word uses the default with a Trace warning. `DvButton variant`/`size` accept only `primary` `secondary` `danger` `ghost` / `sm` `lg` (`variant="foo"` no longer adds the class `btn-foo` — use `class`).
- **`tone` and `DvLamp state`** are theme words: valid when the current theme has `tone-{word}` / `state-{word}` (so a custom theme's own words work); words ending in `-fg` or `-soft` are rejected.
- **`alarm-zones`**: a zone that cannot be read is dropped with a warning and the screen builds (before: the screen failed to build).
- **Ranges**: `min >= max` is not a range — knobs, sliders, gauges, rings, progress bars, tanks, numeric `DvInput` and grid input cells use 0..100 with a warning. The `DvKnob` keypad rejects a value outside `min`–`max` instead of clamping it. `DvApp.InputNumber` throws for `min == max` too.
- **`format`**: a format that cannot be used for the value shows the default text with a warning; `DvInput` then shows the raw value.

### Breaking: other

- **Unused attributes** that a tag read but never drew are no longer attributes of that tag (DVML019), for example `DvGauge tone`/`label`/`sweep`, `DvTabs placeholder`/`items`, `DvPieChart area`. Child elements that are not boxes (`DvOption`, `DvColumn`, `DvTrendChannel`, process `DvPort`, `DvLine`, `DvSignal` …) take no common attribute except `id`.
- **Process names and references** (`name`, `DvLine`/`DvSignal` `from`/`to`, `DvInstrument on`/`tap`) are literal, not bindable.
- **`onbeforecommit`**: one lookup for every value widget and grid cell — `bool M(item, T)`, `bool M(item, object)` (inside `DvRepeat` and for grid cells), then `bool M(T)`, `bool M(object)`. A method whose parameter is a base type or interface other than `object` is no longer found. `DvSwitch` now calls it.
- **Components**: `ComponentRegistry.Register` throws for a `<DvComponent>` named like a built-in tag (`DvGauge`, `DvStack` …); build error DVML021. Built-in components (`DvCard`, `DvPageFrame` …) can still be replaced.
- **Theme colors**: every color a built-in widget draws is a theme token. A custom theme made with `new DvTheme(...)` that lacks a token a widget uses shows magenta there (themes made with `DvTheme.Dark.With(...)` have every token). New tokens: `lamp-off`, `tank-fill`, `chart-1`…`chart-6`, `comm-alarm-fg`.
- **Canvas**: what the root does not paint is cleared with the theme `background` token (before: white in every theme).
- **Warnings**: markup and binding Trace warnings are written once per screen for each (tag, attribute, markup expression).
- **Docs**: the single `dvml-ui-markup.md` is replaced by topic pages (`dvml-language.md`, `dvml-widgets.md`, `dvml-app.md` …). Start from `llms.txt`.

### Added

- **`DvVideo`** — plays video files with FFmpeg 8 (`src`), or shows frames from code (`source` = `FrameSource`). `VideoPlayer` for code control (`Seek`, `Position`, `Duration`, `Ended`, `Loop`). `position="{Bind P}"` / `duration="{Bind D}"` for a seek bar.
- **Sound** for `DvVideo` with SDL2, in sync with the picture (the picture follows the sound clock; a late picture is skipped). Files with only sound play too. `volume` and `muted` (`VideoPlayer.Volume`, `VideoPlayer.Muted`). FFmpeg 8 and SDL2 are not in the package — see the README "Video and sound".
- **Built-in themes** `DvTheme.Graphite` (ISA-101 style gray for bright control rooms) and `DvTheme.Carbon` (dim, warm dark for night control rooms).
- **`readonly`** on `DvToggle`, `DvCheckBox`, `DvRadio`, `DvKnob` and `DvSlider`, with one read-only look (dashed outline) on every value widget.
- `format` on `DvSlider`, `DvBarChart` and `DvPieChart`; `show-value` on `DvGauge` and `DvRing`; `DvGauge unit` is drawn.
- `DvLine` and `DvSignal` `visible`.
- `DvDialog.BoundsOf(id)` and fixed ids on the built-in boxes (`yes`, `ok`, `no`, `cancel`, `input`, `list`).
- `ViewControl.Gpu` (WinForms) — paint with OpenGL, falling back to the CPU.
- Build diagnostics DVML019 (attribute the tag does not have), DVML020 (literal value the attribute cannot use), DVML021 (component named like a built-in tag).

### Fixed

- `DvGrid align`/`justify` place each child in its cell; grid boxes keep `position:absolute` children out of the cells.
- The `DvGauge` value text fits between the arc ends.
- A `DvSummary` on the first column warns (the first cell holds the row label).
- Tabs, expanders and trees remember their state per instance; a component root keeps its state when the instance passes attributes.
- `DvSegment` converts the tapped option to the bound property type.
- `DvAlarmList` stops blinking for a communication alarm it does not draw.
- Process equipment honors the handle's `Visible` override; unit component instances pass `style`, `onclick` and handles.
- `ViewWindow` `fit` margins use the theme `background` token.
- The `DvAlarmList` ACK button text is localized (`dv.alarm.ack`).
