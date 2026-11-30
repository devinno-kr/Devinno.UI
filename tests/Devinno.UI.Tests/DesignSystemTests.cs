using Devinno.UI;
using Devinno.UI.Layout;
using Devinno.UI.Markup;
using Devinno.UI.Styling;
using Xunit;

public class DesignSystemTests
{
    private static LayoutBox Lay(string markup, object? vm = null, DvTheme? theme = null, float w = 800, float h = 600)
        => new LayoutEngine(theme).Layout(MarkupParser.Parse(markup), vm, w, h);

    private static IEnumerable<LayoutBox> All(LayoutBox b) => new[] { b }.Concat(b.Children.SelectMany(All));

    private static LayoutBox ByText(LayoutBox root, string text) => All(root).First(b => b.ResolvedText == text);

    private static DvColor Hex(string s)
    {
        Assert.True(DvColor.TryParse(s, out var c));
        return c;
    }

    // 내장 컴포넌트의 표시용 파라미터는 "글자가 있으면 보임" — 글자 내용("0", 아무 단어)이나 바인딩 값의 형이 참/거짓으로 읽히지 않는다
    private sealed class Capture(string marker) : System.Diagnostics.TraceListener
    {
        public List<string> Lines { get; } = new();
        public override void Write(string? message) { }
        public override void WriteLine(string? message)
        {
            if (message is not null && message.Contains(marker))
                lock (Lines) Lines.Add(message);
        }
        public override void TraceEvent(System.Diagnostics.TraceEventCache? c, string source, System.Diagnostics.TraceEventType type, int id, string? message)
            => WriteLine(message);
    }

    [Fact]
    public void BuiltIn_components_show_text_params_by_presence_not_truth()
    {
        var cap = new Capture("Zq7Title");
        System.Diagnostics.Trace.Listeners.Add(cap);
        LayoutBox root;
        try
        {
            root = Lay("<DvScreen><DvCard title=\"Zq7Title\"><DvLabel text=\"x\"/></DvCard>" +
                       "<DvStat label=\"L\" value=\"5\" unit=\"0\" delta=\"0\"/></DvScreen>");
        }
        finally
        {
            System.Diagnostics.Trace.Listeners.Remove(cap);
        }
        Assert.Empty(cap.Lines);
        Assert.Contains(All(root), b => b.ResolvedText == "Zq7Title");
        Assert.Equal(2, All(root).Count(b => b.ResolvedText == "0")); // unit·delta "0" 도 보인다
    }

    public sealed class NumVm
    {
        public double Delta { get; set; } = 3.5;
        public int Zero { get; set; }
        public string? None { get; set; }
    }

    [Fact]
    public void BuiltIn_components_show_bound_number_params()
    {
        var root = Lay("<DvScreen><DvStat label=\"L\" value=\"5\" delta=\"{Delta}\" unit=\"{Zero}\"/></DvScreen>", new NumVm());
        Assert.Contains(All(root), b => b.ResolvedText == "3.5");
        Assert.Contains(All(root), b => b.ResolvedText == "0");
    }

    [Fact]
    public void BuiltIn_components_hide_empty_text_params()
    {
        var root = Lay("<DvScreen><DvStat label=\"L\" value=\"5\" delta=\"{None}\"/><DvCard><DvLabel text=\"x\"/></DvCard></DvScreen>", new NumVm());
        Assert.DoesNotContain(All(root), b => b.Node.Tag == "DvBadge");
        Assert.DoesNotContain(All(root), b => b.Node.Tag == "DvRow" && b.Children.Any(c => c.ResolvedText is { Length: 0 }));
    }

