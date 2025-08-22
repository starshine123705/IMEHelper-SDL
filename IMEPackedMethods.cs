using System;
using System.Runtime.InteropServices;
using System.Text;

namespace IMEHelper
{
    public class IMEPackedMethods
    {
        [DllImport("IMMHelper.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern void ActivateSystemIME(IntPtr hWnd);

        [DllImport("IMMHelper.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern void UnbindSystemIME(IntPtr hWnd);

        [DllImport("IMMHelper.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern IntPtr GetResultStr(IntPtr hwnd, out uint len);

        [DllImport("IMMHelper.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern bool GetCompositionString(IntPtr hWnd, out IntPtr outBuf, out int outBufLen);

        [DllImport("IMMHelper.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateInputContext();
        
        [DllImport("IMMHelper.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern void ReleaseSystemIME(IntPtr hImc);
    }
}
