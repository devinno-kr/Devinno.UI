using Devinno.UI;
using Devinno.UI.Layout;
using Devinno.UI.Painting;
using Devinno.UI.Styling;
using SkiaSharp;
using Xunit;

// 상호작용 상태 기준(docs/superpowers/specs/2026-11-30-interaction-state-standard.md) — 모든 버튼이 같은 규칙:
// hover = 글자색 덮개(overlay.hover), 누름 = 검정 덮개(overlay.press). 테두리·글자는 그대로, 비활성은 평소 모양을 opacity.disabled 로.
public class ButtonPressTests
{
    private const float W = 400, H = 120;

    public sealed class Vm { public bool On { get; set; } = true; }

    public static TheoryData<string, string> Variants()
    {
        var d = new TheoryData<string, string>();
        foreach (var t in new[] { "Light", "Dark", "Graphite", "Carbon" })
            foreach (var v in new[] { "primary", "secondary", "danger", "ghost", "on" })
                d.Add(t, v);
        return d;
    }

    private static DvTheme Theme(string n) => n switch { "Light" => DvTheme.Light, "Graphite" => DvTheme.Graphite, "Carbon" => DvTheme.Carbon, _ => DvTheme.Dark };

    private static string Markup(string variant, string extra = "") => variant == "on"
        ? $"<DvButton text=\"Pump\" value=\"{{Bind On}}\" style=\"width:200\"{extra}/>"
        : $"<DvButton variant=\"{variant}\" text=\"Go\" style=\"width:200\"{extra}/>";

    private static IEnumerable<LayoutBox> All(LayoutBox b) => new[] { b }.Concat(b.Children.SelectMany(All));

    // 버튼 안쪽(테두리·글자 밖) 한 점, 테두리 한 점 — 평소 / 올라감 / 누름
    private static (SKColor[] Fill, SKColor[] Edge, LayoutBox Box) Look(string button, DvTheme theme)
    {
        var s = new DvSurface($"<DvScreen class=\"page\" style=\"padding:20\">{button}</DvScreen>", new Vm(), theme);
        s.Layout(W, H);
        var box = All(s.Root!).First(b => b.Node.Tag == "DvButton");
        var at = new SKPoint(box.Rect.MidX, box.Rect.MidY);
        var (fx, fy) = ((int)box.Rect.Left + 10, (int)box.Rect.MidY);
        var (ex, ey) = ((int)box.Rect.Left, (int)box.Rect.MidY);

        (SKColor, SKColor) Px()
        {
            using var bmp = new SKBitmap((int)W, (int)H);
            using var c = new SKCanvas(bmp);
            s.RenderTo(c, W, H);
            return (bmp.GetPixel(fx, fy), bmp.GetPixel(ex, ey));
        }

        var idle = Px();
        s.PointerMove(at);
        var hover = Px();
        s.PointerDown(at);
        var press = Px();
        s.PointerUp(at);
        return ([idle.Item1, hover.Item1, press.Item1], [idle.Item2, hover.Item2, press.Item2], box);
    }

    private static void Near(SKColor expected, SKColor actual, string what)
        => Assert.True(Math.Abs(expected.Red - actual.Red) <= 2 && Math.Abs(expected.Green - actual.Green) <= 2 && Math.Abs(expected.Blue - actual.Blue) <= 2,
            $"{what}: expected {expected}, got {actual}");

    [Theory]
    [MemberData(nameof(Variants))]
    public void Hover_lays_the_text_color_and_press_lays_black_over_the_same_fill(string name, string variant)
    {
        var t = Theme(name);
        var (fill, _, box) = Look(Markup(variant), t);
        var ink = box.Style.Color.ToSK();
        var hover = ink.WithAlpha((byte)Math.Round(ink.Alpha / 255f * Math.Round(ThemeResolver.Number(t, "overlay.hover") * 255)));
        var press = SKColors.Black.WithAlpha((byte)Math.Round(ThemeResolver.Number(t, "overlay.press") * 255));
        Near(Painter.Layered(fill[0], hover), fill[1], $"{name} {variant} hover");
        Near(Painter.Layered(fill[0], press), fill[2], $"{name} {variant} press");
        Assert.NotEqual(fill[0], fill[2]); // 터치(hover 없음)에서도 누름이 보인다
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Hover_and_press_keep_the_border(string name, string variant)
    {
        if (variant is not ("secondary" or "danger")) // 테두리가 있는 버튼 — 덮개는 테두리 안쪽 면만
            return;
        var (_, edge, _) = Look(Markup(variant), Theme(name));
        Assert.Equal(edge[0], edge[1]);
        Assert.Equal(edge[0], edge[2]);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Primary_and_latching_on_fill_with_primary_press(string name, string variant)
    {
        if (variant is not ("primary" or "on"))
            return;
        var t = Theme(name);
        var (fill, _, _) = Look(Markup(variant), t);
        Assert.Equal(ThemeResolver.Color(t, "primary-press"), fill[0]);
    }

    [Fact]
    public void A_user_press_style_is_drawn_as_written_without_a_layer()
    {
        var (fill, _, _) = Look("<DvButton variant=\"primary\" text=\"Go\" style=\"width:200\" press-style=\"background:#ff0000\"/>", DvTheme.Dark);
        Assert.Equal(new SKColor(0xff, 0, 0), fill[2]);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Disabled_keeps_the_look_dimmed_and_ignores_the_pointer(string name, string variant)
    {
        var t = Theme(name);
        var (fill, edge, _) = Look(Markup(variant, " disabled=\"true\""), t);
        Assert.Equal(fill[0], fill[1]);
        Assert.Equal(fill[0], fill[2]);
        Assert.Equal(edge[0], edge[2]);
        var (enabled, _, _) = Look(Markup(variant), t);
        if (variant is "primary" or "on") // 채움이 있는 버튼 — 평소 채움을 바탕 위에 opacity.disabled 로
            Assert.NotEqual(enabled[0], fill[0]);
    }
}
