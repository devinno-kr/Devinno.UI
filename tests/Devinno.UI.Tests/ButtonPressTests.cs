using Devinno.UI;
using Devinno.UI.Layout;
using Devinno.UI.Styling;
using SkiaSharp;
using Xunit;

// 누름 표시 — 주 버튼·켜진 래칭 버튼은 누르면 primary-press 로 바뀌고, 누름 스타일이 채움을 그대로 두는 버튼은 글자색을 overlay.press 만큼 덮는다(터치에서도 누름이 보이게).
public class ButtonPressTests
{
    private const float W = 400, H = 120;

    public sealed class Vm { public bool On { get; set; } = true; }

    public static TheoryData<string> Themes => new() { "Light", "Dark", "Graphite", "Carbon" };

    private static DvTheme Theme(string n) => n switch { "Light" => DvTheme.Light, "Graphite" => DvTheme.Graphite, "Carbon" => DvTheme.Carbon, _ => DvTheme.Dark };

    private static IEnumerable<LayoutBox> All(LayoutBox b) => new[] { b }.Concat(b.Children.SelectMany(All));

    // 버튼 왼쪽 안쪽(글자·둥근 모서리 밖) 한 점의 색 — 평소 / 누른 채
    private static (SKColor Idle, SKColor Pressed) Fill(string button, DvTheme theme)
    {
        var s = new DvSurface($"<DvScreen style=\"padding:20\">{button}</DvScreen>", new Vm(), theme);
        s.Layout(W, H);
        var box = All(s.Root!).First(b => b.Node.Tag == "DvButton");
        var at = new SKPoint(box.Rect.MidX, box.Rect.MidY);
        var (x, y) = ((int)box.Rect.Left + 8, (int)box.Rect.MidY);

        SKColor Pixel()
        {
            using var bmp = new SKBitmap((int)W, (int)H);
            using var c = new SKCanvas(bmp);
            s.RenderTo(c, W, H);
            return bmp.GetPixel(x, y);
        }

        var rest = Pixel();
        s.PointerDown(at);
        var pressed = Pixel();
        s.PointerUp(at);
        return (rest, pressed);
    }

    private static SKColor Over(SKColor fill, SKColor ink, float a)
    {
        byte Mix(byte f, byte i) => (byte)Math.Round(i * a + f * (1 - a));
        return new SKColor(Mix(fill.Red, ink.Red), Mix(fill.Green, ink.Green), Mix(fill.Blue, ink.Blue));
    }

    private static void Near(SKColor expected, SKColor actual)
        => Assert.True(Math.Abs(expected.Red - actual.Red) <= 2 && Math.Abs(expected.Green - actual.Green) <= 2 && Math.Abs(expected.Blue - actual.Blue) <= 2,
            $"expected {expected}, got {actual}");

    [Theory]
    [MemberData(nameof(Themes))]
    public void Primary_button_fills_with_primary_and_darkens_to_primary_press(string name)
    {
        var t = Theme(name);
        var (idle, pressed) = Fill("<DvButton variant=\"primary\" text=\"Start\" style=\"width:200\"/>", t);
        Assert.Equal(ThemeResolver.Color(t, "primary"), idle);
        Assert.Equal(ThemeResolver.Color(t, "primary-press"), pressed);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Latching_button_that_is_on_fills_like_the_primary_button(string name)
    {
        var t = Theme(name);
        var (idle, pressed) = Fill("<DvButton text=\"Pump\" value=\"{Bind On}\" style=\"width:200\"/>", t);
        Assert.Equal(ThemeResolver.Color(t, "primary"), idle);
        Assert.Equal(ThemeResolver.Color(t, "primary-press"), pressed);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void A_press_style_that_keeps_the_fill_gets_the_text_color_laid_over(string name)
    {
        var t = Theme(name);
        var (idle, pressed) = Fill("<DvButton text=\"Go\" style=\"width:200; background:#336699\" press-style=\"background:#336699\"/>", t);
        Assert.Equal(new SKColor(0x33, 0x66, 0x99), idle);
        Near(Over(idle, ThemeResolver.Color(t, "text"), ThemeResolver.Number(t, "overlay.press")), pressed);
    }

    [Fact]
    public void A_press_style_with_its_own_fill_is_drawn_as_written()
    {
        var (_, pressed) = Fill("<DvButton variant=\"primary\" text=\"Go\" style=\"width:200\" press-style=\"background:#ff0000\"/>", DvTheme.Dark);
        Assert.Equal(new SKColor(0xff, 0, 0), pressed);
    }

    [Fact]
    public void A_box_that_is_not_a_button_gets_no_tint()
    {
        var s = new DvSurface("<DvScreen style=\"padding:20\"><DvBox onclick=\"X\" style=\"width:200; height:40; background:#336699\" press-style=\"opacity:1\"/></DvScreen>", new Vm(), DvTheme.Dark);
        s.Layout(W, H);
        var box = All(s.Root!).First(b => b.Node.Tag == "DvBox");
        s.PointerDown(new SKPoint(box.Rect.MidX, box.Rect.MidY));
        using var bmp = new SKBitmap((int)W, (int)H);
        using var c = new SKCanvas(bmp);
        s.RenderTo(c, W, H);
        Assert.Equal(new SKColor(0x33, 0x66, 0x99), bmp.GetPixel((int)box.Rect.Left + 8, (int)box.Rect.MidY));
    }
}
