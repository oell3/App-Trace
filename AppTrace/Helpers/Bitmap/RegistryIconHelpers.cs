using System.Runtime.InteropServices;

namespace AppTrace.Helpers.Bitmap
{
    public static class RegistryIconHelpers
    {

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }
}