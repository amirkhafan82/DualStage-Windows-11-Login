using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace DualStage.Login.Services;

/// <summary>Global emergency exit hotkey (Ctrl + Alt + F12).</summary>
public interface IShortcutService : IDisposable
{
    event EventHandler? ExitRequested;

    void Attach(IntPtr windowHandle);
}

public sealed class HotkeyService : IShortcutService
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x4453;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint VkF12 = 0x7B;

    private readonly ILogService _log;
    private HwndSource? _source;
    private IntPtr _windowHandle;
    private bool _registered;

    public HotkeyService(ILogService log)
    {
        _log = log;
    }

    public event EventHandler? ExitRequested;

    public void Attach(IntPtr windowHandle)
    {
        if (_registered)
        {
            return;
        }

        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle);
        _source?.AddHook(WndProc);

        _registered = RegisterHotKey(windowHandle, HotkeyId, ModControl | ModAlt, VkF12);
        if (_registered)
        {
            _log.Info("Global exit hotkey registered (Ctrl+Alt+F12).");
        }
        else
        {
            int error = Marshal.GetLastWin32Error();
            _log.Warn($"Global exit hotkey could not be registered (Win32 error {error}). ESC and Alt+F4 still work.");
        }
    }

    public void Dispose()
    {
        if (_registered && _windowHandle != IntPtr.Zero)
        {
            UnregisterHotKey(_windowHandle, HotkeyId);
            _registered = false;
        }

        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            ExitRequested?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
