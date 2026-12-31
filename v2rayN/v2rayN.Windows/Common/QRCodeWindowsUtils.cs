using System.Drawing;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace v2rayN.Common;

public class QRCodeWindowsUtils
{
    public static ImageSource? GetQRCode(string? strContent)
    {
        if (strContent is null)
        {
            return null;
        }
        try
        {
            var qrCodeImage = QRCodeUtils.GenQRCode(strContent);
            return qrCodeImage is null ? null : ByteToImage(qrCodeImage);
        }
        catch (Exception ex)
        {
            Logging.SaveLog("GetQRCode", ex);
            return null;
        }
    }

    public static byte[]? CaptureScreen(Window window)
    {
        try
        {
            var bounds = GetCaptureBounds(window);
            if (bounds.Width <= 0 || bounds.Height <= 0) return null;
            using var image = new Bitmap(bounds.Width, bounds.Height);
            using (var graphics = Graphics.FromImage(image))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }
            return ImageToByte(image);
        }
        catch (Exception ex)
        {
            Logging.SaveLog(nameof(CaptureScreen), ex);
            return null;
        }
    }

    // PerMonitorV2: rcWork and CopyFromScreen use the same physical desktop
    // coordinates, including negative origins on monitors to the left or above.
    internal static Rectangle GetCaptureBounds(Window window)
    {
        const uint monitorDefaultToNearest = 2;
        var monitor = MonitorFromWindow(new WindowInteropHelper(window).EnsureHandle(), monitorDefaultToNearest);
        var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || !GetMonitorInfo(monitor, ref info))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        var work = info.Work;
        return Rectangle.FromLTRB(work.Left, work.Top, work.Right, work.Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint hwnd, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    private static ImageSource? ByteToImage(IEnumerable imageData)
    {
        return new ImageSourceConverter().ConvertFrom(imageData) as BitmapSource;
    }

    private static byte[]? ImageToByte(Image img)
    {
        return new ImageConverter().ConvertTo(img, typeof(byte[])) as byte[];
    }
}
