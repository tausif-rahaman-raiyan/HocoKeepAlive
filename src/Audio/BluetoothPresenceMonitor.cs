using HocoKeepAlive.Diagnostics;

namespace HocoKeepAlive.Audio;

/// <summary>
/// Low-frequency, transition-only monitor for the selected Windows playback endpoint.
/// This deliberately does not keep an audio stream open or start audio by itself.
/// Classic Bluetooth reconnection is coordinated by Windows for trusted paired devices.
/// </summary>
public sealed class BluetoothPresenceMonitor : IDisposable
{
    private readonly object _sync = new();
    private readonly string _preferredDeviceName;
    private System.Threading.Timer? _timer;
    private bool? _lastAvailable;
    private bool _disposed;

    public event Action<bool, AudioDeviceInfo?>? AvailabilityChanged;

    public BluetoothPresenceMonitor(string preferredDeviceName)
    {
        _preferredDeviceName = preferredDeviceName ?? string.Empty;
    }

    public void Start()
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_timer != null) return;

            // One quick initial check, then a low-frequency check. No process spawning.
            _timer = new System.Threading.Timer(CheckDevice, null, TimeSpan.Zero, TimeSpan.FromSeconds(8));
        }
    }

    private void CheckDevice(object? state)
    {
        AudioDeviceInfo? match = null;
        bool available = false;

        try
        {
            var devices = AudioDeviceService.GetPlaybackDevices();
            bool useAnyBluetoothEndpoint =
                string.IsNullOrWhiteSpace(_preferredDeviceName) ||
                _preferredDeviceName.Contains("default", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_preferredDeviceName, "Bluetooth Wireless Speaker", StringComparison.OrdinalIgnoreCase);

            if (useAnyBluetoothEndpoint)
            {
                match = devices.FirstOrDefault(device => device.DeviceNumber >= 0 && device.IsBluetooth);
            }
            else
            {
                match = devices.FirstOrDefault(device =>
                    device.DeviceNumber >= 0 &&
                    device.Name.Contains(_preferredDeviceName, StringComparison.OrdinalIgnoreCase));
            }
            available = match != null;
        }
        catch (Exception ex)
        {
            LogService.Log(LogSeverity.Warning, "BluetoothMonitor", "Playback endpoint check failed.", ex.Message);
            return;
        }

        bool changed;
        lock (_sync)
        {
            if (_disposed) return;
            changed = _lastAvailable != available;
            _lastAvailable = available;
        }

        if (!changed) return;

        LogService.Log(
            available ? LogSeverity.Info : LogSeverity.Warning,
            "BluetoothMonitor",
            available
                ? $"Bluetooth playback endpoint detected: {match?.Name}"
                : $"Preferred Bluetooth playback endpoint is not currently visible: {_preferredDeviceName}");

        AvailabilityChanged?.Invoke(available, match);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
        }
    }
}
