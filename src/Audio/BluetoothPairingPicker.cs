using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Foundation;

namespace HocoKeepAlive.Audio;

/// <summary>
/// Opens the native Windows Bluetooth device picker as an anchored flyout,
/// rather than navigating away to the Settings app.
/// Pairing remains user-confirmed by the Windows device picker.
/// </summary>
public static class BluetoothPairingPicker
{
    public static Task<string> ShowAsync(Rect anchor)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var picker = new DevicePicker();
        picker.Filter.SupportedDeviceSelectors.Add(BluetoothDevice.GetDeviceSelector());

        TypedEventHandler<DevicePicker, DeviceSelectedEventArgs>? selected = null;
        TypedEventHandler<DevicePicker, object>? dismissed = null;

        selected = async (_, args) =>
        {
            try
            {
                var info = args.SelectedDevice;
                if (info.Pairing.IsPaired)
                {
                    completion.TrySetResult(info.Name + " is already paired.");
                    return;
                }

                var result = await info.Pairing.PairAsync();
                completion.TrySetResult(result.Status switch
                {
                    DevicePairingResultStatus.Paired => "Successfully paired with " + info.Name + ".",
                    DevicePairingResultStatus.AlreadyPaired => info.Name + " is already paired.",
                    _ => "Pairing was not completed: " + result.Status
                });
            }
            catch (Exception ex)
            {
                completion.TrySetResult("Pairing failed: " + ex.Message);
            }
            finally
            {
                picker.Hide();
            }
        };

        dismissed = (_, _) => completion.TrySetResult("Pairing cancelled.");
        picker.DeviceSelected += selected;
        picker.DisconnectButtonClicked += dismissed;
        picker.Show(anchor);
        return completion.Task;
    }
}
