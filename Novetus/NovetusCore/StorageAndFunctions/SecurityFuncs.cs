#region Usings
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceModel;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TaskbarClock;
#endregion

namespace Novetus.Core
{
	#region Security Functions
	public class SecurityFuncs
	{
		[DllImport("user32.dll")]
		static extern int SetWindowText(IntPtr hWnd, string text);
        public static bool IsElevated 
		{ 
			get 
			{ 
                if (Util.IsWineRunning())
                    return true;

                return WindowsIdentity.GetCurrent().Owner.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid); 
			} 
		}

        public enum OldEncodingMode_t
		{
			MODE_AES,
			MODE_BASE64,
			MODE_DES
		}

        public static string Decode(string EncodedData, OldEncodingMode_t iDecodingMode = OldEncodingMode_t.MODE_AES, bool ignoreEncodingMode = true)
		{
            if ((iDecodingMode != OldEncodingMode_t.MODE_AES) && !ignoreEncodingMode)
            {
                switch (iDecodingMode)
                {
                    case OldEncodingMode_t.MODE_BASE64:
                        return DecodeOld(EncodedData);
                    case OldEncodingMode_t.MODE_DES:
                        return EncodedData.DecryptDES();
                }

                return "";
            }

            try
			{
#if KEYSTORE
                string decode = EncodedData.DecryptAES(GlobalKeyStore.aeskey, GlobalKeyStore.aesiv);
#else
				string decode = EncodedData.DecryptAES();
#endif
                return decode;
			}
			catch (Exception)
			{
                if (!ignoreEncodingMode)
                {
                    try
                    {
                        string decode2 = EncodedData.DecryptDES();
                        return decode2;
                    }
                    catch (Exception)
                    {
                        return DecodeOld(EncodedData);
                    }
                }

                return "";
            }
		}

		private static string DecodeOld(string EncodedData)
        {
			var EncodedBytes = Convert.FromBase64String(EncodedData);
			return System.Text.Encoding.UTF8.GetString(EncodedBytes);
		}

		public static string Encode(string plainText, OldEncodingMode_t iEncodingMode = OldEncodingMode_t.MODE_AES, bool ignoreEncodingMode = true)
		{
			if ((iEncodingMode != OldEncodingMode_t.MODE_AES) && !ignoreEncodingMode)
			{
				switch (iEncodingMode)
				{
					case OldEncodingMode_t.MODE_BASE64:
                        var plainTextBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
                        return Convert.ToBase64String(plainTextBytes);
					case OldEncodingMode_t.MODE_DES:
                        return plainText.CryptDES();
                }

				return "";
			}
			else
			{
#if KEYSTORE
                return plainText.CryptAES(GlobalKeyStore.aeskey, GlobalKeyStore.aesiv);
#else
				return plainText.CryptAES();
#endif
            }
        }

		public static string GenerateMD5(string filename)
		{
			using (var md5 = MD5.Create())
			{
				using (var stream = new BufferedStream(File.OpenRead(filename), 1200000))
				{
					return BitConverter.ToString(md5.ComputeHash(stream)).Replace("-", "");
				}
			}
		}

		private static string RandomStringTitle()
		{
			CryptoRandom random = new CryptoRandom();
			return NovetusFuncs.RandomString(random.Next(20), " ");
		}

		public static void RenameWindow(Process exe, ScriptType type, string clientname, string mapname)
		{
			if (!GlobalVars.SelectedClientInfo.AlreadyHasSecurity)
			{
				int time = 250;
				BackgroundWorker worker = new BackgroundWorker();
				worker.WorkerSupportsCancellation = true;
				worker.DoWork += (obj, e) => WorkerDoWork(exe, type, time, worker, clientname, mapname);
				worker.RunWorkerAsync();
			}
		}

		private static void WorkerKill(Process exe, ScriptType type, int time, BackgroundWorker worker, string clientname, string mapname)
		{
			worker.DoWork -= (obj, e) => WorkerDoWork(exe, type, time, worker, clientname, mapname);
			worker.CancelAsync();
			worker.Dispose();
		}

