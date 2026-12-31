# Keep Alive UI/UX Redesign Plan

## Goals
- Keep the app fully native WinForms; no embedded browser UI.
- Preserve the existing audio engine, tray behaviour, and call/microphone protection logic.
- Make the shell responsive to window width and Windows DPI scaling.
- Keep rendering lightweight for low-power Windows laptops.

## Visual system
- Continue the deep-navy and soft-lavender identity, with consistent surface, border, text, and status tokens.
- Standardize page titles, subtitles, cards, buttons, badges, and spacing.
- Provide clear hover, focus, pressed, disabled, loading, success, warning, and error states.
- Keep status colours semantic and avoid decorative animation that consumes resources.

## Information architecture
1. Dashboard — engine state, selected playback endpoint, battery telemetry when available, and quick start/stop.
2. Audio Devices — discover, select, and identify playback endpoints.
3. Smart Controls — stream behaviour, call protection, audio pause, and engine parameters.
4. Call Protection — explain and show the microphone/call handoff state; do not claim a simulated test is a hardware call test.
5. Activity — recent events, clear history, export report, and open log folder.
6. Settings — startup, tray, notification, reconnect, and appearance preferences.
7. About & Updates — version, update checks, project information.

## Responsive behaviour
- Expanded navigation at logical widths of 1020 px and above.
- Compact icon/short-label navigation below 1020 px.
- Minimum window size: 760 × 520 logical pixels.
- Reflow page content from the current content viewport, preserve scrolling for long pages, and use ellipsis for long device names.
- Respect PerMonitorV2 DPI scaling and re-evaluate the shell when the window is resized or moved between displays.
- Avoid continuous expensive layout work; debounce resize-triggered page rendering.

## Interaction and accessibility
- Preserve settings in the existing settings store.
- Add accessible names/tooltips to compact navigation.
- Keep keyboard focus visible and controls reachable.
- Use confirmation for destructive actions and explicit error feedback for failed operations.

## Verification
- Run automated tests and the Windows x64 self-contained publish workflow.
- Inspect installer and portable artifacts after a successful workflow.
- Hardware-test Bluetooth playback and WhatsApp/Teams/Zoom call transitions separately; CI cannot prove microphone handoff works on every Bluetooth adapter.
