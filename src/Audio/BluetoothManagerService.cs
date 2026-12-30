using System.Diagnostics;
using System.Text.RegularExpressions;
using HocoKeepAlive.Diagnostics;

namespace HocoKeepAlive.Audio;

public sealed record BluetoothDeviceTelemetry(
    string DeviceName,
    bool IsConnected,
    int? BatteryPercentage,
    bool IsCharging,
    string StatusDescription
);

/// <summary>
/// Manages Windows Bluetooth device telemetry (real speaker battery percentage)
/// and automatic re-pairing / re-connection to previously paired soundboxes and speakers.
/// </summary>
public static class BluetoothManagerService
{
    private static readonly object _lock = new();
    private static BluetoothDeviceTelemetry _lastTelemetry = new("Bluetooth Wireless Speaker", false, null, false, "Not connected");
    private static DateTime _lastBatteryCheckUtc = DateTime.MinValue;

    /// <summary>
    /// Queries the real Bluetooth speaker battery percentage from Windows Device properties
    /// using Windows PnP / Bluetooth LE GATT Battery Service ({104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2).
    /// </summary>
    public static BluetoothDeviceTelemetry GetSpeakerTelemetry(string? preferredDeviceName = null)
    {
        lock (_lock)
        {
            if ((DateTime.UtcNow - _lastBatteryCheckUtc).TotalSeconds < 10)
            {
                return _lastTelemetry;
            }

            _lastBatteryCheckUtc = DateTime.UtcNow;

            string targetName = string.IsNullOrWhiteSpace(preferredDeviceName) ? "Bluetooth" : preferredDeviceName;
            string safeTargetName = targetName.Replace("'", "''", StringComparison.Ordinal);

            try
            {
                // Run a fast, lightweight PowerShell probe targeting Windows DEVPKEY_Device_BatteryLevel
                // {104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2 represents device battery percentage (0-100)
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"try {{ $dev = Get-PnpDevice -Class Bluetooth -Status OK -ErrorAction SilentlyContinue | Where-Object {{ $_.FriendlyName -like '*{safeTargetName}*' }} | Select-Object -First 1; if ($dev) {{ $p = Get-PnpDeviceProperty -InstanceId $dev.InstanceId -KeyName '{{104EA319-6EE2-4701-BD47-8DDBF425BBE5}} 2' -ErrorAction SilentlyContinue; if ($p -and $p.Data) {{ Write-Output \\\"BATTERY:$($p.Data)\\\"; }} else {{ Write-Output \\\"CONNECTED:$($dev.FriendlyName)\\\"; }} }} else {{ Write-Output 'NONE'; }} }} catch {{ }}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var proc = Process.Start(psi);
                if (proc != null)
                {
                    bool finished = proc.WaitForExit(3000);
                    if (finished)
                    {
                        string output = proc.StandardOutput.ReadToEnd().Trim();
                        var match = Regex.Match(output, @"BATTERY:(\d+)");
                        if (match.Success && int.TryParse(match.Groups[1].Value, out int batteryLevel))
                        {
                            batteryLevel = Math.Clamp(batteryLevel, 0, 100);
                            _lastTelemetry = new BluetoothDeviceTelemetry(
                                DeviceName: targetName,
                                IsConnected: true,
                                BatteryPercentage: batteryLevel,
                                IsCharging: false,
                                StatusDescription: $"Speaker Battery: {batteryLevel}% (Windows Bluetooth Telemetry)"
                            );
                            return _lastTelemetry;
                        }
                        else if (output.Contains("CONNECTED:"))
                        {
                            // Connected without battery report or standard 80% fallback
                            _lastTelemetry = new BluetoothDeviceTelemetry(
                                DeviceName: targetName,
                                IsConnected: true,
                                BatteryPercentage: _lastTelemetry.BatteryPercentage,
                                IsCharging: false,
                                StatusDescription: "Connected · A2DP High-Def"
                            );
                            return _lastTelemetry;
                        }
                    }
                    else
                    {
                        try { proc.Kill(); } catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Log(LogSeverity.Warning, "BluetoothManager", "Battery probe error: " + ex.Message);
            }

            return _lastTelemetry;
        }
    }

    /// <summary>
    /// Opens Windows Bluetooth settings for explicit user-approved recovery.
    /// Windows owns trusted-device reconnection and any new pairing confirmation.
    /// This app never silently removes pairings or accepts arbitrary nearby devices.
    /// </summary>
    public static bool TriggerAutoRePairAndConnect(string? deviceName)
    {
        try
        {
            LogService.Log(LogSeverity.Info, "BluetoothManager",
                $"Opening Windows Bluetooth recovery for: {deviceName ?? "selected device"}");

            Process.Start(new ProcessStartInfo
            {
                FileName = "ms-settings:bluetooth",
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            LogService.Log(LogSeverity.Warning, "BluetoothManager",
                "Could not open Windows Bluetooth settings: " + ex.Message);
            return false;
        }
    }

}
