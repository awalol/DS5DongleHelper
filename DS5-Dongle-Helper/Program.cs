// See https://aka.ms/new-console-template for more information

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

    private static byte k = 0;
    
    static void WinmmCallback(uint id, uint msg, IntPtr user, IntPtr dw1, IntPtr dw2)
    {
        if (audio.GetAudioBuffer().BufferedBytes < 512 * 2 * 4)
        {
            return;
        }
        var audioRaw = new float[480 * 2];
        audio.GetResampler().Read(audioRaw, 0, audioRaw.Length);
        var sendData = new byte[200];
        audio.GetOpusEncoder().Encode(audioRaw, 480, sendData, 200);
        try
        {
            usb.Write(sendData);
        }
        catch (Exception e)
        {
            logger.ZLogError($"{e.Message}");
        }
    }

    public static int Main(string[] args)
    {
        winmm.timeBeginPeriod(1);
        InitLogger(true);
        audio.InitAudioCapture();
        usb.InitUSB();

        audio.StartCapture();
        winmm.Start(10, WinmmCallback);
        // var sw = Stopwatch.StartNew();

        /*while (true)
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