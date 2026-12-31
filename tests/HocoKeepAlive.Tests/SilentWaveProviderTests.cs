using HocoKeepAlive.Audio;
using Xunit;

namespace HocoKeepAlive.Tests;

public class SilentWaveProviderTests
{
    [Fact]
    public void WaveFormat_MatchesExpectedSpecs()
    {
        var provider = new SilentWaveProvider(48000, 2);

        Assert.Equal(48000, provider.WaveFormat.SampleRate);
        Assert.Equal(16, provider.WaveFormat.BitsPerSample);
        Assert.Equal(2, provider.WaveFormat.Channels);
    }

    [Fact]
    public void Read_FillsBufferWithDigitalZeros_WhenDitherIsDisabled()
    {
        var provider = new SilentWaveProvider(useAntiSleepDither: false);
        byte[] buffer = new byte[1024];
        Array.Fill(buffer, (byte)0xFF);

        int bytesRead = provider.Read(buffer, 0, buffer.Length);

        Assert.Equal(buffer.Length, bytesRead);
        Assert.All(buffer, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Read_RespectsOffsetAndCount_WhenDitherIsDisabled()
    {
        var provider = new SilentWaveProvider(useAntiSleepDither: false);
        byte[] buffer = new byte[100];
        Array.Fill(buffer, (byte)0xFF);

        const int offset = 20;
        const int count = 60;
        int bytesRead = provider.Read(buffer, offset, count);

        Assert.Equal(count, bytesRead);
        Assert.All(buffer.Take(offset), b => Assert.Equal((byte)0xFF, b));
        Assert.All(buffer.Skip(offset).Take(count), b => Assert.Equal((byte)0, b));
        Assert.All(buffer.Skip(offset + count), b => Assert.Equal((byte)0xFF, b));
    }

    [Fact]
    public void Read_ThrowsOnInvalidParameters()
    {
        var provider = new SilentWaveProvider();
        byte[] buffer = new byte[50];

        Assert.Throws<ArgumentNullException>(() => provider.Read(null!, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => provider.Read(buffer, -1, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => provider.Read(buffer, 0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => provider.Read(buffer, 45, 10));
    }
}
