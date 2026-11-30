using Devinno.UI.Interaction;
using Devinno.UI.Layout;
using Devinno.UI.Styling;
using Devinno.UI.Text;
using SkiaSharp;

namespace Devinno.UI.Painting;

/// <summary>
/// A painter that paints an arranged <see cref="LayoutBox"/> tree onto a SkiaSharp canvas. Paints backgrounds, borders, text and each widget (gauge, tank, trend, grid, input box, etc.).
/// </summary>
/// <remarks>
/// <para>This is an internal engine stage. App code normally does not use it directly; it uses <see cref="DvSurface"/>/<see cref="DvRenderer"/> instead.
/// Use it when you want to paint a <see cref="LayoutEngine"/> result directly onto your own <see cref="SKCanvas"/> (an offscreen image, printing, etc.).</para>
/// <para>Painting only reads box values and does not change the tree. The order in which a state style is chosen for each box is disabled → pressed → selected → hover → base.
/// Disabled boxes (including those inheriting it from an ancestor) do not use pressed or hover styles. They use <c>disabled-style</c> if present; otherwise the selected style (when selected) or the base style.
/// The hover/press brightness of a knob face and the hover row of a grid are also not painted when disabled.
/// <c>overflow:hidden</c>/<c>overflow:scroll</c> boxes clip their children to inside their corners, and scroll boxes paint children shifted by the offset and then draw the scrollbars on top.</para>
/// <para>Pass the same theme that was given to <see cref="LayoutEngine"/>. If the theme is <see langword="null"/>, the widget color tokens of
/// <see cref="DvTheme.Default"/> are used, as in <see cref="LayoutEngine"/>. Widget color tokens missing from the theme are painted magenta (<c>ThemeResolver.MissingColor</c>) with a warning. Use on a single UI thread only.</para>
/// </remarks>
/// <example>
/// <code>
/// using Devinno.UI.Layout;
/// using Devinno.UI.Markup;
/// using Devinno.UI.Painting;
/// using Devinno.UI.Styling;
/// using SkiaSharp;
///
/// var vm = new { Speed = 42.0 };
/// var theme = DvTheme.Default;
/// var root = MarkupParser.Parse("&lt;DvStack&gt;&lt;DvGauge value=\"{Speed}\"/&gt;&lt;/DvStack&gt;");
/// var tree = new LayoutEngine(theme).Layout(root, vm, 400, 300);
///
/// using var surface = SKSurface.Create(new SKImageInfo(400, 300));
/// surface.Canvas.Clear(SKColors.White);
/// new Painter(theme).Paint(surface.Canvas, tree, vm);
/// </code>
/// </example>
public sealed partial class Painter
{
    private readonly DvTheme _theme;

    /// <summary>Creates a painter without a theme. Widget colors use the tokens of <see cref="DvTheme.Default"/>.</summary>
    public Painter() : this(null)
    {
    }

    private readonly Localization.DvStrings? _strings;

    /// <summary>Creates a painter with a theme and a localization table.</summary>
    /// <param name="theme">The theme to read color tokens from. If <see langword="null"/>, <see cref="DvTheme.Default"/> is used.</param>
    /// <param name="strings">Localization table for text that widgets paint themselves (alarm list headers, etc.). If a <c>dv.*</c> key is missing or the table is <see langword="null"/>, the default text is used.</param>
    public Painter(DvTheme? theme, Localization.DvStrings? strings) : this(theme)
    {
        _strings = strings;
    }

    /// <summary>Built-in widget text for a <c>dv.*</c> key: the app's table if it has the key, otherwise the built-in English (or Korean) text.</summary>
    internal string T(string key) => Localization.DvStrings.Builtin(_strings, key);

    /// <summary>Creates a painter with a theme (no localization table).</summary>
    /// <param name="theme">The theme to read color tokens from. If <see langword="null"/>, <see cref="DvTheme.Default"/> is used.</param>
    public Painter(DvTheme? theme)
    {
        _theme = theme ?? DvTheme.Default;
    }

    /// <summary>
    /// Paints <paramref name="box"/> and all its children onto the canvas. Coordinates are each box's <see cref="LayoutBox.Rect"/> (px) as is.
    /// </summary>
    /// <param name="canvas">The canvas to paint on. The background is not cleared, so call <see cref="SKCanvas.Clear(SKColor)"/> first if needed.</param>
    /// <param name="box">The box to paint (usually the root returned by <see cref="LayoutEngine.Layout"/>).</param>
    /// <param name="vm">The view model used for layout. Not used for painting; it is passed down to children as is (may be <see langword="null"/>). Values are already filled into the boxes at layout time.</param>
    /// <param name="state">The hover/press target boxes. If <see langword="null"/>, painting uses no state styles.</param>
    /// <param name="timestampMs">Paint time (ms). Used only to set the blink phase of lamps and alarms. The same time produces the same image, so pass a fixed value for screen captures and tests.</param>
    public void Paint(SKCanvas canvas, LayoutBox box, object? vm, InteractionState? state = null, long timestampMs = 0)
    {
        using var roles = Roles.Enter(_theme); // 그리기 동안 역할 값(굵기·선 두께 …)은 이 테마에서
        PaintAt(canvas, box, vm, state, timestampMs, 17);
    }

    /// <summary>CSS <c>transition</c> state (held by the surface between frames). If null, the chosen style is used as is, without transitions.</summary>
    internal MotionStore? MotionState { get; set; }

    private int _dimmedDepth; // 비활성으로 흐린 층 안이면 1 이상

    // key = 트리 경로 열쇠(부모 열쇠·자식 번호) — 전환 상태를 프레임 사이에 같은 상자로 잇는다
    private void PaintAt(SKCanvas canvas, LayoutBox box, object? vm, InteractionState? state, long timestampMs, long key)
    {
        PaintedBoxes++;
        var st = Effective(box, state);
        if (MotionState is { } motion && MotionStore.Wants(box))
            st = motion.Apply(key, box, st, timestampMs);
        var opacity = Math.Clamp(st.Opacity, 0f, 1f);
        // 비활성 = 평소 모양 그대로 상자와 자식 전체를 opacity.disabled 로 한 번 흐리게(disabled-style 을 적은 요소는 적힌 대로).
        // 비활성 조상 안의 자식은 이미 흐린 층 안이라 다시 흐리지 않는다
        var dimmed = box.Disabled && box.StyleDisabled is null && _dimmedDepth == 0;
        if (dimmed)
            opacity *= Math.Clamp(Roles.Number("opacity.disabled"), 0f, 1f);
        if (opacity <= 0f)
            return; // 다 투명 — 자리는 그대로(배치에는 영향 없음)

        // opacity·transform — 상자와 자식 전체를 함께(CSS 와 같음). 그리기에만 적용
        var saved = -1;
        if (opacity < 1f || !st.Transform.IsIdentity)
        {
            saved = canvas.Save();
            if (!st.Transform.IsIdentity)
            {
                var xf = st.Transform;
                var c = new SKPoint(box.Rect.MidX, box.Rect.MidY);
                canvas.Translate(c.X + xf.Tx, c.Y + xf.Ty);
                canvas.Scale(xf.Sx, xf.Sy);
                canvas.Translate(-c.X, -c.Y);
            }
            if (opacity < 1f)
            {
                using var layer = new SKPaint { Color = SKColors.White.WithAlpha((byte)MathF.Round(opacity * 255f)) };
                canvas.SaveLayer(layer);
            }
        }

        // 요소의 (상속된) font-family 를 위젯 내부 문구에도 적용
        var prevFamily = TextFont.AmbientFamily;
        TextFont.AmbientFamily = box.Style.FontFamily ?? prevFamily;
        if (dimmed)
            _dimmedDepth++;
        try
        {
            PaintBox(canvas, box, st, vm, state, timestampMs, key);
        }
        finally
        {
            if (dimmed)
                _dimmedDepth--;
            TextFont.AmbientFamily = prevFamily;
            if (saved >= 0)
                canvas.RestoreToCount(saved);
        }
    }

