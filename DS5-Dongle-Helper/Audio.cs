using NAudio.CoreAudioApi;
using NAudio.Dsp;
using NAudio.Utils;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using OpusSharp.Core;
using OpusSharp.Core.Extensions;
using ZLogger;

namespace DS5_Dongle_Helper;

public class Audio
{
    private static WasapiCapture capture;
    private static OpusEncoder encoder;
    private static BufferedWaveProvider audioBuffer;
    private static WdlResamplingSampleProvider resampler;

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

        // Thanks @JH's 512 frames resample to 480frames solution 
        audioBuffer =
            new BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(51200, 2))
            {
                DiscardOnBufferOverflow = true
            };
        encoder = new OpusEncoder(48000, 2, OpusPredefinedValues.OPUS_APPLICATION_AUDIO);
        encoder.SetExpertFrameDuration(OpusPredefinedValues.OPUS_FRAMESIZE_10_MS);
        encoder.SetBitRate(200 * 8 * 100); // 200字节/10ms 转8位 再 *100 变1s
        encoder.SetVbr(false);
        
        resampler = new WdlResamplingSampleProvider(audioBuffer.ToSampleProvider(), 48000);

        capture.DataAvailable += (s, wave) =>
        {
            var frames = wave.BytesRecorded / 16;
            for (int i = 0; i < frames; i++)
            {
                audioBuffer.AddSamples(wave.Buffer, i * 16, 8);
            }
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

    public BufferedWaveProvider GetAudioBuffer()
    {
        return audioBuffer;
    }

    public OpusEncoder GetOpusEncoder()
    {
        return encoder;
    }

    public WdlResamplingSampleProvider GetResampler()
    {
        return resampler;
    }
}
