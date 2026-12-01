// includes
#define WIN32_LEAN_AND_MEAN
#include "windowsexts.h"
#include "robloxmenuid.h"
#include <map>

// typedefs for readability
typedef std::map<HWND, WNDPROC> proc_map;
typedef proc_map::iterator proc_iterator;

// vars
proc_map m_mapProcesses;
CRITICAL_SECTION m_csLock;
volatile bool m_bRunning = false;
bool m_bIsMainWindowHooked = false;

// macros
#define ENTER_CRITICAL_SECTION() ( EnterCriticalSection( &m_csLock ) )
#define LEAVE_CRITICAL_SECTION() ( LeaveCriticalSection( &m_csLock ) )

// defines
#define TIME_HOOKED 2000
#define TIME_WAITING 100

// check if the message param is one of the ids.
// WARNING: really fucking hacky.
bool IsMsgParamID( WPARAM wParam )
{
    switch ( LOWORD( wParam ) )
    {
        case ID_TOOLBAR_DRAG: 
        case ID_TOOLBAR_RESIZE: 
        case ID_TOOLBAR_MOVE:
        case ID_TOOLBAR_LOCK: 
        case ID_TOOLBAR_ANCHOR: 
        case ID_TOOLBAR_FILLWITHCOLOR:
        case ID_TOOLBAR_PICKCOLOR: 
        case ID_TOOLBAR_CHANGEMATERIAL:
        case ID_TOOLBAR_SURFACE_SMOOTH: 
        case ID_TOOLBAR_SURFACE_GLUE: 
        case ID_TOOLBAR_SURFACE_WELD:
        case ID_TOOLBAR_SURFACE_CONNECTORS: 
        case ID_TOOLBAR_SURFACE_INDENTS: 
        case ID_TOOLBAR_SURFACE_UNIVERSALS:
        case ID_TOOLBAR_SURFACE_HINGE: 
        case ID_TOOLBAR_SURFACE_MOTOR:
        case ID_TOOLBAR_PLAY: 
        case ID_TOOLBAR_PAUSE: 
        case ID_TOOLBAR_RESET:
        case ID_TOOLBAR_PAN_LEFT: 
        case ID_TOOLBAR_PAN_RIGHT: 
        case ID_TOOLBAR_TILT_UP:
        case ID_TOOLBAR_TILT_DOWN: 
        case ID_TOOLBAR_ZOOM_IN: 
        case ID_TOOLBAR_ZOOM_OUT:
        case ID_TOOLBAR_LOOKATOBJECT: 
        case ID_TOOLBAR_ZOOMEXTENTS:
        // should we include these???
        case ID_TOOLBAR_UNKNOWN1: 
        case ID_TOOLBAR_UNKNOWN2: 
        case ID_TOOLBAR_UNKNOWN3:
        case ID_TOOLBAR_UNKNOWN4: 
        case ID_TOOLBAR_UNKNOWN5: 
        case ID_TOOLBAR_UNKNOWN6:
        case ID_TOOLBAR_UNKNOWN7: 
        case ID_TOOLBAR_UNKNOWN8:
        case ID_TOOLBAR_MOVEPARTS: 
        case ID_TOOLBAR_ROTATEPARTS: 
        case ID_TOOLBAR_RESIZEPARTS:
        case ID_TOOLBAR_ONESTUDGRID: 
        case ID_TOOLBAR_ONEFITHSTUDGRID: 
        case ID_TOOLBAR_GRIDOFF:
        case ID_TOOLBAR_MANUALJOINTS:
        case ID_FILE_NEW: 
        case ID_FILE_OPEN: 
        case ID_FILE_CLOSE:
        case ID_FILE_SAVE: 
        case ID_FILE_SAVEAS: 
        case ID_FILE_PRINTSETUP:
        case ID_FILE_PRINT: 
        case ID_FILE_PRINTPREVIEW: 
        case ID_FILE_RECENTLYUSED:
        case ID_FILE_SAVESELECTION: 
        case ID_FILE_PUBLISHTOROBLOX: 
        case ID_FILE_PUBLISHSELECTION:
        case ID_EDIT_CLEAR: 
        case ID_EDIT_COPY: 
        case ID_EDIT_CUT:
        case ID_EDIT_FIND: 
        case ID_EDIT_PASTE: 
        case ID_EDIT_REPEAT:
        case ID_EDIT_REPLACE: 
        case ID_EDIT_SELECTALL: 
        case ID_EDIT_UNDO:
        case ID_EDIT_REDO: 
        case ID_EDIT_DUPLICATE: 
        case ID_EDIT_LOCK: 
        case ID_EDIT_UNLOCKALL:
        case ID_SCRIPT_LINENUMBERS: 
        case ID_SCRIPT_SELECTIONMARGIN: 
        case ID_SCRIPT_FOLDINGMARGIN:
        case ID_SCRIPT_ADDMARKER: 
        case ID_SCRIPT_DELETEMARKER: 
        case ID_SCRIPT_NEXTMARKER:
        case ID_SCRIPT_PREVMARKER:
        case ID_VIEW_PROPERTIES: 
        case ID_VIEW_EXPLORER: 
        case ID_VIEW_OUTPUT:
        case ID_VIEW_STARTPAGE: 
        case ID_VIEW_DIAGNOSTICS:
        case ID_VIEW_TASKSCHEDULER: 
        case ID_VIEW_SCRIPTS: 
        case ID_VIEW_TOOLBAR:
        case ID_VIEW_TOOLBOX:
        case ID_INSERT_CLEARSTARTERPACK: 
        case ID_INSERT_CLEARBACKPACK:
        case ID_INSERT_MODEL: 
        case ID_INSERT_OBJECT: 
        case ID_INSERT_SERVICE:
        case ID_FORMAT_GROUP: 
        case ID_FORMAT_UNGROUP: 
        case ID_FORMAT_SELECTCHILDREN:
        case ID_FORMAT_ROTATE: 
        case ID_FORMAT_TILT: 
        case ID_FORMAT_MOVEUP: 
        case ID_FORMAT_MOVEDOWN:
        case ID_FORMAT_GLUESTOWELDS: 
        case ID_FORMAT_WELDSTOSNAPS: 
        case ID_FORMAT_SETMODELFRONT:
        case ID_TOOLS_ENGINESTATS: 
        case ID_TOOLS_INSERTMODELRAW: 
        case ID_TOOLS_THUMBNAILVIEW:
        case ID_TOOLS_JOINSELECTEDBRICKS: 
        case ID_TOOLS_EXECUTESCRIPT: 
        case ID_TOOLS_GC:
        case ID_TOOLS_SETTINGS: 
        case ID_TOOLS_REPORTCRASHES:
        case ID_TOOLS_TEST_PLAYSOLO: 
        case ID_TOOLS_TEST_STARTSERVER: 
        case ID_TOOLS_TEST_STARTPLAYER:
        case ID_TOOLS_INSTANCEDUMP: 
        case ID_TOOLS_UPLOADLOGS: 
        case ID_TOOLS_OPENPLUGINSFOLDER:
        case ID_WINDOW_LIST:
        case ID_HELP_ABOUT: 
        case ID_HELP_FINDER: 
        case ID_HELP_OBJECTBROWSER:
            return true;
    }

    return false;
}

