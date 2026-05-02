using HidSharp;

namespace DS5Ambilight.Services;

public class DS5Device : IDisposable
{
    private const int VendorId = 0x054C;
    private const int ProductIdUsb = 0x0CE6;
    private const int ProductIdBt = 0x0DF2;

    private const int ReportId = 0x02;
    private const int ReportLen = 47;
    private const int Flag1Offset = 1;
    private const int LedROffset = 44;
    private const int LedGOffset = 45;
    private const int LedBOffset = 46;

    private HidStream? _stream;
    private readonly object _lock = new();

    public bool Connected => _stream != null;

    public bool Connect()
    {
        lock (_lock)
        {
            if (_stream != null) return true;
            foreach (var pid in new[] { ProductIdUsb, ProductIdBt })
            {
                if (DeviceList.Local.TryGetHidDevice(out var device, VendorId, pid))
                {
                    try
                    {
                        _stream = device.Open();
                        return true;
                    }
                    catch { }
                }
            }
            return false;
        }
    }

    public void Disconnect()
    {
        lock (_lock)
        {
            _stream?.Close();
            _stream = null;
        }
    }

    public bool SetLightbar(int r, int g, int b)
    {
        lock (_lock)
        {
            if (_stream == null) return false;
            try
            {
                var report = new byte[ReportLen + 1];
                report[0] = ReportId;
                report[Flag1Offset + 1] = 0x04;
                report[LedROffset + 1] = (byte)Math.Clamp(r, 0, 255);
                report[LedGOffset + 1] = (byte)Math.Clamp(g, 0, 255);
                report[LedBOffset + 1] = (byte)Math.Clamp(b, 0, 255);
                _stream.Write(report);
                return true;
            }
            catch
            {
                _stream = null;
                return false;
            }
        }
    }

    public void Dispose() => Disconnect();
}
