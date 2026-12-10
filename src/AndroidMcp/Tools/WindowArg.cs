using System.Linq;
using System.Text.Json.Nodes;
using AndroidMcp.Adb;
using AndroidMcp.Mcp;

namespace AndroidMcp.Tools;

internal static class WindowArg
{
    public static (string name, JsonObject prop, bool required) Property() =>
        ("window", Schema.Enum(
            "which windows to read: active (default; the window with input focus, normally the app in front), all, or one type: app, ime (keyboard), system (status/navigation bar, notification shade, system dialogs), overlay. Nodes in a lower window may sit under an upper one; a tap there hits the upper window.",
            WindowScope.Values), false);

    public static string Parse(JsonObject args)
    {
        string scope = Args.OptionalString(args, "window") ?? WindowScope.Active;
        if (!WindowScope.Values.Contains(scope))
        {
            throw new McpInvalidParamsException($"window must be one of {string.Join(", ", WindowScope.Values)}");
        }
        return scope;
    }
}