    // ── S1 토큰
    [Fact]
    public void Token_canonical_and_var_alias_resolve_to_same_value()
    {
        var a = ThemeResolver.ResolveVars("padding:token(spacing.md)", DvTheme.Dark);
        var b = ThemeResolver.ResolveVars("padding:var(--spacing-md)", DvTheme.Dark);
        Assert.Equal("padding:12", a);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Legacy_var_keys_still_resolve()
        => Assert.Equal("background:#0f172a", ThemeResolver.ResolveVars("background:var(--bg)", DvTheme.Dark));

    [Fact]
    public void Missing_token_resolves_to_magenta_marker()
        => Assert.Equal("color:#FF00FF", ThemeResolver.ResolveVars("color:token(no-such)", DvTheme.Dark));

    [Fact]
    public void Null_theme_uses_default_theme_for_tokens()
        => Assert.Equal(
            ThemeResolver.ResolveVars("color:token(text)", DvTheme.Default),
            ThemeResolver.ResolveVars("color:token(text)", null));

    [Fact]
    public void Theme_With_overrides_single_token()
    {
        var t = DvTheme.Dark.With(new Dictionary<string, string> { ["primary"] = "#0ea5e9" });
        Assert.Equal("c:#0ea5e9", ThemeResolver.ResolveVars("c:token(primary)", t));
        Assert.Equal("c:12", ThemeResolver.ResolveVars("c:token(spacing.md)", t));
    }

    [Fact]
    public void Thickness_accepts_px_units()
    {
        Assert.True(Thickness.TryParse("14px 24px", out var t));
        Assert.Equal(14, t.Top);
        Assert.Equal(24, t.Left);
    }

    // ── S2 클래스 / DvStyle
    [Fact]
    public void StyleSheet_parses_states_comments_and_ignores_unsupported()
    {
        var sheet = StyleSheet.Parse("/* c */ .a { color:#111 } .a:hover { color:#222 } .a.b { color:#333 } div { x:1 }");
        Assert.True(sheet.TryGet("a", out var r));
        Assert.Equal("color:#111", r.Base);
        Assert.Equal("color:#222", r.Hover);
        Assert.False(sheet.TryGet("b", out _));
    }

    [Fact]
    public void Builtin_card_class_applies_theme_surface()
    {
        var box = Lay("<DvScreen><DvBox class=\"card\"/></DvScreen>", theme: DvTheme.Dark).Children[0];
        Assert.Equal(Hex("#1e293b"), box.Style.Background);
        Assert.Equal(16, box.Style.BorderRadius);
        Assert.NotNull(box.Style.Shadow);
    }

    [Fact]
    public void Inline_style_merges_over_class_without_dropping_other_props()
    {
        var box = Lay("<DvScreen><DvBox class=\"card\" style=\"border-radius:4\"/></DvScreen>").Children[0];
        Assert.Equal(4, box.Style.BorderRadius);
        Assert.NotNull(box.Style.Background);
        Assert.NotNull(box.Style.Shadow);
    }

    [Fact]
    public void Inline_solid_background_overrides_class_gradient()
    {
        var box = Lay("<DvScreen><DvButton variant=\"primary\" text=\"A\" style=\"background:#ff0000\"/></DvScreen>")
            .Children[0];
        Assert.Null(box.Style.Gradient);
        Assert.Equal(Hex("#ff0000"), box.Style.Background);
    }

    [Fact]
    public void DvStyle_rules_override_builtin_and_later_class_wins()
    {
        var root = Lay(
            "<DvScreen><DvStyle>.card { border-radius: 3 } .x { color:#123456 } .y { color:#abcdef }</DvStyle>" +
            "<DvBox class=\"card\"/><DvLabel class=\"x y\" text=\"t\"/></DvScreen>");
        Assert.Equal(2, root.Children.Count); // DvStyle 은 박스를 만들지 않음
        Assert.Equal(3, root.Children[0].Style.BorderRadius);
        Assert.Equal(Hex("#abcdef"), root.Children[1].Style.Color);
    }

    // color 를 정하지 않은 요소의 글자색 = 테마 text 토큰(부모에게서 물려받지 않음), 상태 스타일도 같음
    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    [InlineData("none")]
    public void Unset_color_is_theme_text_token(string which)
    {
        var theme = which switch { "light" => DvTheme.Light, "dark" => DvTheme.Dark, _ => null };
        Assert.True((theme ?? DvTheme.Default).TryGet("text", out var raw));
        var text = Hex(raw);
        var root = Lay(
            "<DvScreen><DvBox style=\"color:#ff0000\"><DvLabel text=\"a\" hover-style=\"background:#000000\"/></DvBox>" +
            "<DvLabel text=\"b\" style=\"color:#222222\"/><DvLabel class=\"caption\" text=\"c\"/></DvScreen>", theme: theme);
        Assert.Equal(text, ByText(root, "a").Style.Color);
        Assert.Equal(text, ByText(root, "a").StyleHover!.Color);
        Assert.Equal(Hex("#222222"), ByText(root, "b").Style.Color);
        Assert.True((theme ?? DvTheme.Default).TryGet("text-muted", out var muted));
        Assert.Equal(Hex(muted), ByText(root, "c").Style.Color);
    }

    [Fact]
    public void Class_hover_creates_hover_style_and_hover_style_attribute_still_wins()
    {
        var root = Lay(
            "<DvScreen><DvStyle>.h { color:#111111 } .h:hover { color:#222222 }</DvStyle>" +
            "<DvLabel class=\"h\" text=\"a\"/><DvLabel class=\"h\" text=\"b\" hover-style=\"color:#333333\"/></DvScreen>");
        Assert.Equal(Hex("#222222"), root.Children[0].StyleHover!.Color);
        Assert.Equal(Hex("#333333"), root.Children[1].StyleHover!.Color);
    }

    [Fact]
    public void Button_variant_maps_to_classes_but_plain_button_is_unchanged()
    {
        var root = Lay("<DvScreen><DvButton variant=\"danger\" text=\"A\"/><DvButton text=\"B\"/></DvScreen>",
            theme: DvTheme.Dark);
        var danger = root.Children[0];
        Assert.Equal(Hex("#dc2626"), danger.Style.Background); // 위험 버튼 = alarm-critical 채움
        Assert.Null(danger.StyleHover); // hover·누름은 상태 덮개(그리는 코드) — 버튼 종류별 :hover 규칙 없음
        var plain = root.Children[1];
        Assert.Null(plain.Style.Background);
        Assert.Null(plain.StyleHover);
    }

    // ── S3 레이아웃 슈가
    [Fact]
    public void Row_with_spacer_pushes_last_item_to_right_edge()
    {
        var row = Lay("<DvScreen><DvRow width=\"400\"><DvLabel text=\"L\"/><DvSpacer/><DvLabel text=\"R\"/></DvRow></DvScreen>");
        Assert.Equal(400, ByText(row, "R").Rect.Right, 1);
    }

    [Fact]
    public void Stack_stretches_children_to_full_width()
    {
        var stack = Lay("<DvStack width=\"300\"><DvLabel text=\"a\"/></DvStack>", w: 300);
        Assert.Equal(300, ByText(stack, "a").Rect.Width, 1);
    }

    [Fact]
    public void Grid_splits_columns_equally_and_measures_one_row_height()
    {
        var root = Lay(
            "<DvStack gap=\"none\"><DvGrid columns=\"4\" gap=\"none\">" +
            "<DvBox style=\"height:50\"/><DvBox style=\"height:50\"/><DvBox style=\"height:50\"/><DvBox style=\"height:50\"/>" +
            "</DvGrid><DvLabel text=\"below\"/></DvStack>", w: 400);
        var grid = root.Children[0];
        Assert.All(grid.Children, c => Assert.Equal(100, c.Rect.Width, 1));
        Assert.Equal(50, grid.Rect.Height, 1);
        Assert.Equal(50, ByText(root, "below").Rect.Top, 1);
    }

    [Fact]
    public void Gap_step_names_map_to_spacing_tokens()
        => Assert.Equal(24, Lay("<DvRow gap=\"xl\"/>").Style.Gap);

    // ── S4 의미 컴포넌트
    [Fact]
    public void Card_renders_title_and_slot_and_hides_missing_badge()
    {
        var root = Lay("<DvScreen><DvCard title=\"설비\"><DvLabel text=\"body\"/></DvCard></DvScreen>");
        Assert.Contains(All(root), b => b.ResolvedText == "설비");
        Assert.Contains(All(root), b => b.ResolvedText == "body");
        Assert.DoesNotContain(All(root), b => b.ResolvedText == "");
    }

    [Fact]
    public void Badge_tone_maps_to_tone_tokens()
    {
        var badge = ByText(Lay("<DvScreen><DvBadge tone=\"success\" text=\"OK\"/></DvScreen>", theme: DvTheme.Dark), "OK");
        Assert.Equal(Hex("#6ee7b7"), badge.Style.Color);
        Assert.Equal(Hex("#10b9811f"), badge.Style.Background);
    }

    [Fact]
    public void Stat_shows_value_unit_and_delta()
    {
        var root = Lay("<DvScreen><DvStat label=\"유량\" value=\"1,284\" unit=\"m3/h\" delta=\"+3%\" tone=\"success\"/></DvScreen>");
        foreach (var t in new[] { "유량", "1,284", "m3/h", "+3%" })
            Assert.Contains(All(root), b => b.ResolvedText == t);
    }

    [Fact]
    public void StatusItem_state_binds_from_outer_vm()
    {
        var root = Lay("<DvScreen><DvStatusItem label=\"P1\" state=\"{S}\" status=\"정지\"/></DvScreen>",
            new { S = "fault" }, DvTheme.Dark);
        // 상태 색 표시는 램프 하나(한 행에 색 하나) — 상태 글자는 흐린 글자
        Assert.Equal("fault", All(root).Single(b => b.Node.Tag == "DvLamp").LampState);
        Assert.True(DvTheme.Dark.TryGet("text-muted", out var muted));
        Assert.Equal(Hex(muted), ByText(root, "정지").Style.Color);
    }

    // 모르는 state 단어 = 기본(off) + 경고 한 번 — 램프가 off 색(마젠타가 되지 않는다), 상태 글자는 색 없는 흐린 글자
    [Theory]
    [InlineData("Zq7Bogus")]
    [InlineData("run-fg")]
    public void StatusItem_unknown_state_uses_off_for_lamp_and_chip_with_one_warning(string word)
    {
        var cap = new Capture(word);
        System.Diagnostics.Trace.Listeners.Add(cap);
        LayoutBox root;
        try
        {
            root = Lay($"<DvScreen><DvStatusItem label=\"P1\" state=\"{word}\" status=\"정지\"/></DvScreen>", theme: DvTheme.Dark);
        }
        finally
        {
            System.Diagnostics.Trace.Listeners.Remove(cap);
        }
        Assert.Single(cap.Lines);
        Assert.Contains("off", cap.Lines[0]);
        Assert.Equal("off", All(root).Single(b => b.Node.Tag == "DvLamp").LampState);
        var chip = ByText(root, "정지");
        Assert.True(DvTheme.Dark.TryGet("text-muted", out var muted));
        Assert.Equal(Hex(muted), chip.Style.Color);
        Assert.Null(chip.Style.Background);
    }

    [Fact]
    public void Component_instance_style_merges_into_template_root()
    {
        var card = Lay("<DvScreen><DvCard style=\"border-radius:2\" width=\"222\"/></DvScreen>").Children[0];
        Assert.Equal(2, card.Style.BorderRadius);
        Assert.Equal(222, card.Style.Width);
        Assert.NotNull(card.Style.Shadow);
    }

    [Fact]
    public void User_registry_component_with_builtin_name_wins()
    {
        var reg = new Devinno.UI.Components.ComponentRegistry();
        reg.Register("<DvComponent name=\"DvBadge\"><DvParam name=\"text\"/><DvLabel text=\"custom\"/></DvComponent>");
        var root = new LayoutEngine().Layout(MarkupParser.Parse("<DvScreen><DvBadge text=\"x\"/></DvScreen>"), null, 200, 100, reg);
        Assert.Contains(All(root), b => b.ResolvedText == "custom");
    }

    [Fact]
    public void Slot_inside_a_nested_component_receives_the_outer_instance_children()
    {
        var reg = new Devinno.UI.Components.ComponentRegistry();
        reg.Register("<DvComponent name=\"PumpCard\"><DvParam name=\"Title\"/>" +
                     "<DvCard title=\"{Title}\"><DvLabel text=\"inner\"/><DvSlot/></DvCard></DvComponent>");
        var root = new LayoutEngine().Layout(MarkupParser.Parse(
            "<DvStack><PumpCard Title=\"P1\"><DvLabel text=\"{Name}\"/></PumpCard></DvStack>"),
            new { Name = "from-outer-vm" }, 600, 400, reg);

        Assert.Contains(All(root), b => b.ResolvedText == "P1");
        Assert.Contains(All(root), b => b.ResolvedText == "inner");
        Assert.Contains(All(root), b => b.ResolvedText == "from-outer-vm");
        Assert.DoesNotContain(All(root), b => b.Node.Tag == "DvSlot");
    }
}