		private static void AEKill(Process exe, ScriptType type, int time, BackgroundWorker worker, string clientname, string mapname)
		{
            if (exe.IsRunning())
            {
                WorkerKill(exe, type, time, worker, clientname, mapname);
                exe.Kill();
                Client.ResetScripts();
                System.Windows.Forms.MessageBox.Show("Novetus has potentially detected a DLL Injection, modification of critical security files, or cannot find critical security files. If you believe this is in error, report this error. If you actually did intentionally trigger this warning, get a job at Arby's.", "Novetus - Security Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string[] KnownExploits =
		{
            "F889A400B12BBF80627518471A94D5F5",
            "F6F9F02F7ACD5066DBA9D5F950ED324A",
            "CF5AED527D97391260C8AF604E0E4F28",
            "4FD9A2EAE33F9A963B7133242EE9B6BA",
            "EA8004642467552092B4E0D3BBE0B1B9",
            "85344DE97163C48B25B0F40C5968B702",
            "7E5E6F674CCE12ECBE71F5BF9DEEF7D6",
            "715EDDA409570E07197CBC239F50E1AE",
            "D5D1D39184B730D0CE5EF97E8E8466D7",
            "4FD9A2EAE33F9A963B7133242EE9B6BA",
            "4496FF5FA033053C645B4E15E857A730",
            "A657C9AD7CA1DB9D98F0BDE09AA4DFAA",
            "7F9FEC347257464BCA2921B50C87698E",
            "208DDD5A07143FDD439056B3AB1D15FC",
            "B11112775D0C59E3A541653FB3BDED52",
            "86AFDF33BF428797784577B5159D98F7",
            "9B7B1359C2723F98AF79A8295A6755FA",
            "C3668D86D012345F0F5E6D97EACB2A51",
            "690453A3285D8A1549F56D365FFC79DC",
            "3A0AF3726D550CBB1ADA5A71C1A89302",
            "A5AC93B72FCDAF33CAB5D949FF84599E",
            "349178719C6ADFB90676212B40221611",
            "745F6A5E669F1667C5A4FD494B088908",
            "6DF9888ED77BA8EA2A78C5DAD5C77F6C",
            "0071B6A01EB7A6C19229707F286DB169",
            "28DAEE4BD228FB0C355C9BBFD8097FD3",
            "2C6A682034A03FD7CA9F064A1812031C",
            "A68804FE24419B7CF6758D37F0C140F7",
            "8F9D0DAB16027B67049DB72F27456EF8",
            "7F682D95CAF908FDAB656614D030C21F"
        };

        private static void WorkerDoWork(Process exe, ScriptType type, int time, BackgroundWorker worker, string clientname, string mapname)
		{
			//add a smaller delay time so the client can load fully.
			//based of half the time of the initial ClientLaunchTime.
			//Ex. due to this, 2012M can be 1.5 minutes rather than 3 minutes.
			GlobalVars.ClientLoadDelay = DateTime.Now.AddMinutes(GlobalVars.SelectedClientInfo.ClientLaunchTime * 0.5);

            if (exe.IsRunning())
			{
#if !BASICLAUNCHER
                SuperballStatus superballShot = SuperballStatus.SUPERBALL_INVALID;
#endif

                while (exe.IsRunning())
				{
					if (!exe.IsRunning())
					{
						WorkerKill(exe, type, time, worker, clientname, mapname);
						return;
					}

					exe.Refresh();

					if (DateTime.Now > GlobalVars.ClientLoadDelay)
					{
						Client.ResetScripts();
						//add an additional amount of time each cycle so new client windows can create scripts
						//based of half the time of the initial ClientLaunchTime.
						//Ex. 2012M has cycle times of 0.5 seconds.
						GlobalVars.ClientLoadDelay = DateTime.Now.AddMinutes(GlobalVars.SelectedClientInfo.ClientLaunchTime * 0.5);
					}

					string windowText = "";

					switch (type)
					{
						case ScriptType.Client:
							windowText = ("Novetus "
								+ GlobalVars.ProgramInformation.Version + " - "
								+ clientname + " "
								+ Script.Generator.GetNameForType(type)
								+ " [" + GlobalVars.CurrentServer.ToString() + "]"
								+ RandomStringTitle());
							break;
						case ScriptType.Server:
						case ScriptType.Solo:
						case ScriptType.SoloServer:
							windowText = ("Novetus "
								+ GlobalVars.ProgramInformation.Version + " - "
								+ clientname + " "
								+ Script.Generator.GetNameForType(type)
								+ (string.IsNullOrWhiteSpace(mapname) ? " [Place1]" : " [" + mapname + "]")
								+ RandomStringTitle());
							break;
						case ScriptType.Studio:
							windowText = ("Novetus Studio "
								+ GlobalVars.ProgramInformation.Version + " - "
								+ clientname
								+ (string.IsNullOrWhiteSpace(mapname) ? " [Place1]" : " [" + mapname + "]")
								+ RandomStringTitle());
							break;
						case ScriptType.OutfitView:
							windowText = ("Novetus Avatar 3D Preview "
								+ GlobalVars.ProgramInformation.Version + " - "
								+ clientname + " "
								+ RandomStringTitle());
							break;
						default:
							windowText = (Script.Generator.GetNameForType(type)
								+ RandomStringTitle());
							break;
					}

                    if (type == ScriptType.Client)
                    {
                        ProcessModuleCollection modules = exe.Modules;

                        foreach (ProcessModule module in modules)
                        {
                            string md5 = GenerateMD5(module.FileName);

                            if (KnownExploits.Contains(md5))
                            {
                                AEKill(exe, type, time, worker, clientname, mapname);
                                return;
                            }
                        }

#if !BASICLAUNCHER
                        if (superballShot != SuperballStatus.SUPERBALL_LOADED)
                        {
                            superballShot = Superball.ShootSuperball(exe);
                            if (superballShot == SuperballStatus.SUPERBALL_FAILED)
                            {
                                AEKill(exe, type, time, worker, clientname, mapname);
                                return;
                            }
                        }
#endif
                    }

                    SetWindowText(exe.MainWindowHandle, windowText);

                    Thread.Sleep(time);
				}
			}
			else
			{
				Thread.Sleep(time);
				RenameWindow(exe, type, clientname, mapname);
			}
		}

		public static string GenArrays()
		{
            CryptoRandom random = new CryptoRandom();

            string aeskey = "public static byte[] aeskey = new byte[32] { ";

            for (int i = 1; i < 33; i++)
            {
                aeskey += random.Next(0, 255) + ((i == 32) ? "" : ", ");
            }

            aeskey += " };";

            string aesiv = "public static byte[] aesiv = new byte[16] { ";

            for (int i = 1; i < 17; i++)
            {
                aesiv += random.Next(0, 255) + ((i == 16) ? "" : ", ");
            }

            aesiv += " };";

			return string.Join("\n" , new string[] { aeskey, aesiv });
		}

        // https://stackoverflow.com/a/32702160
        public static bool IsValidIP(string address)
        {
			if (address.Equals("localhost"))
				return true;

            IPAddress ip;
            if (IPAddress.TryParse(address, out ip))
            {
                switch (ip.AddressFamily)
                {
                    case AddressFamily.InterNetwork:
                        if (address.Length > 6 && address.Contains("."))
                        {
                            string[] s = address.Split('.');
                            if (s.Length == 4 && s[0].Length > 0 && s[1].Length > 0 && s[2].Length > 0 && s[3].Length > 0)
                                return true;
                        }
                        break;
                    case AddressFamily.InterNetworkV6:
                        if (address.Contains(":") && address.Length > 15)
                            return true;
                        break;
                    default:
                        break;
                }
            }

            return false;
        }

		public static bool IsValidPort(string port)
		{
            int test;
            if (!int.TryParse(port, out test))
			{
				return false;
			}

			if (test < 0)
			{
                return false;
            }

            if (test > 65535)
            {
                return false;
            }

            return true;
        }
    }
#endregion
}