// get the sleep time for the dll wait time.
long GetSleepTime()
{
    return ( m_bIsMainWindowHooked ? TIME_HOOKED : TIME_WAITING );
}

// strips the menu
void StripWindowMenu( HWND hWnd )
{
    HMENU currentMenu = GetMenu( hWnd );
    if ( currentMenu != NULL )
    {
        SetMenu( hWnd, NULL );
        DestroyMenu( currentMenu );
        DrawMenuBar( hWnd );
    }
}

LRESULT CALLBACK HookEventHandler( HWND hWnd, unsigned int uMsg, WPARAM wParam, LPARAM lParam )
{
    if ( uMsg == WM_COMMAND && IsMsgParamID( wParam ) )
    {
        return 0;
    }

    WNDPROC process = NULL;

    ENTER_CRITICAL_SECTION();

    proc_iterator mapit = m_mapProcesses.find( hWnd );
    if ( m_mapProcesses.end() != mapit )
    {
        process = mapit->second;

        if ( uMsg == WM_NCDESTROY )
        {
            m_mapProcesses.erase( mapit );
        }
    }

    LEAVE_CRITICAL_SECTION();

    if ( process != NULL )
    {
        if ( uMsg == WM_INITMENUPOPUP || uMsg == WM_NCPAINT )
        {
            StripWindowMenu( hWnd );
        }

        return CallWindowProcShared( process, hWnd, uMsg, wParam, lParam );
    }

    return DefWindowProcShared( hWnd, uMsg, wParam, lParam );
}

void HookWindow( HWND hWnd )
{
    if ( !IsWindow( hWnd ) )
        return;

    StripWindowMenu( hWnd );

    LONG_PTR currentProc = GetWindowLongShared( hWnd, GWLP_WNDPROC );
    if ( currentProc == 0 || currentProc == (LONG_PTR)HookEventHandler )
        return;

    ENTER_CRITICAL_SECTION();

    WNDPROC orig = (WNDPROC)SetWindowLongShared( hWnd, GWLP_WNDPROC, (LONG_PTR)HookEventHandler );

    if ( orig != NULL && orig != HookEventHandler )
    {
        m_mapProcesses[hWnd] = orig;

        if ( IsWindowVisible( hWnd ) && GetWindow( hWnd, GW_OWNER ) == NULL )
        {
            m_bIsMainWindowHooked = true;
        }
    }

    LEAVE_CRITICAL_SECTION();
}

int CALLBACK EnumTopWindowsProc( HWND hWnd, LPARAM lParam )
{
    ULONG pid = 0;
    GetWindowThreadProcessId( hWnd, &pid );

    if ( pid == (ULONG)lParam )
    {
        HookWindow( hWnd );
    }

    return 1;
}

// initalizes the anti-exploit
extern "C" __declspec(dllexport) ULONG WINAPI InitializeSuperball( LPVOID lpParam )
{
    ULONG pid = GetCurrentProcessId();

    while ( m_bRunning )
    {
        EnumWindows( EnumTopWindowsProc, (LPARAM)pid );
        Sleep( GetSleepTime() );
    }

    return 0;
}

int WINAPI DllMain( HINSTANCE hinstDLL, DWORD fdwReason, LPVOID lpvReserved )
{
    switch ( fdwReason )
    {
        case DLL_PROCESS_ATTACH:
        {
            DisableThreadLibraryCalls( hinstDLL );
            InitializeCriticalSection( &m_csLock );
            m_bRunning = true;
            break;
        }

        case DLL_PROCESS_DETACH:
        {
            m_bRunning = false;
            break;
        }

        default:
        {
            break;
        }
    }

    return 1;
}