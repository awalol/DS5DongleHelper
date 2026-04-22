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
    private static CircularBuffer audioBuffer;
    // private static CircularBuffer hapticsBuffer;
    private static BufferedWaveProvider hapticsBuffer;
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

        audioBuffer = new CircularBuffer(200 * 10);
        encoder = new OpusEncoder(48000, 2, OpusPredefinedValues.OPUS_APPLICATION_AUDIO);
        encoder.SetExpertFrameDuration(OpusPredefinedValues.OPUS_FRAMESIZE_10_MS);
        encoder.SetBitRate(200 * 8 * 100); // 200字节/10ms 转8位 再 *100 变1s
        encoder.SetVbr(false);

        hapticsBuffer = new BufferedWaveProvider(new WaveFormat(capture.WaveFormat.SampleRate,capture.WaveFormat.BitsPerSample ,2))
        {
            DiscardOnBufferOverflow = true
        };
        resampler = new WdlResamplingSampleProvider(hapticsBuffer.ToSampleProvider(), 3000);

        capture.DataAvailable += (s, wave) =>
        {
            var frames = wave.BytesRecorded / 16;
            if (frames != 480)
            {
                if (frames != 0)
                {
                    Program.logger.ZLogError($"Invalid frames: {frames}");
                }
                return;
            }
            var audioRaw = new float[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                audioRaw[i * 2] = BitConverter.ToSingle(wave.Buffer, i * 16);
                audioRaw[i * 2 + 1] = BitConverter.ToSingle(wave.Buffer, i * 16 + 4);
                hapticsBuffer.AddSamples(wave.Buffer, i * 16 + 8, 8);
            }

            var audioOpus = new byte[200];
            encoder.Encode(audioRaw,480,audioOpus,200);
            audioBuffer.Write(audioOpus, 0, audioOpus.Length);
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

    public WdlResamplingSampleProvider GetResampler()
    {
        return resampler;
    }

    public CircularBuffer GetAudioBuffer()
    {
        return audioBuffer;
    }
}