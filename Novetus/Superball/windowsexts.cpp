#include "windowsexts.h"

// unicode aware winapi funcs
LRESULT CallWindowProcShared(WNDPROC lpPrevWndFunc, HWND hWnd, unsigned int uMsg, WPARAM wParam, LPARAM lParam)
{
    return (IsWindowUnicode(hWnd)
        ? CallWindowProcW(lpPrevWndFunc, hWnd, uMsg, wParam, lParam)
        : CallWindowProcA(lpPrevWndFunc, hWnd, uMsg, wParam, lParam));
}

LRESULT DefWindowProcShared(HWND hWnd, unsigned int uMsg, WPARAM wParam, LPARAM lParam)
{
    return (IsWindowUnicode(hWnd)
        ? DefWindowProcW(hWnd, uMsg, wParam, lParam)
        : DefWindowProcA(hWnd, uMsg, wParam, lParam));
}

LONG_PTR GetWindowLongShared(HWND hWnd, int nIndex)
{
    return (IsWindowUnicode(hWnd)
        ? GetWindowLongPtrW(hWnd, nIndex)
        : GetWindowLongPtrA(hWnd, nIndex));
}

LONG_PTR SetWindowLongShared(HWND hWnd, int nIndex, LONG_PTR dwNewLong)
{
    return (IsWindowUnicode(hWnd)
        ? SetWindowLongPtrW(hWnd, nIndex, dwNewLong)
        : SetWindowLongPtrA(hWnd, nIndex, dwNewLong));
}