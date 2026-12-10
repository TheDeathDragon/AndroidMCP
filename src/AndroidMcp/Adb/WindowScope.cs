using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Xml;

namespace AndroidMcp.Adb;

internal static class WindowScope
{
    public const string Active = "active";
    public const string All = "all";
    public static readonly string[] Values = { Active, All, "app", "ime", "system", "overlay" };

    // The agent reports the active window alone, typed "active", when the device hands
    // UiAutomation no window list; its real type is unknown.
    private const string FallbackType = "active";

    public static string ShortType(string agentType) => agentType switch
    {
        "application" => "app",
        "input_method" => "ime",
        "accessibility_overlay" => "overlay",
        _ => agentType
    };

    public static async Task<XmlDocument> LoadAsync(AgentSession session, string scope, bool compressed)
    {
        string url = compressed ? "/hierarchy?compressed=true" : "/hierarchy?compressed=false";
        if (scope != Active)
        {
            url += "&windows=true";
        }
        string xml = await session.Http.GetStringAsync(url).ConfigureAwait(false);
        XmlDocument doc = new();
        doc.LoadXml(xml);
        if (scope != Active)
        {
            Filter(doc, scope);
        }
        return doc;
    }

    internal static void Filter(XmlDocument doc, string scope)
    {
        XmlElement root = doc.DocumentElement ?? throw new InvalidOperationException("empty hierarchy");
        // An agent older than the hierarchy-windows feature ignores windows=true and answers with
        // the active window alone; passing that off as every window would hide the rest.
        if (!root.HasAttribute("windows"))
        {
            throw new InvalidOperationException(
                $"the agent on this device predates multi-window hierarchy (likely launched by another tool), so window={scope} is unavailable; restart that agent or use window=active");
        }
        if (scope == All)
        {
            return;
        }
        List<XmlElement> drop = new();
        foreach (XmlNode child in root.ChildNodes)
        {
            if (child is not XmlElement { Name: "window" } win)
            {
                continue;
            }
            string type = ShortType(win.GetAttribute("type"));
            if (type == FallbackType)
            {
                throw new WindowListUnavailableException(
                    $"this device does not report its window list, so window={scope} cannot pick windows by type; use window=all or window=active (both read the active window here)");
            }
            if (type != scope)
            {
                drop.Add(win);
            }
        }
        foreach (XmlElement win in drop)
        {
            root.RemoveChild(win);
        }
        root.SetAttribute("windows", root.SelectNodes("window")!.Count.ToString(CultureInfo.InvariantCulture));
    }
}

// The agent falls back to the active window alone when getWindows() comes back empty,
// which some ROMs always do and others do for a moment while windows change.
internal sealed class WindowListUnavailableException : InvalidOperationException
{
    public WindowListUnavailableException(string message) : base(message) { }
}
