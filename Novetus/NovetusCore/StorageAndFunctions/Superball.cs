#if !BASICLAUNCHER
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Novetus.Core
{
    public enum SuperballStatus
    {
        SUPERBALL_INVALID = -1,
        SUPERBALL_FAILED,
        SUPERBALL_LOADED,
    }

    public static class Superball
    {
        private const uint PROCESS_CREATE_THREAD = 0x0002;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_VM_READ = 0x0010;

        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;
        private const uint DONT_RESOLVE_DLL_REFERENCES = 0x00000001;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out UIntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryEx(string lpLibFileName, IntPtr hFile, uint dwFlags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr hLibModule);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr lpThreadAttributes, uint dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, out uint lpThreadId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeThread(IntPtr hThread, out uint lpExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static SuperballStatus ShootSuperball(Process targetProcess)
        {
            string dllFullPath = GlobalPaths.BinDir + @"\\" + GlobalPaths.SuperballFileName;

            if (!File.Exists(dllFullPath))
                return SuperballStatus.SUPERBALL_FAILED;

#if KEYSTORE
            string dllMD5 = GlobalKeyStore.SuperballMD5;
            string moduleMD5 = SecurityFuncs.GenerateMD5(dllFullPath);

            if (!moduleMD5.Equals(dllMD5))
                return SuperballStatus.SUPERBALL_FAILED;
#endif

            uint access = PROCESS_CREATE_THREAD | 
                          PROCESS_QUERY_INFORMATION | 
                          PROCESS_VM_OPERATION | 
                          PROCESS_VM_WRITE | 
                          PROCESS_VM_READ;

            IntPtr hProcess = OpenProcess(access, false, targetProcess.Id);
            if (hProcess == IntPtr.Zero)
                return SuperballStatus.SUPERBALL_FAILED;

            IntPtr allocMem = IntPtr.Zero;
            try
            {
                byte[] pathBytes = Encoding.Unicode.GetBytes(dllFullPath + "\0");

                allocMem = VirtualAllocEx(hProcess, IntPtr.Zero, (uint)pathBytes.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);

                if (allocMem == IntPtr.Zero)
                    return SuperballStatus.SUPERBALL_FAILED;

                if (!WriteProcessMemory(hProcess, allocMem, pathBytes, (uint)pathBytes.Length, out _))
                    return SuperballStatus.SUPERBALL_FAILED;

                IntPtr loadLibraryAddr = GetProcAddress(GetModuleHandle("kernel32.dll"), "LoadLibraryW");
                IntPtr hLoadThread = CreateRemoteThread(hProcess, IntPtr.Zero, 0, loadLibraryAddr, allocMem, 0, out _);
                if (hLoadThread == IntPtr.Zero)
                    return SuperballStatus.SUPERBALL_FAILED;

                WaitForSingleObject(hLoadThread, 5000);
                GetExitCodeThread(hLoadThread, out uint remoteModuleBase);
                CloseHandle(hLoadThread);

                if (remoteModuleBase == 0)
                    return SuperballStatus.SUPERBALL_FAILED;

                IntPtr localBase = LoadLibraryEx(dllFullPath, IntPtr.Zero, DONT_RESOLVE_DLL_REFERENCES);
                if (localBase == IntPtr.Zero)
                    return SuperballStatus.SUPERBALL_FAILED;

                IntPtr localInitAddr = GetProcAddress(localBase, "InitializeSuperball");
                uint rvaOffset = (uint)((long)localInitAddr - (long)localBase);
                FreeLibrary(localBase);

                if (localInitAddr == IntPtr.Zero)
                    return SuperballStatus.SUPERBALL_FAILED;

                IntPtr remoteInitAddr = new IntPtr(remoteModuleBase + rvaOffset);

                IntPtr hInitThread = CreateRemoteThread(hProcess, IntPtr.Zero, 0, remoteInitAddr, IntPtr.Zero, 0, out _);
                if (hInitThread == IntPtr.Zero)
                    return SuperballStatus.SUPERBALL_FAILED;

                CloseHandle(hInitThread);
                return SuperballStatus.SUPERBALL_LOADED;
            }
            finally
            {
                if (allocMem != IntPtr.Zero)
                {
                    VirtualFreeEx(hProcess, allocMem, 0, MEM_RELEASE);
                }

                CloseHandle(hProcess);
            }
        }
    }
}
#endif