using Devinno.UI;
using Devinno.UI.Layout;
using Devinno.UI.Styling;
using SkiaSharp;
using Xunit;

// 누름 표시 — 주 버튼·켜진 래칭 버튼은 평소 primary, 누르면 primary-press 로 바뀐다(터치에서도 누름이 보이게).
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

    [Fact]
    public void A_press_style_with_its_own_fill_is_drawn_as_written()
    {
        var (_, pressed) = Fill("<DvButton variant=\"primary\" text=\"Go\" style=\"width:200\" press-style=\"background:#ff0000\"/>", DvTheme.Dark);
        Assert.Equal(new SKColor(0xff, 0, 0), pressed);
    }
}
