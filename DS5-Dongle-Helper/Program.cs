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
    private static byte k = 0;
    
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
        if (++k % 16 == 0)
        {
            return;
        }

        var sendData = new byte[264];
        audio.GetAudioBuffer().Read(sendData, 0, 200);
        for (int i = 0; i < 64; i++)
        {
            var hapticsSample = new float[1];
            audio.GetResampler().Read(hapticsSample, 0, 1);
            sendData[200 + i] = (byte)Math.Clamp(hapticsSample[0] * 127 * 2, -128, 127);
        }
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