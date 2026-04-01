// See https://aka.ms/new-console-template for more information

using System.Diagnostics;
using DS5_Dongle_Helper;
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;
using ZLogger;

class Program
{
    public static ILogger logger;
    private static WasapiCapture capture;
    private static Audio audio = new Audio();
    private static USB usb = new USB();
    
    private static void InitLogger(bool verbose = false)
    {
        var factory = LoggerFactory.Create(logging =>
        {
            logging.SetMinimumLevel(verbose ? LogLevel.Trace : LogLevel.Information);

            logging.AddZLoggerConsole();
            logging.AddZLoggerFile("log.txt");
        });
        
        logger = factory.CreateLogger("Program");
        if (verbose)
        {
            logger.ZLogInformation($"Enable Verbose");
        }
    }

    static void WinmmCallback(uint id, uint msg, IntPtr user, IntPtr dw1, IntPtr dw2)
    {
        var buffer = new byte[7680];
        var size = audio.GetBufferedWaveProvider().Read(buffer, 0, buffer.Length);
        // 每帧 16 bytes（4ch × 4 bytes）
        int frames = size / 16;
        float[] samples = new float[frames * 2];
        for (int i = 0; i < frames; i++)
        {
            int baseOffset = i * 16;
            samples[i * 2] = BitConverter.ToSingle(buffer, baseOffset);
            samples[i * 2 + 1] = BitConverter.ToSingle(buffer, baseOffset + 4);
        }

        var encodedAudio = new byte[204]; // 留出四位 可能后面需要加crc32
        var length = audio.GetOpusEncoder().Encode(samples,
            480,
            encodedAudio,
            200
        );
        usb.Write(encodedAudio);
    }

    public static int Main(string[] args)
    {
        winmm.timeBeginPeriod(1);
        InitLogger(true);
        audio.InitAudioCapture();
        usb.InitUSB();
        
        audio.StartCapture();
        winmm.Start(10, WinmmCallback);
        /*var sw = Stopwatch.StartNew();

        while (true)
        {
            if (sw.ElapsedTicks < 9 * TimeSpan.TicksPerMillisecond)
            {
                continue;
            }
            WinmmCallback(0, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            sw.Restart();
        }*/

        Console.ReadLine();
        audio.GetCapture().StopRecording();
        usb.Dispose();
        
        return 0;
    }
}