    private void PaintBox(SKCanvas canvas, LayoutBox box, ComputedStyle st, object? vm, InteractionState? state, long timestampMs, long key)
    {
        var rect = box.Node.Tag == "DvSegment" && !box.SegmentFill ? SegmentFitRect(box, st) : box.Rect;
        var r = st.BorderRadius;
        // 도형은 상자(둘레 사각형)에 그림자·배경·그림·테두리를 그리지 않는다 — background·border 가 도형의 칠·외곽선
        var shape = ShapeGeometry.IsShape(box);

        if (shape)
        {
            ShapeGeometry.Paint(canvas, box, st, MakeShader);
        }
        else if (st.Shadow is { } sh)
        {
            using var sp = new SKPaint { IsAntialias = true, Color = sh.Color.ToSK() };
            // 마스크 블러 — 이미지 필터 블러(매 프레임 오프스크린 CPU 블러)보다 훨씬 싸다(둥근 사각형 전용 경로)
            if (sh.Blur > 0)
                sp.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, sh.Blur / 2);
            var srect = new SKRect(rect.Left + sh.Dx, rect.Top + sh.Dy, rect.Right + sh.Dx, rect.Bottom + sh.Dy);
            canvas.DrawRoundRect(srect, r, r, sp);
        }

        if (shape)
        {
        }
        else if (st.Gradient is { } grad)
        {
            using var p = new SKPaint { IsAntialias = true, Shader = MakeShader(grad, rect) };
            canvas.DrawRoundRect(rect, r, r, p);
        }
        else if (st.Background is { } bg)
        {
            using var p = new SKPaint { IsAntialias = true, Color = bg.ToSK() };
            canvas.DrawRoundRect(rect, r, r, p);
        }
        if (!shape && StateLayer(box, st, state) is { } layer) // 상태 덮개 — 배경 위, 테두리·글자 아래
        {
            using var lp = new SKPaint { IsAntialias = true, Color = layer };
            canvas.DrawRoundRect(rect, r, r, lp);
        }

        // 배경 그림 — 단색·그라디언트 위, 테두리 아래. padding 영역까지, 상자 모양(border-radius)으로 자른다(natural 은 자르지 않음 — 판 밖 글로우·그림자)
        if (!shape && st.BackgroundImage is { Length: > 0 } bgSrc && Widgets.ImageCache.Get(bgSrc) is { } bgImage)
        {
            canvas.Save();
            if (st.BackgroundSize != BackgroundFit.Natural)
            {
                using var bgClip = new SKRoundRect(rect, r, r);
                canvas.ClipRoundRect(bgClip, antialias: true);
            }

            using var bgPaint = new SKPaint { IsAntialias = true };
            canvas.DrawImage(bgImage, BackgroundRect(bgImage, rect, st), new SKSamplingOptions(SKFilterMode.Linear), bgPaint);
            canvas.Restore();
        }

        // 길게 누르기(hold) 진행 — 배경 위·글자 아래에 왼쪽부터 차오르는 띠(글자색 반투명), 상자 모양으로 자른다
        if (state is not null && ReferenceEquals(state.HoldBox, box) && state.HoldProgress > 0)
        {
            canvas.Save();
            using (var holdClip = new SKRoundRect(rect, r, r))
                canvas.ClipRoundRect(holdClip, antialias: true);
            using var hp = new SKPaint { IsAntialias = true, Color = st.Color.ToSK().WithAlpha(0x40) };
            canvas.DrawRect(new SKRect(rect.Left, rect.Top, rect.Left + rect.Width * state.HoldProgress, rect.Bottom), hp);
            canvas.Restore();
        }

        if (box.Grid is null && !shape) // 그리드는 내용 위에 마지막으로 그린다(PaintGrid) — 셀 배경이 테두리 안쪽을 덮지 않게
            DrawBorder(canvas, rect, st);

        if (box.ResolvedText is not null && IconFont.TryResolve(box.Icon, out var btnIcon))
        {
            PaintIconText(canvas, box, st, btnIcon);
        }
        else if (box.ResolvedText is { Length: > 0 } text)
        {
            // 측정과 같은 글꼴(font-family)·같은 줄 — 측정 때 나눈 줄을 쓰고, 그리는 폭이 다르면 그 폭으로 다시 나눈다(높이는 그대로)
            using var font = TextFont.Create(text, st.FontSize, st.FontWeight, st.FontFamily);
            using var tp = new SKPaint { IsAntialias = true, Color = st.Color.ToSK() };
            var lines = LayoutEngine.TextLinesFor(box, st, font, rect.Width - st.Padding.Horizontal);
            var tx = rect.Left + st.Padding.Left;
            var baseline = ContentBaseline(box, st, font, lines.Count);
            var align = st.TextAlign switch
            {
                TextAlign.Center => SKTextAlign.Center,
                TextAlign.Right => SKTextAlign.Right,
                _ => SKTextAlign.Left
            };

            if (align == SKTextAlign.Center)
                tx = rect.MidX;
            else if (align == SKTextAlign.Right)
                tx = rect.Right - st.Padding.Right;

            // 줄마다 text-align 으로 가로 정렬
            for (var i = 0; i < lines.Count; i++)
            {
                if (st.TabularNums)
                    TextFont.DrawNumber(canvas, lines[i], tx, baseline + i * font.Spacing, align, font, tp);
                else
                    canvas.DrawText(lines[i], tx, baseline + i * font.Spacing, align, font, tp);
            }
        }

        if (box.Widget is { } widget)
            PaintWidget(canvas, box, widget, rect, st, timestampMs, state);

