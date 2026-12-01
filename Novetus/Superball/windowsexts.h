#include <windows.h>

#pragma once

extern LRESULT CallWindowProcShared(WNDPROC lpPrevWndFunc, HWND hWnd, unsigned int uMsg, WPARAM wParam, LPARAM lParam);
extern LRESULT DefWindowProcShared(HWND hWnd, unsigned int uMsg, WPARAM wParam, LPARAM lParam);
extern LONG_PTR GetWindowLongShared(HWND hWnd, int nIndex);
extern LONG_PTR SetWindowLongShared(HWND hWnd, int nIndex, LONG_PTR dwNewLong);