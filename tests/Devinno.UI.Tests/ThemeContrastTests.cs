using Devinno.UI.Styling;
using SkiaSharp;
using Xunit;

// 내장 네 테마의 글자 대비 — WCAG 2.x 대비비. 본문·작은 글자 4.5:1 이상(큰 값 글자 3:1 은 같은 쌍이 4.5 를 넘으므로 따로 안 봄).
// 반투명 바탕(-soft)은 surface 위에 합성해서 잰다.
public class ThemeContrastTests
{
    private static readonly string[] Tones = ["neutral", "info", "success", "warning", "danger"];
    private static readonly string[] States = ["run", "stop", "fault", "warn", "manual", "off"];

    // (글자, 바탕) — 바탕 위에 실제로 그 글자가 놓이는 쌍
    private static IEnumerable<(string Fg, string Bg)> TextPairs()
    {
        foreach (var bg in new[] { "background", "surface", "surface-raised", "surface-overlay" })
            yield return ("text", bg);
        foreach (var bg in new[] { "background", "surface", "surface-raised" })
            yield return ("text-muted", bg);
        yield return ("primary-fg", "primary-press"); // 흰 글자·표시를 올리는 채움 — 주 버튼·켜진 항목·체크 표시(hover·누름 덮개는 아래 시험)
        yield return ("primary", "surface-raised"); // 선택된 탭 글자
        yield return ("primary", "surface");
        yield return ("grid-header-fg", "grid-header");
        foreach (var bg in new[] { "grid-row", "grid-row-alt", "grid-row-hover", "grid-row-selected" })
            yield return ("text", bg);
        yield return ("grid-summary-fg", "grid-summary");
        yield return ("kbd-key-fg", "kbd-key");
        yield return ("kbd-key-special-fg", "kbd-key-special");
        // 알람 등급 글자(alarm-*-fg)는 대비 대신 '모든 등급 흰 글자'로 통일 — 아래 Alarm_text_is_white_for_every_priority
        foreach (var a in new[] { "comm-alarm", "alarm-chip" })
            yield return (a + "-fg", a);
        yield return ("tank-chip-fg", "tank-chip-bg");
        foreach (var t in Tones)
        {
            yield return ($"tone-{t}-fg", $"tone-{t}-soft");
            yield return ($"tone-{t}-fg", "surface");
        }

        foreach (var s in States)
        {
            yield return ($"state-{s}-fg", $"state-{s}-soft");
            yield return ($"state-{s}-fg", "surface");
        }
    }

    public static TheoryData<string> Themes => new() { "Light", "Dark", "Graphite", "Carbon" };

    // Light 는 운전 초록(#16a34a)과 꺼짐 회색(#94a3b8)의 밝기 차가 작다(1.29) — 색상 차로만 구분된다. 고칠지는 따로 정한다(state-run·lamp-off 가 함께 바뀌는 결정).
    public static TheoryData<string> LampThemes => new() { "Dark", "Graphite", "Carbon" };

    private static DvTheme Theme(string name) => name switch { "Light" => DvTheme.Light, "Dark" => DvTheme.Dark, "Graphite" => DvTheme.Graphite, _ => DvTheme.Carbon };

    [Theory]
    [MemberData(nameof(Themes))]
    public void Text_pairs_reach_wcag_aa(string name)
    {
        var theme = Theme(name);
        var fails = TextPairs()
            .Select(p => (p.Fg, p.Bg, Ratio: Contrast(theme, p.Fg, p.Bg)))
            .Where(p => p.Ratio < 4.5)
            .Select(p => $"{p.Fg} on {p.Bg} = {p.Ratio:0.00}")
            .ToList();
        Assert.True(fails.Count == 0, $"{name}: text pairs below 4.5:1 — " + string.Join("; ", fails));
    }

    // 배너·목록 칩의 등급 글자는 등급과 테마에 상관없이 흰색(목록 칩은 외곽선으로 밝은 등급색 위에서도 읽힌다)
    [Theory]
    [MemberData(nameof(Themes))]
    public void Alarm_text_is_white_for_every_priority(string name)
    {
        foreach (var a in new[] { "alarm-critical-fg", "alarm-major-fg", "alarm-minor-fg" })
            Assert.Equal(SKColors.White, Color(Theme(name), a));
    }

    // 상태 덮개(hover = 글자색 overlay.hover, 누름 = 검정 overlay.press)를 얹은 주 버튼 위 글자도 4.5:1
    [Theory]
    [MemberData(nameof(Themes))]
    public void Primary_button_text_reads_under_the_state_layers(string name)
    {
        var t = Theme(name);
        var fill = Color(t, "primary-press");
        var fg = Color(t, "primary-fg");
        var hover = Devinno.UI.Painting.Painter.Layered(fill, fg.WithAlpha((byte)Math.Round(ThemeResolver.Number(t, "overlay.hover") * 255)));
        var press = Devinno.UI.Painting.Painter.Layered(fill, SKColors.Black.WithAlpha((byte)Math.Round(ThemeResolver.Number(t, "overlay.press") * 255)));
        Assert.True(Ratio(fg, hover) >= 4.5, $"{name} hover {Ratio(fg, hover):0.00}");
        Assert.True(Ratio(fg, press) >= 4.5, $"{name} press {Ratio(fg, press):0.00}");
    }

    private static double Ratio(SKColor a, SKColor b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    [Theory]
    [MemberData(nameof(LampThemes))]
    public void A_running_lamp_stands_apart_from_an_off_lamp(string name)
    {
        // 그림 요소 대비(WCAG 1.4.11) 3:1 — 켜짐(state-run)과 꺼짐(lamp-off)
        Assert.True(Contrast(Theme(name), "state-run", "lamp-off") >= 3, name);
    }

    [Fact]
    public void Carbon_is_dimmer_than_Dark()
    {
        // 야간 관제실 — 본문 대비와 표면 밝기가 Dark 보다 낮다(눈부심 감소)
        Assert.True(Contrast(DvTheme.Carbon, "text", "background") < Contrast(DvTheme.Dark, "text", "background"));
        Assert.True(Luminance(Color(DvTheme.Carbon, "surface")) < Luminance(Color(DvTheme.Dark, "surface")));
        Assert.True(Luminance(Color(DvTheme.Carbon, "text")) < Luminance(Color(DvTheme.Dark, "text")));
    }

    internal static double Contrast(DvTheme theme, string fg, string bg)
    {
        var back = Color(theme, bg);
        if (back.Alpha < 255)
            back = Over(back, Color(theme, "surface"));
        var fore = Over(Color(theme, fg), back);
        var (a, b) = (Luminance(fore), Luminance(back));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static SKColor Color(DvTheme theme, string name) => ThemeResolver.Color(theme, name);

    private static SKColor Over(SKColor fg, SKColor bg)
    {
        var a = fg.Alpha / 255.0;
        byte Mix(byte f, byte b) => (byte)Math.Round(f * a + b * (1 - a));
        return new SKColor(Mix(fg.Red, bg.Red), Mix(fg.Green, bg.Green), Mix(fg.Blue, bg.Blue));
    }

    private static double Luminance(SKColor c)
    {
        static double Ch(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Ch(c.Red) + 0.7152 * Ch(c.Green) + 0.0722 * Ch(c.Blue);
    }
}