        if (box.Node.Tag == "DvToggle")
        {
            var tr = WidgetMetrics.ShapeRect(box); // 늘어난 상자에서도 자기 크기로 가운데
            var radius = tr.Height / 2f;
            // 비활성 = 상자 전체를 한 번에 흐리게(PaintAt), 읽기 전용 = 점선 테두리(PaintReadOnlyEdge — 모든 값 위젯 같은 모양)
            const byte a = 0xff;
            var trackOn = ThemeColor("--toggle-on").WithAlpha(a);
            var trackOff = ThemeColor("--toggle-off").WithAlpha(a);
            using (var trackPaint = new SKPaint
                   {
                       IsAntialias = true,
                       // 상태 덮개 = 트랙, 덮개 색 = 트랙 위 손잡이 색(켜짐) 또는 글자색(꺼짐)
                       Color = Layered(box.ToggleOn ? trackOn : trackOff, StateLayerColor(box, box.ToggleOn ? ThemeColor("--toggle-knob") : st.Color.ToSK(), state))
                   })
            {
                canvas.DrawRoundRect(tr, radius, radius, trackPaint);
            }

            PaintReadOnlyEdge(canvas, box, tr, radius);

            var knobDiameter = tr.Height - 4;
            var knobX = box.ToggleOn ? tr.Right - knobDiameter - 2 : tr.Left + 2;
            using var knobPaint = new SKPaint
            {
                IsAntialias = true,
                Color = (box.ToggleOn ? ThemeColor("--toggle-knob") : ThemeColor("text-muted")).WithAlpha(a) // 꺼짐 = 흐린 손잡이
            };
            canvas.DrawRoundRect(
                SKRect.Create(knobX, tr.Top + 2, knobDiameter, knobDiameter),
                knobDiameter / 2,
                knobDiameter / 2,
                knobPaint);
        }

        if (box.Node.Tag == "DvLamp")
        {
            var lit = box.LampOn &&
                      (!box.LampBlink || Motion.MotionPhase.BlinkOn(timestampMs, box.BlinkIntervalMs));
            // color 속성 > state(run/fault… → state-* 토큰) > style color
            var onColor = box.LampColor?.ToSK()
                          ?? (box.LampState is { Length: > 0 } ls ? ThemeColor("state-" + ls) : st.Color.ToSK());
            var offColor = ThemeColor("lamp-off");
            var cx = rect.MidX;
            var cy = rect.MidY;
            var radius = MathF.Max(0, MathF.Min(rect.Width, rect.Height) / 2f - 1f);

            using var glow = new SKPaint { IsAntialias = true, Color = lit ? onColor : offColor };
            canvas.DrawCircle(cx, cy, radius, glow);

            if (lit && Roles.Look.Texture == LookTexture.Rich) // 광택 하이라이트 — 질감 rich 에서만
            {
                using var hi = new SKPaint
                {
                    IsAntialias = true,
                    Color = Fade(new SKColor(0xff, 0xff, 0xff, 0x66), Roles.Depth)
                };
                canvas.DrawCircle(cx - radius * 0.3f, cy - radius * 0.3f, radius * 0.35f, hi);
            }
        }

        if (box.Node.Tag == "DvGauge")
        {
            const float startAngle = 135f;
            const float sweep = 270f;
            var cx = rect.MidX;
            var cy = rect.MidY;
            var gm = WidgetMetrics.Gauge(rect, box.GaugeTicks > 0 && box.GaugeTickLabels);
            var radius = gm.Radius;
            var oval = new SKRect(cx - radius, cy - radius, cx + radius, cy + radius);

            using (var track = new SKPaint
                   {
                       IsAntialias = true,
                       Style = SKPaintStyle.Stroke,
                       StrokeWidth = gm.TrackWidth, // 가는 중립 호 — 범위 테두리(값은 바늘이 보여 줌)
                       StrokeCap = SKStrokeCap.Butt,
                       Color = ThemeColor("gauge-track")
                   })
            using (var path = new SKPath())
            {
                path.AddArc(oval, startAngle, sweep);
                canvas.DrawPath(path, track);
            }

            var range = box.GaugeMax - box.GaugeMin;
            var t = range <= 0 ? 0f : Math.Clamp((box.GaugeValue - box.GaugeMin) / range, 0f, 1f);

            // 구간 = 트랙과 틈을 둔 안쪽 얇은 띠(트랙을 덮지 않음)
            var zr = gm.ZoneRadius;
            DrawGaugeZones(canvas, box, new SKRect(cx - zr, cy - zr, cx + zr, cy + zr), startAngle, sweep, gm.ZoneWidth);

            // 눈금선 → 바늘(눈금 시작까지) → 눈금 숫자(바늘이 숫자를 가리지 않음)
            var needleColor = ThemeColor("gauge-needle");
            if (box.GaugeTicks > 0)
                DrawGaugeScale(canvas, box, cx, cy, gm, startAngle, sweep, labels: false);
            DrawGaugeNeedle(canvas, box, cx, cy, radius - gm.TickInset, startAngle + t * sweep, needleColor, gm);
            if (box.GaugeTicks > 0)
                DrawGaugeScale(canvas, box, cx, cy, gm, startAngle, sweep, labels: true);

            if (box.ShowValue) // show-value(기본 참, D2), 값 + 단위(값 문법 H6) — 호 두 끝 사이에 맞춘 크기. 값 색 = 현재 구간색(이상 상태를 글자로도), 없으면 바늘색
            {
                var value = FormatValue(box.GaugeValue, box.ValueFormat, box.Node.Tag);
                var label = WithUnit(value, box.Unit);
                using var font = TextFont.Create(label, PartSize(box, "value", WidgetMetrics.GaugeValueFont(gm, value, box.Unit)), PartWeight(box, "value", Roles.Weight("strong")));
                using var unitFont = UnitFont(box, box.Unit, font);
                DrawValueUnit(canvas, box, value, box.Unit, cx, cy + gm.ValueBaseline, font, unitFont, PartColor(box, "value", ZoneColorAt(box) ?? needleColor));
            }
        }

        if (box.Node.Tag == "DvImage")
        {
            var image = Widgets.ImageCache.Get(box.ImageSrc);
            if (image is not null)
            {
                var dest = FitRect(image, rect, box.ImageFit);

                canvas.Save();
                canvas.ClipRect(rect);
                using var paint = new SKPaint { IsAntialias = true };
                canvas.DrawImage(image, dest, new SKSamplingOptions(SKFilterMode.Linear), paint);
                canvas.Restore();
            }
        }

        if (box.Node.Tag == "DvVideo")
            PaintVideo(canvas, box, rect);

        if (box.Node.Tag == "DvSparkline")
            PaintSparkline(canvas, box);

        if (box.Node.Tag == "DvBarChart")
            PaintBarChart(canvas, box);

        if (box.Node.Tag == "DvPieChart")
            PaintPieChart(canvas, box);

        if (box.Node.Tag == "DvStepBar")
            PaintStepBar(canvas, box);

        if (box.Node.Tag == "DvSlider")
            PaintSlider(canvas, box, st, state);

        if (box.Node.Tag == "DvKnob")
            PaintKnob(canvas, box, state);

