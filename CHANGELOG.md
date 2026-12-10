# Changelog

Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions
are `YYMM.NNNN` (year-month + zero-padded `git rev-list --count HEAD`,
matching `BuildInfo.Version`).

## [Unreleased]

## [2612.0024] - 2026-12-10

### Added
- `window=active|all|app|ime|system|overlay` on `dump_hierarchy`, `find_element`, `tap_element` and `wait_for_element` reads the keyboard, status and navigation bars, notification shade and system dialogs; matches report their `window`, and lean output lists the windows. The default stays the active window.

### Changed
- Bump the agent to 2612.0033: `/hierarchy?windows=true` dumps every interactive window (keyboard, system bars, notification shade, dialogs); `compressed` is applied while walking instead of by re-setting the UiAutomation service, which emptied its node cache, so `dump_hierarchy` (compressed) after `find_element` (uncompressed) no longer pays a cold walk (37 ms instead of 122 ms for the active window, 41 ms instead of 202 ms for all windows); the bundled CLI gains `--window` and writes UTF-8 to pipes.
- An android-mcp agent left running by an older build is replaced when its `/info` `features` lack one this build needs; the old check (no `/input`) reused builds without `hierarchy-windows`.

### Fixed
- Selectors only match `<node>` elements; `clickable=false` alone used to match the `<hierarchy>` root.

## [2611.0020] - 2026-11-21

### Changed
- Bump the agent: the `fast=true` screenshot mirror is released 5 s after the last fast capture (a live mirror doubled SurfaceFlinger CPU and raised visible jank 5 -> 52 frames while scrolling, for every host on the device), its teardown no longer races the frame reader, and the CLI and skill route per device and default to linear swipes.

### Fixed
- `launch_app` no longer reports failure for a component named like `.ExceptionViewer`: `am start` echoes the component, so only its own failure lines count.
- Package and key names are validated with `\z`; `$` also matched before a trailing newline, which a shell reads as a second command. Single-segment package names such as `android` are accepted.

## [2611.0018] - 2026-11-21

### Changed
- Bump the agent to AndroidAgent main: Keep-Alive HTTP, in-process input, scaled JPEG screenshots, merged with `agent-fixes` (`/locales`, `/set-locale`, `/signature` 404, per-package guard), plus `easing=linear` swipes, display size, jar hash and `features` in `/info`, emoji kept in `/hierarchy`, a fast PNG encoder (~200 ms instead of 430-640 ms), `/set-locale` rejecting unsupported languages, and one atrace section per request.
- `click`, `swipe`, `long_press`, `key_event`, `press_*`, `tap_element` and the scroll tools inject through the agent's `/input/*` (~20 ms instead of ~130 ms per call). Results report `via`. `adb shell input` is the fallback only when the agent cannot start or predates `/input`; other failures error instead of replaying, so a gesture is never performed twice.
- Swipes use the agent's `easing=linear`, matching `input swipe` (constant velocity, flings), when `/info` lists `swipe-easing`; older agents get the shell's linear swipe. A 150 ms `swipe_direction` takes ~180 ms end to end instead of ~370 ms.
- Keep agent HTTP connections alive (10 s idle); the pool is rebuilt on every agent restart. `find_element` / `dump_hierarchy` drop from ~250 ms to ~25 ms.
- `screenshot` defaults to JPEG q80 (~115 ms and ~60 KB against ~195 ms and ~800 KB for PNG on a 720x1640 screen) and takes `format` (`jpeg`/`png`) and `scale`; `quality` applies to JPEG only.
- Each agent session forwards from an adb-assigned host port (`forward tcp:0`) instead of the fixed 9601-9699 pool. Two android-mcp processes, or another tool forwarding the same port, could silently take a session's port and send its requests to another phone.
- An outdated agent left on :9500 by an older android-mcp is replaced instead of reused; agents launched by other tools are still reused as-is.
- Agent health polling during start-up runs every 50 ms instead of 200 ms.
- `launch_app` resolves the launcher activity and `am start`s it with the launcher's flags (~0.3 s instead of ~3.3 s through `monkey`) and returns the `component` it started.

### Fixed
- `input_text` types CJK and emoji.
- `screen_size`, `swipe_direction` and the scroll tools use the current-rotation display size; `wm size` reported portrait dimensions in landscape, so gestures landed off-screen.
- `key_event` with an unknown key name errors instead of reporting success.
- `input_text` sends text in a JSON body: in the query, ~900 CJK characters exceeded the agent's 8192-byte request line.
- Gesture durations are capped at 10 s, so a request cannot time out while the agent still holds the pointer and report failure for a gesture that landed.
- An agent restart no longer cancels other tool calls' in-flight requests (the old HTTP client is retired after the request timeout).
- `launch_app` judges success from `am start`'s exit status and messages, not a substring of the whole output.
- Shell `input text` fallback escapes globs and `#`; a leading `#` typed nothing while reporting success.
- Agent forwards are removed on SIGTERM / client exit and when a start fails.
- Package names and key names are validated before they reach a shell command; a value read off the screen such as `com.foo; reboot` was executed as written.

## [2608.0015] - 2026-08-20

### Added
- `scripts/install.sh`, a Linux one-liner installer: unpacks the linux-x64 tarball into `~/.local/share/android-mcp/` and prints the Claude Code config, or merges it with `--auto-config`. Also takes `--version` and `--install-dir`. Both READMEs now cover Linux install, config path and building from source.

### Removed
- Dead `AdbHub.FindDeviceBySerial`, a first-match serial lookup left over from before transport-id routing (2606.0010).

## [2606.0012] - 2026-06-18

### Fixed
- Open the per-device agent's adb forward by transport-id (`adb -t <id> forward`) instead of the AdvancedSharpAdbClient `host-serial:` forward, which fails with "more than one device" when two devices share a serial. Agent-backed tools (screenshot / dump_hierarchy / find_element / scroll) now start and route correctly on devices with duplicate serials; previously only the direct shell/input path worked there.

## [2606.0010] - 2026-06-18

### Fixed
- Route every device operation by adb transport-id instead of serial. Two connected devices that report the same serial (common on clone / low-cost hardware with an unset `ro.serialno`) were collapsed onto one session, leaving the second unreachable; each now gets its own session and routes correctly. `list_devices` exposes `transportId` — pass it as `serial` to target a device whose serial is shared, and an ambiguous serial now errors with that guidance instead of silently hitting the first match.

## [2606.0008] - 2026-06-13

### Changed
- Self-launched on-device agent now starts on the canonical port `9500` instead of the per-device host port, so a PC-side agent and a server-side AndroidMCP can share one `UiAutomation` instance; the per-device host port still forwards to it.

## [2606.0006] - 2026-06-12

### Added
- linux-x64 release artifact (`android-mcp-<version>-linux-x64.tar.gz`).

### Fixed
- Stdio transport drains in-flight requests before exiting on stdin close, so one-shot piped clients no longer lose responses.

## [2606.0003] - 2026-06-11

### Fixed
- Refuse to launch the on-device agent while the device is still booting (`sys.boot_completed != 1`), preventing a guaranteed `UiAutomation.connect` crash right after reboot.

## [2605.0001] - 2026-05-13

### Added
- Initial release.
