namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

internal static class NativeMethods
{
    public const uint WmKeyDown = 0x0100;
    public const uint WmKeyUp = 0x0101;

    // Returns the window that has the keyboard focus on the calling thread.
    [DllImport("user32.dll")]
    public static extern nint GetFocus();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PostMessage(
        nint hWnd,
        uint msg,
        nint wParam,
        nint lParam);
}