        if (box.Node.Tag is "DvCheckBox" or "DvRadio")
            PaintCheck(canvas, box, st, state);

        if (box.Node.Tag == "DvInput")
            PaintInput(canvas, box, st);

        if (box.Node.Tag == "DvSelect")
            PaintSelect(canvas, box, st);

        if (box.IsPicker)
            PaintPicker(canvas, box, st);

        if (box.Node.Tag == "DvIcon" && IconFont.TryResolve(box.Icon, out var icon))
        {
            using var ip = new SKPaint { IsAntialias = true, Color = st.Color.ToSK() };
            var c = new SKRect(rect.Left + st.Padding.Left, rect.Top + st.Padding.Top,
                rect.Right - st.Padding.Right, rect.Bottom - st.Padding.Bottom);
            IconFont.Draw(canvas, icon, new SKPoint(c.MidX, c.MidY), st.FontSize, ip);
        }

        if (box.Node.Tag == "DvProgress")
            PaintProgress(canvas, box, st);

        if (box.Node.Tag == "DvRing")
            PaintRing(canvas, box);

        if (box.Node.Tag == "DvAlarmBanner")
            PaintAlarmBanner(canvas, box, st, timestampMs);

        if (box.Node.Tag == "DvAlarmList")
            PaintAlarmList(canvas, box, timestampMs);

        if (box.Grid is not null)
            PaintGrid(canvas, box, st, timestampMs);

        if (box.Node.Tag == "DvTrend")
            PaintTrend(canvas, box, st);

        if (box.Node.Tag == "DvTank")
        {
            var tm = WidgetMetrics.Tank(rect);
            var range = box.TankMax - box.TankMin;

            // 임계 경계값 라벨(우측 여백) — zone 시작점 중 바닥(min) 초과만
            var marks = range > 0 && box.TankZoneMarks
                ? box.TankZones.Where(z => z.From > box.TankMin).Select(z => (z.From, z.Color)).ToList()
                : new List<(float From, DvColor Color)>();
            // 레이아웃: [벽] 3px 간격 · 6px 눈금 · 4px 간격 · 숫자
            float tickGap = tm.TickGap, tickLen = tm.TickLen, labelGap = tm.LabelGap;
            using var markFont = TextFont.Create("0", PartSize(box, "tick", tm.MarkFont), PartWeight(box, "tick", Roles.Weight("regular")));
            var gutter = marks.Count == 0
                ? 0f
                : marks.Max(m => markFont.MeasureText(m.From.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))
                  + tickGap + tickLen + labelGap + 1f;

            var inset = tm.FrameWidth;
            var body = new SKRect(rect.Left + inset, rect.Top + inset, rect.Right - inset - gutter, rect.Bottom - inset);
            var bodyR = MathF.Min(tm.CornerRadius, MathF.Max(0f, body.Width / 2f));
            var t = range <= 0 ? 0f : Math.Clamp((box.TankValue - box.TankMin) / range, 0f, 1f);

            var fillColor = TankFillColor(box);
            var levelTop = body.Bottom - t * body.Height;

            canvas.Save();
            canvas.ClipRoundRect(new SKRoundRect(body, bodyR, bodyR), SKClipOperation.Intersect, antialias: true);

            // 빈 용기 — 은은한 세로 그라데이션(유리 느낌)
            using (var empty = new SKPaint { IsAntialias = true, Color = ThemeColor("tank-empty-bottom") })
            {
                if (Roles.Look.Texture == LookTexture.Rich)
                    empty.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(body.Left, body.Top), new SKPoint(body.Left, body.Bottom),
                    new[]
                    {
                        ThemeColor("tank-empty-top"),
                        ThemeColor("tank-empty-bottom")
                    },
                    null, SKShaderTileMode.Clamp);
                canvas.DrawRect(body, empty);
            }

            // 액체 — 밝은 윗면→짙은 바닥 그라데이션 + 액면 하이라이트
            if (t > 0f)
            {
                using (var fill = new SKPaint { IsAntialias = true, Color = fillColor })
                {
                    if (Roles.Look.Texture == LookTexture.Rich)
                        fill.Shader = SKShader.CreateLinearGradient(
                        new SKPoint(body.Left, levelTop), new SKPoint(body.Left, body.Bottom),
                        new[] { Lighten(fillColor, 0.22f * Roles.Depth), fillColor },
                        null, SKShaderTileMode.Clamp);
                    canvas.DrawRect(new SKRect(body.Left, levelTop, body.Right, body.Bottom), fill);
                }

                using (var surface = new SKPaint
                       {
                           IsAntialias = true,
                           Style = SKPaintStyle.Stroke,
                           StrokeWidth = 2.5f * tm.Scale,
                           Color = Lighten(fillColor, 0.5f)
                       })
                {
                    canvas.DrawLine(body.Left, levelTop, body.Right, levelTop, surface);
                }
            }

