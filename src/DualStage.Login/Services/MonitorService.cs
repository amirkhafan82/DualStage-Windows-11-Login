using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DualStage.Login.Services;

/// <summary>Screen rectangle in physical pixels.</summary>
public readonly record struct MonitorBounds(int Left, int Top, int Width, int Height);

public interface IMonitorService
{
    /// <summary>Returns the full bounds of the monitor that contains the mouse cursor.</summary>
    MonitorBounds GetBoundsForCursorMonitor();
}

public sealed class MonitorService : IMonitorService
{
    private const uint MonitorDefaultToNearest = 2;

    public MonitorBounds GetBoundsForCursorMonitor()
    {
        if (GetCursorPos(out PointNative cursor))
        {
            IntPtr monitor = MonitorFromPoint(cursor, MonitorDefaultToNearest);
            if (monitor != IntPtr.Zero)
            {
                var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    NativeRect r = info.Monitor;
                    return new MonitorBounds(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                }
            }
        }

        // Fallback: primary screen in device pixels.
        int width = GetSystemMetrics(0);
        int height = GetSystemMetrics(1);
        return new MonitorBounds(0, 0, width, height);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointNative
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect WorkArea;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out PointNative point);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(PointNative point, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
}

/// <summary>Screen rectangle in physical pixels for the fullscreen gate window.</summary>
public readonly record struct WindowRect(int Left, int Top, int Width, int Height);

/// <summary>Maps a full monitor rectangle to the gate window bounds, including the taskbar area.</summary>
public static class FullscreenPlacement
{
    public static WindowRect FromMonitor(MonitorBounds bounds)
        => new(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
}

/// <summary>Places the borderless gate window on exact physical monitor bounds.</summary>
public static class WindowPlacementService
{
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;

    public static void PlaceOnBounds(Window window, MonitorBounds bounds)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        WindowRect rect = FullscreenPlacement.FromMonitor(bounds);
        SetWindowPos(handle, IntPtr.Zero, rect.Left, rect.Top, rect.Width, rect.Height,
            SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
}
