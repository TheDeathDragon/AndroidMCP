using System;
using System.Collections.Generic;
using System.Xml;
using AndroidMcp.Adb;
using Xunit;

namespace AndroidMcp.Tests;

public class HierarchyWindowTests
{
    private const string Windows =
        "<?xml version='1.0' encoding='UTF-8' standalone='yes' ?>" +
        "<hierarchy rotation=\"0\" width=\"720\" height=\"1560\" windows=\"3\">" +
        "<window index=\"0\" id=\"5\" type=\"system\" layer=\"2\" title=\"\" package=\"com.android.systemui\" active=\"false\" focused=\"false\" bounds=\"[0,0][720,80]\">" +
        "<node index=\"0\" text=\"\" resource-id=\"\" class=\"android.widget.FrameLayout\" package=\"com.android.systemui\" content-desc=\"\" clickable=\"false\" bounds=\"[0,0][720,80]\">" +
        "<node index=\"0\" text=\"12:30\" resource-id=\"com.android.systemui:id/clock\" class=\"android.widget.TextView\" package=\"com.android.systemui\" content-desc=\"\" clickable=\"false\" bounds=\"[20,10][120,70]\"/>" +
        "</node></window>" +
        "<window index=\"1\" id=\"9\" type=\"input_method\" layer=\"1\" title=\"Gboard\" package=\"com.google.android.inputmethod.latin\" active=\"false\" focused=\"false\" bounds=\"[0,1000][720,1560]\">" +
        "<node index=\"0\" text=\"\" resource-id=\"\" class=\"android.widget.Button\" package=\"com.google.android.inputmethod.latin\" content-desc=\"q\" clickable=\"true\" bounds=\"[0,1100][72,1200]\"/>" +
        "</window>" +
        "<window index=\"2\" id=\"3\" type=\"application\" layer=\"0\" title=\"Settings\" package=\"com.android.settings\" active=\"true\" focused=\"true\" bounds=\"[0,0][720,1560]\">" +
        "<node index=\"0\" text=\"Search\" resource-id=\"com.android.settings:id/search\" class=\"android.widget.EditText\" package=\"com.android.settings\" content-desc=\"\" clickable=\"true\" bounds=\"[20,100][700,180]\"/>" +
        "</window></hierarchy>";

    private const string Active =
        "<?xml version='1.0' encoding='UTF-8' standalone='yes' ?>" +
        "<hierarchy rotation=\"0\" width=\"720\" height=\"1560\">" +
        "<node index=\"0\" text=\"Search\" resource-id=\"\" class=\"android.widget.EditText\" package=\"com.android.settings\" content-desc=\"\" clickable=\"true\" bounds=\"[20,100][700,180]\"/>" +
        "</hierarchy>";

    private static XmlDocument Filtered(string xml, string scope)
    {
        XmlDocument doc = HierarchyMatcher.Load(xml);
        WindowScope.Filter(doc, scope);
        return doc;
    }

    [Fact]
    public void MatchesCarryTheirWindowType()
    {
        UiNode? key = HierarchyMatcher.FindFirst(Filtered(Windows, "all"), new Selector { ContentDesc = "q" });
        Assert.NotNull(key);
        Assert.Equal("ime", key!.Window);
        Assert.Equal(36, key.CenterX);

        UiNode? search = HierarchyMatcher.FindFirst(HierarchyMatcher.Load(Active), new Selector { Text = "Search" });
        Assert.Null(search!.Window);
    }

    [Fact]
    public void TypeFilterKeepsOnlyThatWindow()
    {
        XmlDocument ime = Filtered(Windows, "ime");
        Assert.Equal("1", ime.DocumentElement!.GetAttribute("windows"));
        Assert.Single(HierarchyMatcher.FindAll(ime, new Selector { Clickable = true }));
        Assert.Null(HierarchyMatcher.FindFirst(ime, new Selector { Text = "Search" }));
        Assert.Equal(2, HierarchyMatcher.FindAll(Filtered(Windows, "all"), new Selector { Clickable = true }).Count);
    }

    [Fact]
    public void SelectorsNeverMatchTheRootOrWindowWrappers()
    {
        List<UiNode> systemui = HierarchyMatcher.FindAll(Filtered(Windows, "all"), new Selector { Package = "com.android.systemui" });
        Assert.Equal(2, systemui.Count);
        Assert.All(systemui, n => Assert.Equal("system", n.Window));

        List<UiNode> notClickable = HierarchyMatcher.FindAll(Active, new Selector { Clickable = false });
        Assert.Empty(notClickable);

        Assert.Empty(HierarchyMatcher.FindAll(Windows, new Selector { Xpath = "//window" }));
    }

    [Fact]
    public void AnAgentThatIgnoredWindowsTrueIsReported()
    {
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => Filtered(Active, "all"));
        Assert.Contains("predates", ex.Message);
    }

    [Fact]
    public void FallbackWindowIsKeptForAllButNotGuessedForAType()
    {
        string fallback = "<hierarchy rotation=\"0\" width=\"720\" height=\"1560\" windows=\"1\">" +
            "<window index=\"0\" id=\"-1\" type=\"active\" layer=\"0\" title=\"\" package=\"com.android.settings\" active=\"true\" focused=\"true\" bounds=\"[0,0][720,1560]\">" +
            "<node index=\"0\" text=\"Search\" class=\"android.widget.EditText\" clickable=\"true\" bounds=\"[20,100][700,180]\"/>" +
            "</window></hierarchy>";
        Assert.NotNull(HierarchyMatcher.FindFirst(Filtered(fallback, "all"), new Selector { Text = "Search" }));
        Assert.Throws<WindowListUnavailableException>(() => Filtered(fallback, "ime"));
    }

    [Fact]
    public void FeaturesAreReadFromInfo()
    {
        Assert.Equal(new[] { "swipe-easing", "hierarchy-windows" },
            AgentSession.FeaturesOf("{\"features\":[\"swipe-easing\",7,\"hierarchy-windows\"]}"));
        Assert.Empty(AgentSession.FeaturesOf("{\"brand\":\"x\"}"));
    }

    [Fact]
    public void LeanListsWindowsAndTagsNodes()
    {
        string lean = HierarchyMatcher.ToLean(Filtered(Windows, "all"), interactiveOnly: true);
        Assert.Contains("\"windows\":[{\"w\":0,\"type\":\"system\",\"pkg\":\"com.android.systemui\",\"b\":\"0,0,720,80\"}", lean);
        Assert.Contains("{\"w\":1,\"type\":\"ime\",\"pkg\":\"com.google.android.inputmethod.latin\",\"title\":\"Gboard\"", lean);
        Assert.Contains("\"active\":1", lean);
        Assert.Contains("{\"w\":1,\"t\":\"Button\"", lean);

        string single = HierarchyMatcher.ToLean(Active, interactiveOnly: false);
        Assert.StartsWith("{\"format\":\"lean\",\"nodes\":[{\"t\":\"EditText\"", single);
    }
}