            // 원통 음영 — 가장자리 어둡게, 왼쪽 1/3 하이라이트 (FsCylinderTank 참고). 질감 rich 에서만
            if (Roles.Look.Texture == LookTexture.Rich)
            using (var shade = new SKPaint { IsAntialias = true })
            {
                shade.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(body.Left, body.Top), new SKPoint(body.Right, body.Top),
                    new[]
                    {
                        Fade(new SKColor(0, 0, 0, 0x38), Roles.Depth), Fade(new SKColor(0xff, 0xff, 0xff, 0x1f), Roles.Depth),
                        new SKColor(0, 0, 0, 0), Fade(new SKColor(0, 0, 0, 0x30), Roles.Depth)
                    },
                    new[] { 0f, 0.3f, 0.55f, 1f }, SKShaderTileMode.Clamp);
                canvas.DrawRect(body, shade);
            }

            // 한계 — 몸통 안 얇은 점선(구간색). 바깥 눈금·숫자와 같은 높이
            if (marks.Count > 0)
            {
                using var dash = SKPathEffect.CreateDash([4f * tm.Scale, 3f * tm.Scale], 0);
                using var limit = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Roles.Stroke("outline"), PathEffect = dash };
                foreach (var (from, color) in marks)
                {
                    var ly = body.Bottom - Math.Clamp((from - box.TankMin) / range, 0f, 1f) * body.Height;
                    limit.Color = color.ToSK();
                    canvas.DrawLine(body.Left, ly, body.Right, ly, limit);
                }
            }

            canvas.Restore();

            // 테두리 — 얇고 부드럽게
            using (var frame = new SKPaint
                   {
                       IsAntialias = true,
                       Style = SKPaintStyle.Stroke,
                       StrokeWidth = tm.FrameWidth,
                       Color = ThemeColor("tank-frame")
                   })
            {
                canvas.DrawRoundRect(body, bodyR, bodyR, frame);
            }

            // 임계 경계 — 용기 바깥 우측에만 짧은 눈금 + 경계값 숫자(zone 색). 벽·액체와 겹치지 않게.
            if (marks.Count > 0)
            {
                using var tick = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = tm.FrameWidth,
                    StrokeCap = SKStrokeCap.Butt
                };
                using var markText = new SKPaint { IsAntialias = true };
                foreach (var (from, color) in marks)
                {
                    var zy = body.Bottom - Math.Clamp((from - box.TankMin) / range, 0f, 1f) * body.Height;
                    tick.Color = color.ToSK();
                    var tx0 = body.Right + tickGap;
                    canvas.DrawLine(tx0, zy, tx0 + tickLen, zy, tick);

                    markText.Color = color.ToSK();
                    var markLabel = from.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                    var mb = zy - (markFont.Metrics.Ascent + markFont.Metrics.Descent) / 2f;
                    canvas.DrawText(markLabel, tx0 + tickLen + labelGap, mb, SKTextAlign.Left, markFont, markText);
                }
            }

            // 값 칩 — 반투명 배경 + 대비 텍스트(채움색과 무관하게 항상 가독, 색은 테마 토큰). 값 + 단위(값 문법 H6)
            var value = FormatValue(box.TankValue, box.ValueFormat, box.Node.Tag);

            // 칩 글씨는 탱크 크기에 비례, 몸통 폭을 넘으면 폭에 맞춰 줄인다(최소 9)
            var chipPad = 16f * tm.Scale;
            var chipSize = PartSize(box, "value", tm.ChipFont);
            var chipWeight = PartWeight(box, "value", Roles.Weight("strong"));
            using (var probe = TextFont.Create(value, chipSize, chipWeight))
            using (var probeUnit = UnitFont(box, box.TankUnit, probe))
            {
                var need = ValueUnitWidth(value, box.TankUnit, probe, probeUnit) + chipPad;
                var avail = body.Width - 4f * tm.Scale;
                if (need > avail && need > 0)
                    chipSize = MathF.Max(9f, chipSize * avail / need);
            }

            using (var font = TextFont.Create(value, chipSize, chipWeight))
            using (var unitFont = UnitFont(box, box.TankUnit, font))
            {
                var tw = ValueUnitWidth(value, box.TankUnit, font, unitFont);
                var chipW = tw + chipPad * chipSize / tm.ChipFont;
                var chipH = font.Spacing + 6f * chipSize / 15f;
                var chip = new SKRect(
                    body.MidX - chipW / 2f, body.MidY - chipH / 2f,
                    body.MidX + chipW / 2f, body.MidY + chipH / 2f);
                using (var chipBg = new SKPaint
                       {
                           IsAntialias = true,
                           Color = ThemeColor("tank-chip-bg")
                       })
                    canvas.DrawRoundRect(chip, chipH / 2f, chipH / 2f, chipBg);

                var baseline = body.MidY - (font.Metrics.Ascent + font.Metrics.Descent) / 2f;
                // 정상 색(S2)을 안 쓰는 테마는 액체 색이 그대로라, 값 글자가 현재 구간색으로 상태를 알린다(게이지 값과 같은 방식)
                var chipInk = !Roles.Look.NormalColor && TankZoneColor(box) is { } zc ? zc : ThemeColor("tank-chip-fg");
                DrawValueUnit(canvas, box, value, box.TankUnit, body.MidX, baseline, font, unitFont, PartColor(box, "value", chipInk));
            }
        }

        if (box.Process is not null)
        {
            var c = BeginContent(canvas, box);
            PaintProcess(canvas, box, timestampMs);
            EndContent(canvas, c);
        }

        if (box.Equipment is not null)
            PaintEquipment(canvas, box, st, timestampMs);

        if (box.Instrument is not null)
            PaintInstrument(canvas, box, st);

        var clip = st.Overflow is Overflow.Hidden or Overflow.Scroll && box.Children.Count > 0;
        if (clip)
        {
            canvas.Save();
            canvas.ClipRoundRect(new SKRoundRect(rect, r, r), SKClipOperation.Intersect, antialias: true);
            if (box.IsScroller)
                canvas.Translate(-box.ScrollX, -box.ScrollY);
        }

        var content = BeginContent(canvas, box);
        // 컬링 — 지금 클립(스크롤 상자·부분 다시 그리기·창)에 닿지 않는 자식은 그리지 않는다(긴 스크롤 목록에서 화면 밖 상자를 훑지 않게)
        var visible = box.Children.Count > 1 && !NoCulling ? canvas.LocalClipBounds : Unbounded;
        for (var i = 0; i < box.Children.Count; i++)
        {
            var child = box.Children[i];
            if (PaintBoundsOf(child).IntersectsWith(visible))
                PaintAt(canvas, child, vm, state, timestampMs, unchecked(key * 31 + i + 1));
        }
        EndContent(canvas, content);

        if (clip)
            canvas.Restore();

        if (box.IsScroller)
        {
            // 둥근 모서리 상자면 스크롤바 트랙도 모서리 안으로(그리드 오른쪽 아래 등에서 삐져나오지 않게)
            canvas.Save();
            if (r > 0)
                canvas.ClipRoundRect(new SKRoundRect(rect, r, r), SKClipOperation.Intersect, antialias: true);
            PaintScrollBars(canvas, box);
            canvas.Restore();
        }
    }

    // 배경 그림이 그려지는 자리 — natural 은 원래 크기로 가운데(또는 offset 자리), 그 밖은 상자에 맞춤
    internal static SKRect BackgroundRect(SKImage image, SKRect rect, ComputedStyle st)
    {
        if (st.BackgroundSize != BackgroundFit.Natural)
            return FitRect(image, rect, st.BackgroundSize switch
            {
                BackgroundFit.Contain => Widgets.ImageFit.Contain,
                BackgroundFit.Fill => Widgets.ImageFit.Fill,
                _ => Widgets.ImageFit.Cover,
            });
        var (w, h) = ((float)image.Width, (float)image.Height);
        var (x, y) = st.BackgroundOffset is { } o ? (rect.Left + o.X, rect.Top + o.Y) : (rect.MidX - w / 2, rect.MidY - h / 2);
        return SKRect.Create(x, y, w, h);
    }

    // 그림을 상자에 맞춘 자리 — fill = 상자 그대로, cover·contain = 비율 유지(덮기·담기) 가운데. DvImage·background-image 공통
    // DvVideo — 소스의 현재 프레임(소스가 잠금 안에서 넘겨줌 — 그리는 동안 해제되지 않는다). 프레임 없으면 배경만, 오류면 가운데 글자
    private void PaintVideo(SKCanvas canvas, LayoutBox box, SKRect rect)
    {
        if (box.VideoError is { Length: > 0 } error)
        {
            using var font = TextFont.Create(error, Roles.Font("label"), weight: Roles.Weight("regular"));
            using var tp = new SKPaint { IsAntialias = true, Color = ThemeColor("text-muted") };
            canvas.Save();
            canvas.ClipRect(rect);
            var lines = WrapError(error, font, rect.Width - 16);
            var y = rect.MidY - (lines.Count - 1) * font.Spacing / 2 + font.Size * 0.35f;
            for (var i = 0; i < lines.Count; i++)
                canvas.DrawText(lines[i], rect.MidX, y + i * font.Spacing, SKTextAlign.Center, font, tp);
            canvas.Restore();
            return;
        }

        if (box.VideoSource is not { } source)
            return;
        var version = source.FrameVersion;
        source.UseFrame(image =>
        {
            var dest = FitRect(image, rect, box.ImageFit);
            canvas.Save();
            canvas.ClipRect(rect);
            using var paint = new SKPaint();
            canvas.DrawImage(image, dest, new SKSamplingOptions(SKFilterMode.Linear), paint);
            canvas.Restore();
        });
        box.VideoPainted = version;
    }

    // 오류 글자를 폭에 맞춰 단어 단위로 나눈다
    private static List<string> WrapError(string text, SKFont font, float width)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && font.MeasureText(next) > width)
            {
                lines.Add(line);
                line = word;
            }
            else
                line = next;
        }
        if (line.Length > 0)
            lines.Add(line);
        return lines;
    }

    private static SKRect FitRect(SKImage image, SKRect rect, Widgets.ImageFit fit)
    {
        var iw = (float)image.Width;
        var ih = (float)image.Height;
        if (fit == Widgets.ImageFit.Fill || iw <= 0 || ih <= 0)
            return rect;
        var scale = fit == Widgets.ImageFit.Cover
            ? MathF.Max(rect.Width / iw, rect.Height / ih)
            : MathF.Min(rect.Width / iw, rect.Height / ih);
        var dw = iw * scale;
        var dh = ih * scale;
        var dx = rect.Left + (rect.Width - dw) / 2f;
        var dy = rect.Top + (rect.Height - dh) / 2f;
        return new SKRect(dx, dy, dx + dw, dy + dh);
    }

    // 내용 배율(공정도 fit="scale-down") — 자식·배관을 그 배율로. 없으면 -1(아무것도 안 함), 돌려준 값을 EndContent 에
    private static int BeginContent(SKCanvas canvas, LayoutBox box)
    {
        if (!box.HasContentTransform)
            return -1;
        var saved = canvas.Save();
        canvas.Translate(box.ContentOffset.X, box.ContentOffset.Y);
        canvas.Scale(box.ContentScale);
        return saved;
    }

    private static void EndContent(SKCanvas canvas, int saved)
    {
        if (saved >= 0)
            canvas.RestoreToCount(saved);
    }

    private static readonly SKRect Unbounded = new(-1e9f, -1e9f, 1e9f, 1e9f);

    /// <summary>Test hook: paints every box (no culling) on this thread, to compare against culled painting.</summary>
    [ThreadStatic] internal static bool NoCulling;

    /// <summary>Test hook: the number of boxes painted on this thread.</summary>
    [ThreadStatic] internal static int PaintedBoxes;

    // 상자 밖으로 조금 나가 그려지는 것(안티에일리어싱·테두리 선·읽기 전용 점선·노브 그림자 등)의 여유
    private const float PaintSlack = 24f;

    /// <summary>
    /// The area <paramref name="box"/> and its children may paint into (culling): its rect, widened by content that does not fit (text wider or taller than the box),
    /// by shadows of any state style and by <see cref="PaintSlack"/>, plus the children's areas unless the box clips them,
    /// then moved by the transform of every state style (a transition between them stays inside their union).
    /// Unbounded (never culled) when the box or a child draws in ways the rect does not tell: a content scale, a custom widget, a process diagram, a video.
    /// Cached until any box's rect changes (<see cref="LayoutBox.RectVersion"/>).
    /// </summary>
    internal static SKRect PaintBoundsOf(LayoutBox box)
    {
        var version = LayoutBox.RectVersion;
        if (box.PaintBoundsAt == version)
            return box.PaintBounds;

        var bounds = OwnPaintBounds(box);
        if (bounds != Unbounded && !(box.Style.Overflow is Overflow.Hidden or Overflow.Scroll))
        {
            foreach (var c in box.Children)
            {
                var cb = PaintBoundsOf(c);
                if (cb == Unbounded)
                {
                    bounds = Unbounded;
                    break;
                }
                bounds.Union(cb);
            }
        }

        if (bounds != Unbounded)
        {
            var still = bounds;
            Transformed(ref bounds, still, box.Rect, box.Style);
            Transformed(ref bounds, still, box.Rect, box.StyleHover);
            Transformed(ref bounds, still, box.Rect, box.StylePress);
            Transformed(ref bounds, still, box.Rect, box.StyleDisabled);
        }

        box.PaintBounds = bounds;
        box.PaintBoundsAt = LayoutBox.RectVersion == version ? version : null; // 계산 중에 다른 스레드가 배치했으면 다음에 다시
        return bounds;
    }

    private static SKRect OwnPaintBounds(LayoutBox box)
    {
        if (box.Widget is not null || box.Process is not null || box.HasContentTransform || box.Node.Tag == "DvVideo")
            return Unbounded;
        if (ShapeGeometry.IsShape(box)) // 점이 상자 밖이거나 두께·화살촉이 넘쳐도 잘리지 않게
            return ShapeGeometry.Bounds(box);

        var rect = box.Rect;
        // 내용이 상자보다 크면(긴 낱말, 줄바꿈된 글이 줄 높이를 넘김) 정렬에 따라 어느 쪽으로든 넘칠 수 있다 — 양쪽으로 넓힌다.
        // 자식을 자르는 상자는 넘친 내용이 잘려 안 보이므로 넓히지 않는다
        float overW = 0, overH = 0;
        if (box.Style.Overflow is not (Overflow.Hidden or Overflow.Scroll))
        {
            if (box.MeasureCache is var (mw, mh))
                (overW, overH) = (MathF.Max(overW, mw - rect.Width), MathF.Max(overH, mh - rect.Height));
            if (box.MeasureCacheAt is var (aw, ah))
                (overW, overH) = (MathF.Max(overW, aw - rect.Width), MathF.Max(overH, ah - rect.Height));
        }
        // 글 — 고정 크기 상자에서도 넘쳐 그려진다(측정 캐시는 스타일 크기를 따름). 가장 넓은 문단 폭과 줄 수 × 글자 크기의 2배(줄 간격보다 넉넉히)로
        if (box.ResolvedText is { Length: > 0 } text)
        {
            var st = box.Style;
            var size = MathF.Max(st.FontSize, MathF.Max(box.StyleHover?.FontSize ?? 0, MathF.Max(box.StylePress?.FontSize ?? 0, box.StyleDisabled?.FontSize ?? 0)));
            var innerW = rect.Width - st.Padding.Horizontal;
            var lines = TextLineCount(box, st, text, innerW);
            overW = MathF.Max(overW, (box.TextLines?.Width ?? size * text.Length) * size / MathF.Max(st.FontSize, 1f) - innerW);
            overH = MathF.Max(overH, lines * size * 2f - (rect.Height - st.Padding.Vertical));
        }
        var bounds = SKRect.Inflate(rect, overW + PaintSlack, overH + PaintSlack);
        AddShadow(ref bounds, rect, box.Style);
        AddShadow(ref bounds, rect, box.StyleHover);
        AddShadow(ref bounds, rect, box.StylePress);
        AddShadow(ref bounds, rect, box.StyleDisabled);
        return bounds;
    }

    // 그리는 줄 수 — 측정 때 나눈 줄이 있으면 그대로, 없으면 그리기와 같은 방법으로 나눈다(TextLinesFor)
    private static int TextLineCount(LayoutBox box, ComputedStyle st, string text, float innerW)
    {
        var width = st.NoWrap == true ? (float?)null : innerW;
        if (box.TextLines is { } known && known.CountAt(width) is { } n)
            return n;
        using var font = TextFont.Create(text, st.FontSize, st.FontWeight, st.FontFamily);
        return LayoutEngine.TextLinesFor(box, st, font, innerW).Count;
    }

    // transform 이 그리는 자리 — 상자 가운데 기준 배율 뒤 이동(PaintAt 과 같은 순서). 전환 중 값은 변환 없음·각 상태 값 사이(끝점의 합집합 안)
    private static void Transformed(ref SKRect bounds, SKRect still, SKRect rect, ComputedStyle? st)
    {
        if (st is null || st.Transform.IsIdentity)
            return;
        var xf = st.Transform;
        float X(float x) => rect.MidX + xf.Tx + (x - rect.MidX) * xf.Sx;
        float Y(float y) => rect.MidY + xf.Ty + (y - rect.MidY) * xf.Sy;
        var (l, r) = (X(still.Left), X(still.Right));
        var (t, b) = (Y(still.Top), Y(still.Bottom));
        bounds.Union(new SKRect(MathF.Min(l, r), MathF.Min(t, b), MathF.Max(l, r), MathF.Max(t, b)));
    }

    private static void AddShadow(ref SKRect bounds, SKRect rect, ComputedStyle? st)
    {
        if (st?.Shadow is not { } sh)
            return;
        var s = new SKRect(rect.Left + sh.Dx, rect.Top + sh.Dy, rect.Right + sh.Dx, rect.Bottom + sh.Dy);
        bounds.Union(SKRect.Inflate(s, sh.Blur + PaintSlack, sh.Blur + PaintSlack));
    }

    // DvSegment(fill 아님) — 상자가 grow·stretch 로 넓어져도 배경·테두리·그림자는 항목까지만(뒤에 빈 배경이 남지 않게)
    internal static SKRect SegmentFitRect(LayoutBox box, ComputedStyle st)
    {
        var rect = box.Rect;
        if (box.Children.Count == 0)
            return rect;
        var right = box.Children.Max(c => c.Rect.Right) + st.Padding.Right;
        return right < rect.Right ? new SKRect(rect.Left, rect.Top, right, rect.Bottom) : rect;
    }

    // 선 모양 — dashed = 두께에 비례하는 선·틈, dotted = 두께만 한 둥근 점을 두께 간격으로(둥근 끝 + 길이 0 선분). solid = null
    internal static SKPathEffect? LineDash(BorderLine line, float width, SKPaint paint)
    {
        switch (line)
        {
            case BorderLine.Dashed:
                return SKPathEffect.CreateDash(new[] { 4f + width * 2, 3f + width }, 0);
            case BorderLine.Dotted:
                paint.StrokeCap = SKStrokeCap.Round;
                return SKPathEffect.CreateDash(new[] { 0.001f, width * 2 }, 0);
            default:
                return null;
        }
    }

    private static void DrawBorder(SKCanvas canvas, SKRect rect, ComputedStyle st)
    {
        if (st.BorderWidth <= 0 || st.BorderColor is not { } bc)
            return;
        using var p = new SKPaint
        {
            IsAntialias = true,
            Color = bc.ToSK(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = st.BorderWidth,
        };
        using var dash = LineDash(st.BorderStyle, st.BorderWidth, p);
        p.PathEffect = dash;
        // CSS 처럼 상자 안쪽에 — 선 중심을 두께 절반만큼 안으로(경계에 걸치면 절반이 밖으로 나가 흐려진다)
        var half = st.BorderWidth / 2f;
        var inner = SKRect.Inflate(rect, -half, -half);
        var r = MathF.Max(0f, st.BorderRadius - half);
        canvas.DrawRoundRect(inner, r, r, p);
    }

    // 넘치는 축에만 — 옅은 트랙 + 둥근 손잡이(뷰포트 안쪽 가장자리에 겹침)
    private void PaintScrollBars(SKCanvas canvas, LayoutBox box)
    {
        using var track = new SKPaint { IsAntialias = true, Color = ThemeColor("scrollbar-track") };
        using var thumb = new SKPaint { IsAntialias = true, Color = ThemeColor("scrollbar-thumb") };
        var rr = Interaction.ScrollBars.Thickness / 2f;

        if (Interaction.ScrollBars.VerticalTrack(box) is { } vt)
            canvas.DrawRoundRect(vt, rr, rr, track);
        if (Interaction.ScrollBars.VerticalThumb(box) is { } vth)
            canvas.DrawRoundRect(vth, rr, rr, thumb);
        if (Interaction.ScrollBars.HorizontalTrack(box) is { } ht)
            canvas.DrawRoundRect(ht, rr, rr, track);
        if (Interaction.ScrollBars.HorizontalThumb(box) is { } hth)
            canvas.DrawRoundRect(hth, rr, rr, thumb);
    }

    // 커스텀 위젯 — 상자로 잘라 내용 영역(패딩 안)을 넘긴다. 예외는 화면에 한 번 알리고(재빌드 전까지) 빨간 테두리로 표시
    // 그리는 화면 — 위젯 Paint 의 ctx.ToWindow·FromWindow 가 쓴다(DvRenderer 처럼 화면 없이 그리면 null = 그대로)
    internal DvSurface? Owner { get; init; }

    private void PaintWidget(SKCanvas canvas, LayoutBox box, Widgets.DvWidget widget, SKRect rect, ComputedStyle st, long timestampMs, InteractionState? state)
    {
        var pad = st.Padding;
        var content = new SKRect(rect.Left + pad.Left, rect.Top + pad.Top, rect.Right - pad.Right, rect.Bottom - pad.Bottom);
        var saved = canvas.Save();
        canvas.ClipRect(rect);
        try
        {
            widget.Paint(canvas, content, new Widgets.DvWidgetContext(box, _theme, timestampMs, state: state, place: Owner));
        }
        catch (Exception ex)
        {
            canvas.RestoreToCount(saved);
            saved = canvas.Save();
            Interaction.HandlerErrors.ReportRead(ex, "Paint", widget.GetType().Name, box.Node.Tag);
            using var red = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Roles.Stroke("emphasis"), Color = ThemeColor("tone-danger") };
            canvas.DrawRect(SKRect.Inflate(rect, -1, -1), red);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    private SKColor ThemeColor(string token) => ThemeResolver.Color(_theme, token);

    // ::part() 덮어쓰기 — 규칙이 정한 값만 바꾼다
    private static float PartSize(LayoutBox box, string part, float size) => box.Part(part)?.FontSize ?? size;
    private static int PartWeight(LayoutBox box, string part, int weight) => box.Part(part)?.FontWeight ?? weight;
    private static SKColor PartColor(LayoutBox box, string part, SKColor color) => box.Part(part)?.Color ?? color;

    // 상호작용 상태 기준(docs/superpowers/specs/2026-11-30-interaction-state-standard.md) — hover = 글자색 덮개(overlay.hover),
    // 누름 = 검정 덮개(overlay.press). 누르는 면 위에 한 장만 칠하고 테두리·글자·모양은 그대로. 비활성 상자에는 없다.
    // 스타일로 그리는 내장 컨트롤 — 버튼과 라이브러리가 만드는 항목(세그먼트·목록·트리·탭·접는 패널 머리)
    internal static bool IsStateControl(LayoutBox b) => b.Node.Tag is "DvButton" or "DvSegmentItem" or "DvListItem" or "DvTreeItem" or "DvTabItem" or "DvExpanderHeader";

    internal static SKColor? StateLayerColor(LayoutBox box, SKColor ink, InteractionState? state)
    {
        if (box.Disabled || state is null)
            return null;
        if (ReferenceEquals(state.Press, box))
            return SKColors.Black.WithAlpha(Roles.Alpha("overlay.press"));
        if (ReferenceEquals(state.Hover, box))
            return ink.WithAlpha((byte)MathF.Round(ink.Alpha / 255f * Roles.Alpha("overlay.hover")));
        return null;
    }

    // 사용자가 hover·press 스타일을 적은 요소는 적힌 대로 그리고 덮개를 얹지 않는다
    private static SKColor? StateLayer(LayoutBox box, ComputedStyle st, InteractionState? state)
        => IsStateControl(box) && box.StyleHover is null && box.StylePress is null ? StateLayerColor(box, st.Color.ToSK(), state) : null;

    // 면 색에 덮개 한 장을 섞은 색 — 그리는 코드가 면 색을 직접 정하는 곳(체크·토글·슬라이더·노브·키보드·그리드·드롭다운)
    internal static SKColor Layered(SKColor fill, SKColor? layer)
    {
        if (layer is not { } l || l.Alpha == 0)
            return fill;
        var t = l.Alpha / 255f;
        return new SKColor((byte)MathF.Round(fill.Red + (l.Red - fill.Red) * t), (byte)MathF.Round(fill.Green + (l.Green - fill.Green) * t),
            (byte)MathF.Round(fill.Blue + (l.Blue - fill.Blue) * t), fill.Alpha);
    }

    private static ComputedStyle Effective(LayoutBox box, InteractionState? state)
    {
        // 비활성 상자는 포인터 반응(press·hover)을 그리지 않는다 — disabled-style 이 없으면 기본 스타일
        if (box.Disabled)
            return box.StyleDisabled ?? box.Style;

        if (state is not null && ReferenceEquals(state.Press, box) && box.StylePress is { } p)
            return p;

        if (state is not null && ReferenceEquals(state.Hover, box) && box.StyleHover is { } h)
            return h;

        return box.Style;
    }

    private static SKShader MakeShader(LinearGradient g, SKRect rect)
    {
        var rad = (g.AngleDeg - 90) * MathF.PI / 180f;
        var cx = rect.MidX;
        var cy = rect.MidY;
        var hx = MathF.Cos(rad) * rect.Width / 2;
        var hy = MathF.Sin(rad) * rect.Height / 2;
        var p0 = new SKPoint(cx - hx, cy - hy);
        var p1 = new SKPoint(cx + hx, cy + hy);
        var colors = g.Stops.Select(c => c.ToSK()).ToArray();
        return SKShader.CreateLinearGradient(p0, p1, colors, null, SKShaderTileMode.Clamp);
    }

    private static void DrawGaugeZones(SKCanvas canvas, LayoutBox box, SKRect oval, float startAngle, float sweep, float stroke)
    {
        if (box.GaugeZones.Count == 0)
            return;

        var range = box.GaugeMax - box.GaugeMin;
        if (range <= 0)
            return;

        foreach (var z in box.GaugeZones)
        {
            var z0 = Math.Clamp((z.From - box.GaugeMin) / range, 0f, 1f);
            var z1 = Math.Clamp((z.To - box.GaugeMin) / range, 0f, 1f);
            using var zonePaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = stroke,
                StrokeCap = SKStrokeCap.Butt,
                Color = z.Color.ToSK()
            };
            using var path = new SKPath();
            path.AddArc(oval, startAngle + z0 * sweep, (z1 - z0) * sweep);
            canvas.DrawPath(path, zonePaint);
        }
    }

    private static SKColor? ZoneColorAt(LayoutBox box)
    {
        foreach (var z in box.GaugeZones)
            if (box.GaugeValue >= z.From && box.GaugeValue <= z.To)
                return z.Color.ToSK();

        return null;
    }

    private static SKColor? TankZoneColor(LayoutBox box)
    {
        foreach (var z in box.TankZones)
            if (box.TankValue >= z.From && box.TankValue <= z.To)
                return z.Color.ToSK();
        return null;
    }

    // 액체 색 — 현재 구간색(정상 색 S2 look.normal-color 가 on 일 때만) > color > medium(process-pipe-{매체}) > tank-fill.
    // S2 off 면 구간이 액체 색을 바꾸지 않는다(한계는 한계선·값 칩이 알림)
    private SKColor TankFillColor(LayoutBox box)
    {
        if (Roles.Look.NormalColor)
            foreach (var z in box.TankZones)
                if (box.TankValue >= z.From && box.TankValue <= z.To)
                    return z.Color.ToSK();

        if (box.TankColor is { } c)
            return c.ToSK();
        return box.TankMedium switch
        {
            "water" => ThemeColor("process-pipe-water"),
            "steam" => ThemeColor("process-pipe-steam"),
            "air" => ThemeColor("process-pipe-air"),
            "gas" => ThemeColor("process-pipe-gas"),
            "oil" => ThemeColor("process-pipe-oil"),
            "acid" => ThemeColor("process-pipe-acid"),
            _ => ThemeColor("tank-fill"),
        };
    }

    private static SKColor Lighten(SKColor c, float f) => new(
        (byte)(c.Red + (255 - c.Red) * f),
        (byte)(c.Green + (255 - c.Green) * f),
        (byte)(c.Blue + (255 - c.Blue) * f),
        c.Alpha);
}
