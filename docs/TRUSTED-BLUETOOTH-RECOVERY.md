# Trusted Bluetooth recovery and low-overhead background monitoring

## Accepted product decisions

- Monitor the selected Bluetooth playback endpoint while the app is running, including when the dashboard is closed to the tray.
- Automatically recover a previously requested Keep-Alive stream when its selected endpoint returns.
- Do not start silent audio after the user intentionally stops it.
- Let Windows reconnect already-paired trusted Bluetooth devices.
- New pairing and any passkey/PIN/confirmation remain in the Windows pairing experience; the app must not bypass consent.
- Keep the application native WinForms/.NET. Do not add a WebView or a Rust rewrite without measured evidence that it is needed.

## Current implementation in this branch

- Adds `BluetoothPresenceMonitor`, a small timer-based endpoint-presence monitor. It checks every eight seconds, creates no child processes, and logs only availability transitions.
- Starts the monitor from the tray application context, so it remains active while the main window is hidden.
- Disposes the monitor during application shutdown.
- When a previously requested audio engine is in an unavailable/recovering/error state and the endpoint returns, asks the existing audio engine to retry. An intentionally stopped engine is not restarted.
- Removes fabricated default battery telemetry and the fabricated 80% fallback. Battery percentage is now unknown unless Windows supplies a value.
- Replaces the misleading PnP Enable-Device pseudo-reconnect with the Windows Bluetooth Settings recovery page. Enabling a PnP node is not the same as connecting or pairing a Bluetooth device.

## Platform boundary

Windows does not expose a universal, consent-free API for silently pairing arbitrary Bluetooth devices. Classic Bluetooth reconnection is generally managed by the Windows Bluetooth stack for devices that are already paired. This application can monitor the playback endpoint and recover its audio stream, but cannot guarantee a Bluetooth radio-level reconnect in every driver/device combination.

If Windows cannot reconnect a trusted paired device, the app should guide the user to Windows Bluetooth Settings. Forgetting and re-pairing should remain an explicit user action because deleting a pairing can remove credentials and cannot be safely reversed by the app.

## Resource policy

- No permanent dashboard animation while hidden.
- No rapid polling loops or repeated PowerShell process creation for presence monitoring.
- Presence checks are transition-only and use an eight-second interval as a conservative compatibility fallback.
- The silent audio stream is active only when the user has enabled Keep-Alive. Active streaming necessarily uses some audio-driver and CPU resources.
- Performance numbers must be measured on Windows hardware; do not advertise unverified CPU/RAM guarantees.

## Next engineering stages

1. Add Windows device-notification integration to reduce reliance on periodic endpoint enumeration where supported.
2. Introduce a dedicated, testable recovery state machine with cancellation, exponential backoff and single-flight retries.
3. Add integration tests for device unplug/replug, Bluetooth adapter restart, sleep/resume, and user-stop semantics.
4. Wire every dashboard field to live native state; remove simulated battery/device values from the React prototype before considering any UI migration.
5. Profile idle and active CPU/RAM on Windows 10/11 and set budgets from measured data.
6. Validate signed installer, portable build, upgrade path and clean uninstall.

## Manual validation checklist

- Start the app and leave it minimized to tray.
- Pair the intended speaker through Windows Settings and select its playback endpoint.
- Enable Keep-Alive, disconnect/reconnect the speaker, and verify stream recovery.
- Stop Keep-Alive intentionally, then reconnect the speaker; verify no silent stream starts.
- Restart the Bluetooth adapter and test Windows-managed reconnection.
- Test a device requiring PIN/passkey and confirm Windows owns the approval prompt.
- Check logs for one availability transition per state change, not repeated log spam.
- Measure idle resource use with the window hidden and compare it with active streaming.
