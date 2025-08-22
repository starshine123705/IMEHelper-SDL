// dllmain.cpp : 定义 DLL 应用程序的入口点。
#include "pch.h"
#include <windows.h>
#include <imm.h>
#include <cstdlib> // 用于 malloc/free
#include <cwchar>  // 用于 wcscpy_s
#pragma comment(lib, "imm32.lib")
extern "C" {
// 全局变量，用于缓存输入法上下文 (HIMC)
static HIMC g_cachedHIMC = NULL;

// 新增：导出函数，用于释放从 C++ 分配的内存
__declspec(dllexport) void FreeString(wchar_t* str) {
    if (str) {
        free(str);
    }
}

// 开始输入时获取并缓存输入法上下文
__declspec(dllexport) void BeginInput(HWND hWnd) {
    if (!g_cachedHIMC) {
        // 获取窗口的输入法上下文
        g_cachedHIMC = ImmGetContext(hWnd);
    }
}

// 输入完成或取消时释放输入法上下文
__declspec(dllexport) void EndInput(HWND hWnd) {
    if (g_cachedHIMC) {
        // 释放缓存的输入法上下文
        ImmReleaseContext(hWnd, g_cachedHIMC);
        g_cachedHIMC = NULL;
    }
}

// 获取缓存的输入法上下文
__declspec(dllexport) HIMC GetCachedInputContext() {
    return g_cachedHIMC;
}

// 手动释放缓存的输入法上下文（如果需要）
__declspec(dllexport) void ReleaseCachedInputContext(HWND hWnd) {
    if (g_cachedHIMC) {
        // 释放缓存的输入法上下文
        ImmReleaseContext(hWnd, g_cachedHIMC);
        g_cachedHIMC = NULL;
    }
}
__declspec(dllexport) wchar_t* GetCompositionString(HWND hWnd, int* outLength) {
    // 同样，为了保证句柄有效，应该即时获取和释放
    HIMC hImc = ImmGetContext(hWnd);
    if (!hImc) {
        if (outLength) *outLength = 0;
        return nullptr;
    }

    // 获取组成字符串的长度（以字节为单位）
    LONG length = ImmGetCompositionStringW(hImc, GCS_COMPSTR, NULL, 0);
    if (length <= 0) {
        ImmReleaseContext(hWnd, hImc);
        if (outLength) *outLength = 0;
        return nullptr;
    }

    // 分配缓冲区用于存储组成字符串
    wchar_t* result = (wchar_t*)malloc((length + sizeof(wchar_t))); // +sizeof(wchar_t) 用于 NULL 结尾
    if (!result) {
        ImmReleaseContext(hWnd, hImc);
        if (outLength) *outLength = 0;
        return nullptr;
    }

    // 获取组成字符串
    ImmGetCompositionStringW(hImc, GCS_COMPSTR, result, length);
    result[length / sizeof(wchar_t)] = L'\0'; // 确保字符串以 NULL 结尾

    // 返回字符串长度（以字符为单位）
    if (outLength) *outLength = length / sizeof(wchar_t);
    
    ImmReleaseContext(hWnd, hImc); // 释放句柄
    return result;
}

// 使用输入法上下文获取候选词
__declspec(dllexport) wchar_t* GetResultStr(HWND hWnd, DWORD* outLength) {
    if (outLength) *outLength = 0;

    HIMC hImc = ImmGetContext(hWnd);
    if (!hImc) {
        return nullptr;
    }

    // 获取结果字符串的长度（以字节为单位）
    LONG length = ImmGetCompositionStringW(hImc, GCS_RESULTSTR, NULL, 0);
    if (length <= 0) {
        ImmReleaseContext(hWnd, hImc);
        return nullptr;
    }

    // 分配缓冲区用于存储结果字符串
    wchar_t* result = (wchar_t*)malloc(length + sizeof(wchar_t)); // +sizeof(wchar_t) 用于 NULL 结尾
    if (!result) {
        ImmReleaseContext(hWnd, hImc);
        return nullptr;
    }

    // 获取结果字符串
    ImmGetCompositionStringW(hImc, GCS_RESULTSTR, result, length);
    result[length / sizeof(wchar_t)] = L'\0'; // 确保字符串以 NULL 结尾

    // 返回字符串长度（以字符为单位）
    if (outLength) {
        *outLength = length / sizeof(wchar_t);
    }

    ImmReleaseContext(hWnd, hImc);
    return result; // 返回新分配的字符串指针
}

// 激活当前系统输入法并唤起输入法窗口
__declspec(dllexport) void ActivateSystemIME(HWND hWnd) {
    // 设置窗口焦点
    SetFocus(hWnd);
    HIMC hImc = ImmGetContext(hWnd);
    if (hImc) {
        // 关联输入法上下文并发送相关消息唤起输入法窗口
        if (!ImmGetOpenStatus(hImc))
            ImmSetOpenStatus(hImc, true);
        ImmAssociateContext(hWnd, hImc);
        PostMessageW(hWnd, WM_IME_SETCONTEXT, 1, ISC_SHOWUIALL);
        PostMessageW(hWnd, WM_IME_STARTCOMPOSITION, 0, 0);
        ImmReleaseContext(hWnd, hImc);
    }
}

// 解绑输入法上下文并通知输入法结束（可防止部分输入法 UI 残留）
__declspec(dllexport) void UnbindSystemIME(HWND hWnd) {
    // 取消窗口与输入法上下文的关联
    ImmAssociateContext(hWnd, NULL);
    // 发送消息通知输入法结束
    PostMessageW(hWnd, WM_IME_ENDCOMPOSITION, 0, 0);
}
}
