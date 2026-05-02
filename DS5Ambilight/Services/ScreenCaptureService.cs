using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DS5Ambilight.Services;

public static class ScreenCaptureService
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetDesktopWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hDC, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int width, int height,
        IntPtr hdcSrc, int xSrc, int ySrc, uint dwRop);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private const uint SRCCOPY = 0x00CC0020;

    public static Bitmap CaptureScreen(int x, int y, int width, int height)
    {
        var desktopDC = GetDC(GetDesktopWindow());
        var memDC = CreateCompatibleDC(desktopDC);
        var hBitmap = CreateCompatibleBitmap(desktopDC, width, height);
        var oldObj = SelectObject(memDC, hBitmap);

        BitBlt(memDC, 0, 0, width, height, desktopDC, x, y, SRCCOPY);

        SelectObject(memDC, oldObj);
        DeleteDC(memDC);
        ReleaseDC(GetDesktopWindow(), desktopDC);

        var bmp = Image.FromHbitmap(hBitmap);
        DeleteObject(hBitmap);
        return bmp;
    }

    public static (int width, int height) GetPrimaryScreenSize()
    {
        return (
            GetSystemMetrics(0),
            GetSystemMetrics(1)
        );
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);
}
