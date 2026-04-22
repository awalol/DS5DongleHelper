using LibUsbDotNet;
using LibUsbDotNet.Main;
using ZLogger;

namespace DS5_Dongle_Helper;

public class USB
{
    UsbEndpointWriter writer;
    public void InitUSB()
    {
        var finder = new UsbDeviceFinder(0x054C, 0x0CE6);
        var device = UsbDevice.OpenUsbDevice(finder);
        if (device == null)
        {
            throw new Exception("UsbDevice not found");
        }

        writer = device.OpenEndpointWriter(WriteEndpointID.Ep05);
    }

    public int Write(byte[] data)
    {
        int t;
        var error = writer.Write(data, 10, out t);
        if (error != ErrorCode.None)
        {
            throw new Exception($"[USB] error: {error.ToString()}");
        }

        return t;
    }

    public void Dispose()
    {
        writer.Dispose();
    }
}