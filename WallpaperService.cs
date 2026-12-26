using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WallpaperStudio;

internal static class WallpaperService
{
    private const uint SpiSetDesktopWallpaper = 0x0014;
    private const uint SpifUpdateIniFile = 0x01;
    private const uint SpifSendChange = 0x02;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(
        uint action, uint parameter, string value, uint updateFlags);

    public static void Set(string imagePath)
    {
        if (!SystemParametersInfo(
                SpiSetDesktopWallpaper,
                0,
                imagePath,
                SpifUpdateIniFile | SpifSendChange))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
