using NAudio.CoreAudioApi;
using NAudio.Wave;
using OpusSharp.Core;
using OpusSharp.Core.Extensions;
using ZLogger;

namespace DS5_Dongle_Helper;

public class Audio
{
    private static WasapiCapture capture;
    private static OpusEncoder encoder;
    private static BufferedWaveProvider bufferedWaveProvider;

    public void InitAudioCapture()
    {
        MMDevice? audio = null;
        var enumerator = new MMDeviceEnumerator();
        foreach (var wasapi in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            Program.logger.ZLogInformation($"Found device: {wasapi.FriendlyName}");

            // DualSense Wireless Controller
            if (wasapi.FriendlyName.Contains("Wireless Controller"))
            {
                audio = wasapi;
                break;
            }
        }

        if (audio == null) throw new Exception("Audio Device not found");

        Program.logger.ZLogInformation($"Capture device: {audio.FriendlyName}");

        // capture = new WasapiCapture(audio,true,0);
        capture = new WasapiLoopbackCapture(audio);
        Utils.SetAudioBufferMillisecondsLength(capture, 10);
        Utils.SetUseEventSync(capture, true);
        Program.logger.ZLogInformation($"{capture.WaveFormat.ToString()}");
        bufferedWaveProvider = new BufferedWaveProvider(capture.WaveFormat)
        {
            BufferDuration = TimeSpan.FromMilliseconds(50), // 缓冲
            DiscardOnBufferOverflow = true          // 防止内存爆炸
        };

        encoder = new OpusEncoder(48000, 2, OpusPredefinedValues.OPUS_APPLICATION_AUDIO);
        encoder.SetExpertFrameDuration(OpusPredefinedValues.OPUS_FRAMESIZE_10_MS);
        encoder.SetBitRate(200 * 8 * 100); // 200字节/10ms 转8位 再 *100 变1s
        encoder.SetVbr(false);

        capture.DataAvailable += (s, wave) =>
        {
            bufferedWaveProvider.AddSamples(wave.Buffer, 0, wave.BytesRecorded);
        };

        capture.RecordingStopped += (s, a) => { capture.Dispose(); };
    }

    public void StartCapture()
    {
        capture.StartRecording();
    }

    public WasapiCapture GetCapture()
    {
        return capture;
    }

    public BufferedWaveProvider GetBufferedWaveProvider()
    {
        return bufferedWaveProvider;
    }

    public OpusEncoder GetOpusEncoder()
    {
        return encoder;
    }
}