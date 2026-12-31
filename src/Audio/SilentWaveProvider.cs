using NAudio.Wave;

namespace HocoKeepAlive.Audio;

/// <summary>
/// Generates a continuous, effectively inaudible 18 kHz reference signal at 1-LSB amplitude.
/// The stream carries real PCM frames so the Bluetooth playback endpoint does not go idle.
/// No microphone capture is opened by this provider.
/// </summary>
public sealed class SilentWaveProvider : IWaveProvider
{
    private long _sampleIndex;
    public WaveFormat WaveFormat { get; }
    public bool UseAntiSleepDither { get; set; } = true;

    public SilentWaveProvider(int sampleRate = 48000, int channels = 2, bool useAntiSleepDither = true)
    {
        WaveFormat = new WaveFormat(sampleRate, 16, channels);
        UseAntiSleepDither = useAntiSleepDither;
    }

    public int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new ArgumentOutOfRangeException(nameof(offset), "Invalid buffer offset or count specified.");

        Array.Clear(buffer, offset, count);
        if (!UseAntiSleepDither)
            return count;

        // 18 kHz square reference at +/-1 PCM least-significant bit (~-90 dBFS).
        // At this level it is effectively silent while ensuring non-zero PCM frames.
        int bytesPerFrame = WaveFormat.BlockAlign;
        int frames = count / bytesPerFrame;
        for (int frame = 0; frame < frames; frame++)
        {
            long phase = (_sampleIndex++ * 18000L) % WaveFormat.SampleRate;
            short value = phase < WaveFormat.SampleRate / 2 ? (short)1 : (short)-1;
            int frameOffset = offset + frame * bytesPerFrame;
            for (int channel = 0; channel < WaveFormat.Channels; channel++)
            {
                int sampleOffset = frameOffset + channel * 2;
                buffer[sampleOffset] = (byte)(value & 0xFF);
                buffer[sampleOffset + 1] = (byte)((value >> 8) & 0xFF);
            }
        }

        return count;
    }
}
