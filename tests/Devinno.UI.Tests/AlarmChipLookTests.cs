using Devinno.UI;
using Devinno.UI.Alarms;
using Devinno.UI.Layout;
using Devinno.UI.Styling;
using SkiaSharp;
using Xunit;

// 배너의 등급 칩 — 등급색 면 위에 놓이므로 등급·테마와 상관없이 같은 칩(alarm-chip 채움 + alarm-chip-fg 글자).
// 배너 바탕은 등급색 그대로.
public class AlarmChipLookTests
{
    public sealed class Vm
    {
        private DateTime _t = new(2026, 11, 30, 9, 0, 0);
        public Vm(AlarmPriority p)
        {
            Log = new AlarmLog(10, () => _t = _t.AddSeconds(1));
            Log.Raise(p, "message", "TT-101");
        }
        public AlarmLog Log { get; }
        public IReadOnlyList<AlarmRow> Alarms => Log.Rows;
    }

    public static TheoryData<string, AlarmPriority> Cases()
    {
        var d = new TheoryData<string, AlarmPriority>();
        foreach (var t in new[] { "Light", "Dark", "Graphite", "Carbon" })
            foreach (var p in new[] { AlarmPriority.Critical, AlarmPriority.Major, AlarmPriority.Minor })
                d.Add(t, p);
        return d;
    }

    private static DvTheme Theme(string n) => n switch { "Light" => DvTheme.Light, "Graphite" => DvTheme.Graphite, "Carbon" => DvTheme.Carbon, _ => DvTheme.Dark };

    private static IEnumerable<LayoutBox> All(LayoutBox b) => new[] { b }.Concat(b.Children.SelectMany(All));

    private static (SKBitmap Bmp, LayoutBox Box) Render(string tag, DvTheme theme, AlarmPriority p)
    {
        var s = new DvSurface($"<DvScreen><{tag} items=\"{{Alarms}}\" style=\"width:600\"/></DvScreen>", new Vm(p), theme);
        s.Layout(640, 240);
        var bmp = new SKBitmap(640, 240);
        using var c = new SKCanvas(bmp);
        s.RenderTo(c, 640, 240, 0);
        return (bmp, All(s.Root!).First(b => b.Node.Tag == tag));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Banner_chip_is_the_same_chip_for_every_priority(string name, AlarmPriority p)
    {
        var t = Theme(name);
        var (bmp, box) = Render("DvAlarmBanner", t, p);
        using (bmp)
            Assert.Equal(ThemeResolver.Color(t, "alarm-chip"), bmp.GetPixel((int)box.Rect.Left + 16, (int)box.Rect.MidY));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Banner_bar_keeps_the_priority_color(string name, AlarmPriority p)
    {
        var t = Theme(name);
        var token = p switch { AlarmPriority.Critical => "alarm-critical", AlarmPriority.Major => "alarm-major", _ => "alarm-minor" };
        var (banner, bb) = Render("DvAlarmBanner", t, p);
        using (banner)
            Assert.Equal(ThemeResolver.Color(t, token), banner.GetPixel((int)bb.Rect.Left + 4, (int)bb.Rect.MidY));
    }
}
