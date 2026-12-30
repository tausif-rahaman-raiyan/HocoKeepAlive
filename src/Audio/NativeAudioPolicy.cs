using System.Runtime.InteropServices;

namespace HocoKeepAlive.Audio;

/// <summary>
/// Bridge to the Rust native policy core. Windows endpoint ownership stays in NAudio.
/// A managed fallback keeps development builds usable when the native DLL is not present.
/// </summary>
internal static class NativeAudioPolicy
{
    private static bool _nativeAvailable = true;

    [DllImport("hoco_audio_core", EntryPoint = "hoco_should_yield_to_capture", CallingConvention = CallingConvention.Cdecl)]
    private static extern byte ShouldYieldNative(byte protectionEnabled, byte captureActive);

    internal static bool ShouldYieldToCapture(bool protectionEnabled, bool captureActive)
    {
        if (!_nativeAvailable)
            return protectionEnabled && captureActive;

        try
        {
            return ShouldYieldNative(
                protectionEnabled ? (byte)1 : (byte)0,
                captureActive ? (byte)1 : (byte)0) != 0;
        }
        catch (DllNotFoundException) { _nativeAvailable = false; }
        catch (EntryPointNotFoundException) { _nativeAvailable = false; }
        catch (BadImageFormatException) { _nativeAvailable = false; }

        return protectionEnabled && captureActive;
    }
}
