using IMEHelper;
using System;
using System.Runtime.InteropServices;

public class WindowSubclasser
{
    #region 事件委托
    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private static WndProcDelegate newWndProc;
    public delegate void OnIMEActivated(IntPtr hWnd);
    public static event OnIMEActivated IMEActivated = new OnIMEActivated(ActivateIME);
    public delegate void OnIMEEntered(IntPtr hWnd, string compositionString);
    public static event OnIMEEntered IMEEntered = new OnIMEEntered(EnterIMEChar);
    #endregion
    #region Win32常量
    private const int GWL_WNDPROC = -4;
    private const int CFS_POINT = 0x0002;
    private const int WM_IME_SETCONTEXT = 0x0281;
    private const int WM_IME_STARTCOMPOSITION = 0x010D;
    private const int WM_GETDLGCODE = 0x0087;
    private const int DLGC_WANTALLKEYS = 0x0004;
    private const int WM_IME_COMPOSITION = 0x010F;
    private const int GCS_RESULTSTR = 0x0800;
    #endregion
    #region Win32 API函数
    [DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr newProc);

    [DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowLongW")]
    private static extern IntPtr SetWindowLong32(IntPtr hWnd, int nIndex, IntPtr newProc);
    [DllImport("imm32.dll")]
    private static extern bool ImmSetCompositionWindow(IntPtr hImc, ref COMPOSITIONFORM lpCompForm);

    [DllImport("imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr hWnd);

    [DllImport("imm32.dll")]
    private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hImc);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    #endregion
    #region 结构体定义
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct COMPOSITIONFORM
    {
        public int dwStyle;
        public POINT ptCurrentPos;
        public RECT rcArea;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int left, top, right, bottom;
    }
    #endregion
    /// <summary>
    /// 占位符函数，用于激活输入法
    /// </summary>
    /// <param name="hWnd">窗口句柄</param>
    private static void ActivateIME(IntPtr hWnd)
    {

    }
    /// <summary>
    /// 用于设置输入法窗口位置，基于当前窗口，请最好放在IMEActivated事件中调用
    /// </summary>
    /// <param name="hWnd">窗口句柄</param>
    /// <param name="x">x坐标</param>
    /// <param name="y">y坐标</param>
    public static void SetIMEWindowPosition(IntPtr hWnd, int x, int y)
    {
        IntPtr hImc = ImmGetContext(hWnd);
        if (hImc != IntPtr.Zero)
        {
            COMPOSITIONFORM cf = new COMPOSITIONFORM();
            cf.dwStyle = CFS_POINT;
            cf.ptCurrentPos.x = x; // 设置输入法窗口的X坐标
            cf.ptCurrentPos.y = y; // 设置输入法窗口的Y坐标
            ImmSetCompositionWindow(hImc, ref cf);
            ImmReleaseContext(hWnd, hImc);
        }
    }
    /// <summary>
    /// 占位符函数，用于处理输入法输入的字符
    /// </summary>
    /// <param name="hWnd">窗口句柄</param>
    /// <param name="compositionString">最终输入的字符</param>
    private static void EnterIMEChar(IntPtr hWnd, string compositionString)
    {
    }
    /// <summary>
    /// 初始化窗口事件函数钩子，必须调用此函数来启用IME事件，推荐在窗口创建时使用
    /// </summary>
    /// <param name="hWnd">窗口句柄</param>
    public static void SubclassWindow(IntPtr hWnd)
    {
        newWndProc = CustomWndProc;
        IntPtr newWndProcPtr = Marshal.GetFunctionPointerForDelegate(newWndProc);
        if (Environment.Is64BitProcess)
        {
            SetWindowLongPtr64(hWnd, GWL_WNDPROC, newWndProcPtr);
        }
        else
        {
            SetWindowLong32(hWnd, GWL_WNDPROC, newWndProcPtr);
        }
    }
    /// <summary>
    /// 自定义的窗口过程函数，用于处理IME相关消息
    /// </summary>
    /// <param name="hWnd">窗口句柄</param>
    /// <param name="msg">消息</param>
    /// <param name="wParam">附加消息标志位（IME消息处理无用，如果你需要处理窗口的按键按下事件需要从这个位置拿按键值，也有其他用途）</param>
    /// <param name="lParam">复杂消息标志位（IME消息处理无用，通常传递一个复杂的数据结构，我也暂且没碰到用途）</param>
    /// <returns></returns>
    private static IntPtr CustomWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_GETDLGCODE)
        {
            // 返回希望处理所有按键
            // 用于伪装对话框控件，确保接收所有键盘输入
            return (IntPtr)DLGC_WANTALLKEYS;
        }
        switch (msg)
        {
            case WM_IME_SETCONTEXT:
                // 处理IME上下文消息，可自行添加处理逻辑
                break;
            case WM_IME_STARTCOMPOSITION:
                //IME的激活事件，目前用于修改输入法窗口位置
                
                IMEActivated?.Invoke(hWnd);
                break;
            case WM_IME_COMPOSITION:
                if (((int)lParam & GCS_RESULTSTR) == GCS_RESULTSTR)
                {
                    //IME的输入完成事件（这是其中一个，另外一个是WM_IME_ENDCOMPOSITION），目前用于获取最终的组成字符串
                    IntPtr chars = IMEPackedMethods.GetResultStr(hWnd, out uint length);
                    if (chars != IntPtr.Zero && length > 0)
                    {
                        string compositionString = Marshal.PtrToStringUni(chars, (int)length);
                        IMEEntered?.Invoke(hWnd, compositionString);
                    } 
                }
                break;
        }
        // 调用基础窗口过程
        return DefWindowProc(hWnd, msg, wParam, lParam);
    }
}