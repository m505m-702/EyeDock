// EyeDock v8.2 - 22 Living Eyes + 34 Calibrated 3D Heads + Custom Human Faces (C# 5.0 / .NET 4.x)
// Zero Python, Zero External Dependencies. Compiles natively via Windows built-in csc.exe.
// Exclusive v6.0 Features:
//   - 32-Bit Per-Pixel Alpha Layered Window + 2x/4x Supersampled HD Eye Engine (Zero Jagged Edges!)
//   - 22 Living Eye Species (Added 7 HD Anime Eyes: Starlight, Lime Leaf, Teary Ocean, Citrus, Stoic, Sunset, Honey Heart)
//   - Magnetic Drag & Drop Floating Shelf (Yoink/Dropover style) + Drag-Out from ANY card into any app
//   - Zero-Polling Native Smart Clipboard Vault (Texts, Links, Live Color Swatches, Code, Files)
//   - Real-Time FileSystemWatcher Instant Indexing (Downloads, Desktop, Screenshots, Documents)
//   - Spotlight Keyboard Navigation + Built-in Instant Math Calculator + Quick System & Web Commands
//   - Quick-Look File/Image/Text Preview Drawer + Direct File Copy (Ctrl+Shift+C)
//   - 20-20-20 Eye Care Guardian + Live CPU & RAM Telemetry + Adaptive 0% Idle CPU Engine

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace EyeDock
{
    // -----------------------------------------------------------------------
    // Lightweight Bilingual Localization Helper (Arabic RTL / English LTR)
    // -----------------------------------------------------------------------

    public static class L10n
    {
        public static string CurrentLang = "ar";

        public static bool IsEn
        {
            get { return string.Equals(CurrentLang, "en", StringComparison.OrdinalIgnoreCase); }
        }

        public static RightToLeft Rtl
        {
            get { return IsEn ? RightToLeft.No : RightToLeft.Yes; }
        }

        public static string T(string ar, string en)
        {
            return IsEn ? en : ar;
        }

        public static void SetLanguage(string lang)
        {
            CurrentLang = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ar";
        }
    }

    // -----------------------------------------------------------------------
    // Data Models & Settings (Backward-Compatible with v4.x - v6.2)
    // -----------------------------------------------------------------------

    public enum CardActionKind
    {
        NormalFile = 0,
        ClipboardText = 1,
        ClipboardLink = 2,
        ClipboardColor = 3,
        ClipboardFile = 4,
        CalcResult = 5,
        SystemCommand = 6,
        WebUrl = 7,
        NoteItem = 8,
        VaultItem = 9
    }

    [DataContract]
    public class IndexedItem
    {
        [DataMember]
        public string Name;

        [DataMember]
        public string Path;

        [DataMember]
        public string Category;

        [DataMember]
        public long Size;

        [DataMember]
        public long LastWriteUtcTicks;

        [DataMember]
        public int Usage;

        // Runtime-only enriched metadata for v5 smart cards (Clipboard, Calc, Commands)
        [IgnoreDataMember]
        public CardActionKind ActionKind;

        [IgnoreDataMember]
        public string ExtraPayload;

        [IgnoreDataMember]
        public string CustomSubtitle;

        [IgnoreDataMember]
        public string CustomExtBadge;
    }

    [DataContract]
    public class IndexPayload
    {
        [DataMember]
        public int IndexVersion;

        [DataMember]
        public long LastScanUtcTicks;

        [DataMember]
        public Dictionary<string, int> Usage;

        [DataMember]
        public List<string> Pinned;

        [DataMember]
        public Dictionary<string, List<IndexedItem>> Items;
    }

    [DataContract]
    public class ClipboardEntry
    {
        [DataMember]
        public string Id;

        [DataMember]
        public string Title;

        [DataMember]
        public string Content;

        [DataMember]
        public string Kind; // "TEXT", "LINK", "COLOR", "CODE", "FILE"

        [DataMember]
        public long TimestampUtcTicks;

        [DataMember]
        public int Usage;
    }

    [DataContract]
    public class ClipboardPayload
    {
        [DataMember]
        public List<ClipboardEntry> Entries;
    }

    [DataContract]
    public class NoteEntry
    {
        [DataMember]
        public string Id;

        [DataMember]
        public string Title;

        [DataMember]
        public string Content;

        [DataMember]
        public long TimestampUtcTicks;

        [DataMember]
        public int Usage;
    }

    [DataContract]
    public class NotesPayload
    {
        [DataMember]
        public List<NoteEntry> Entries;
    }

    [DataContract]
    public class ShelfPayload
    {
        [DataMember]
        public List<IndexedItem> Items;
    }

    [DataContract]
    public class VaultEntry
    {
        [DataMember]
        public string Id;

        [DataMember]
        public string Name;

        [DataMember]
        public string OriginalPath;

        [DataMember]
        public string EntryKind; // "FILE", "IMAGE", "APP", "DIR_ZIP"

        [DataMember]
        public long OriginalSize;

        [DataMember]
        public long AddedUtcTicks;

        [DataMember]
        public string BlobFileName;
    }

    [DataContract]
    public class VaultManifest
    {
        [DataMember]
        public List<VaultEntry> Entries;
    }

    [DataContract]
    public class VaultEnvelope
    {
        [DataMember]
        public int Version;

        [DataMember]
        public string PasswordSaltB64;

        [DataMember]
        public int Pbkdf2Iterations;

        [DataMember]
        public string PwdWrappedKeyB64;

        [DataMember]
        public string WinDpapiWrappedKeyB64;

        [DataMember]
        public string EncryptedManifestB64;
    }

    [DataContract]
    public class CustomFaceProfile
    {
        [DataMember]
        public string Id;

        [DataMember]
        public string Name;

        [DataMember]
        public string FileName;

        [DataMember]
        public float LX;

        [DataMember]
        public float LY;

        [DataMember]
        public float RX;

        [DataMember]
        public float RY;

        [DataMember]
        public float ERX;

        [DataMember]
        public float ERY;

        [DataMember]
        public float MouthX;

        [DataMember]
        public float MouthY;

        [DataMember]
        public float MouthW;

        [DataMember]
        public int LidR;

        [DataMember]
        public int LidG;

        [DataMember]
        public int LidB;

        public CustomFaceProfile()
        {
            LX = 56f;
            LY = 70f;
            RX = 104f;
            RY = 70f;
            ERX = 11.5f;
            ERY = 7.2f;
            MouthX = 80f;
            MouthY = 112f;
            MouthW = 26f;
            LidR = 214;
            LidG = 168;
            LidB = 138;
        }

        public CustomFaceProfile Clone()
        {
            CustomFaceProfile c = new CustomFaceProfile();
            c.Id = Id;
            c.Name = Name;
            c.FileName = FileName;
            c.LX = LX;
            c.LY = LY;
            c.RX = RX;
            c.RY = RY;
            c.ERX = ERX;
            c.ERY = ERY;
            c.MouthX = MouthX;
            c.MouthY = MouthY;
            c.MouthW = MouthW;
            c.LidR = LidR;
            c.LidG = LidG;
            c.LidB = LidB;
            return c;
        }
    }

    [DataContract]
    public class CustomFacesPayload
    {
        [DataMember]
        public List<CustomFaceProfile> Faces;
    }

    [DataContract]
    public class EyeSettings
    {
        [DataMember]
        public string Shape;

        [DataMember]
        public int ColorArgb;

        [DataMember]
        public bool HasCustomPos;

        [DataMember]
        public int CustomX;

        [DataMember]
        public int CustomY;

        [DataMember]
        public float EyeScale;

        [DataMember]
        public bool StealthIdle;

        [DataMember]
        public bool EyeCareEnabled;

        [DataMember]
        public int EyeCareMinutes;

        [DataMember]
        public bool ClipboardEnabled;

        [DataMember]
        public bool InitializedV5;

        [DataMember]
        public bool CpuGuardEnabled;

        [DataMember]
        public int CpuPauseThreshold;

        [DataMember]
        public bool InitializedCpuV61;

        [DataMember]
        public int EyeCount;

        [DataMember]
        public bool InitializedPairV62;

        [DataMember]
        public string Language;

        [DataMember]
        public bool InitializedLangV63;

        [DataMember]
        public string AvatarMode;

        [DataMember]
        public string HeadShape;

        [DataMember]
        public bool InitializedHeadsV70;

        [DataMember]
        public bool HeadEyesEnabled;

        [DataMember]
        public bool HeadSleepEnabled;

        [DataMember]
        public int HeadSleepSeconds;

        [DataMember]
        public bool HeadMotionEnabled;

        [DataMember]
        public bool HeadLaughEnabled;

        [DataMember]
        public bool InitializedHeadControlsV72;

        [DataMember]
        public bool DoubleClickHideEnabled;

        [DataMember]
        public int DoubleClickHideSeconds;

        [DataMember]
        public bool InitializedHideV73;

        public EyeSettings()
        {
            Shape = "real_human";
            ColorArgb = Color.FromArgb(56, 168, 142).ToArgb();
            HasCustomPos = false;
            CustomX = -1;
            CustomY = -1;
            EyeScale = 1.0f;
            StealthIdle = false;
            EyeCareEnabled = true;
            EyeCareMinutes = 20;
            ClipboardEnabled = true;
            InitializedV5 = true;
            CpuGuardEnabled = true;
            CpuPauseThreshold = 30;
            InitializedCpuV61 = true;
            EyeCount = 1;
            InitializedPairV62 = true;
            Language = "ar";
            InitializedLangV63 = true;
            AvatarMode = "eyes";
            HeadShape = "fox";
            InitializedHeadsV70 = true;
            HeadEyesEnabled = true;
            HeadSleepEnabled = true;
            HeadSleepSeconds = 15;
            HeadMotionEnabled = true;
            HeadLaughEnabled = true;
            InitializedHeadControlsV72 = true;
            DoubleClickHideEnabled = true;
            DoubleClickHideSeconds = 5;
            InitializedHideV73 = true;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(Shape)) Shape = "real_human";
            if (ColorArgb == 0) ColorArgb = Color.FromArgb(56, 168, 142).ToArgb();
            if (EyeScale < 0.36f || EyeScale > 1.65f) EyeScale = 1.0f;
            if (!InitializedV5)
            {
                StealthIdle = false;
                EyeCareEnabled = true;
                EyeCareMinutes = 20;
                ClipboardEnabled = true;
                InitializedV5 = true;
            }
            if (!InitializedCpuV61)
            {
                CpuGuardEnabled = true;
                CpuPauseThreshold = 30;
                InitializedCpuV61 = true;
            }
            if (!InitializedPairV62)
            {
                EyeCount = 1;
                InitializedPairV62 = true;
            }
            if (!InitializedLangV63)
            {
                Language = "ar";
                InitializedLangV63 = true;
            }
            if (!InitializedHeadsV70)
            {
                AvatarMode = "eyes";
                HeadShape = "fox";
                InitializedHeadsV70 = true;
            }
            if (!InitializedHeadControlsV72)
            {
                HeadEyesEnabled = true;
                HeadSleepEnabled = true;
                HeadSleepSeconds = 15;
                HeadMotionEnabled = true;
                HeadLaughEnabled = true;
                InitializedHeadControlsV72 = true;
            }
            if (!InitializedHideV73)
            {
                DoubleClickHideEnabled = true;
                DoubleClickHideSeconds = 5;
                InitializedHideV73 = true;
            }
            if (DoubleClickHideSeconds < 1 || DoubleClickHideSeconds > 300) DoubleClickHideSeconds = 5;
            if (HeadSleepSeconds < 5 || HeadSleepSeconds > 300) HeadSleepSeconds = 15;
            if (string.Equals(AvatarMode, "heads", StringComparison.OrdinalIgnoreCase)) AvatarMode = "heads";
            else if (string.Equals(AvatarMode, "faces", StringComparison.OrdinalIgnoreCase)) AvatarMode = "faces";
            else AvatarMode = "eyes";
            if (string.IsNullOrEmpty(HeadShape)) HeadShape = "fox";
            if (!string.Equals(Language, "en", StringComparison.OrdinalIgnoreCase)) Language = "ar";
            else Language = "en";
            if (EyeCount != 2) EyeCount = 1;
            if (CpuPauseThreshold < 10 || CpuPauseThreshold > 95) CpuPauseThreshold = 30;
            if (EyeCareMinutes < 5 || EyeCareMinutes > 120) EyeCareMinutes = 20;
        }
    }

    public class CategoryMeta
    {
        public string Key;
        public string Label;
        public string EnLabel;
        public string Icon;
        public Color Accent;
        public Color GlowBg;

        public string DisplayLabel
        {
            get { return L10n.IsEn ? EnLabel : Label; }
        }

        public CategoryMeta(string key, string label, string enLabel, string icon, Color accent, Color glowBg)
        {
            Key = key;
            Label = label;
            EnLabel = enLabel;
            Icon = icon;
            Accent = accent;
            GlowBg = glowBg;
        }
    }

    public enum SortMode
    {
        MostUsed = 0,
        Newest = 1,
        Largest = 2,
        Name = 3
    }

    // -----------------------------------------------------------------------
    // Native Win32, Clipboard Listener, Memory Telemetry & Shell COM Interop
    // -----------------------------------------------------------------------

    internal static class NativeMethods
    {
        public const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public const int VK_LBUTTON = 0x01;
        public const int VK_RBUTTON = 0x02;
        public const int WM_HOTKEY = 0x0312;
        public const int WM_CLIPBOARDUPDATE = 0x031D;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint VK_SPACE = 0x20;
        public const uint SHERB_NOCONFIRMATION = 0x00000001;
        public const uint SHERB_NOPROGRESSUI = 0x00000002;
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const uint ULW_ALPHA = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int x;
            public int y;

            public POINT(int px, int py)
            {
                x = px;
                y = py;
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;

            public ulong ToUInt64()
            {
                return (((ulong)dwHighDateTime) << 32) | dwLowDateTime;
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;

            public SIZE(int w, int h)
            {
                cx = w;
                cy = h;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public uint cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [Flags]
        public enum SIIGBF : uint
        {
            SIIGBF_RESIZETOFIT = 0x00,
            SIIGBF_BIGGERSIZEOK = 0x01,
            SIIGBF_MEMORYONLY = 0x02,
            SIIGBF_ICONONLY = 0x04,
            SIIGBF_THUMBNAILONLY = 0x08,
            SIIGBF_INCACHEONLY = 0x10
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        public interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        public static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IntPtr pbc,
            ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        public const uint SHCNE_DELETE = 0x00000004;
        public const uint SHCNE_RMDIR = 0x00000010;
        public const uint SHCNE_UPDATEDIR = 0x00001000;
        public const uint SHCNF_PATHW = 0x0005;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern void SHChangeNotify(uint wEventId, uint uFlags, string dwItem1, IntPtr dwItem2);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref POINT pptDst,
            ref SIZE psize,
            IntPtr hdcSrc,
            ref POINT pptSrc,
            uint crKey,
            ref BLENDFUNCTION pblend,
            uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern bool LockWorkStation();

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetSystemTimes(
            out FILETIME lpIdleTime,
            out FILETIME lpKernelTime,
            out FILETIME lpUserTime);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        // -- Genuine Windows Credential Verification (for Vault Forgot-Password Recovery) --
        public const uint CREDUIWIN_GENERIC = 0x1;
        public const uint CREDUIWIN_ENUMERATE_CURRENT_USER = 0x200;
        public const int LOGON32_LOGON_INTERACTIVE = 2;
        public const int LOGON32_LOGON_NETWORK = 3;
        public const int LOGON32_PROVIDER_DEFAULT = 0;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct CREDUI_INFO
        {
            public int cbSize;
            public IntPtr hwndParent;
            public string pszMessageText;
            public string pszCaptionText;
            public IntPtr hbmBanner;
        }

        [DllImport("credui.dll", CharSet = CharSet.Unicode)]
        public static extern uint CredUIPromptForWindowsCredentialsW(
            ref CREDUI_INFO pUiInfo,
            uint dwAuthError,
            ref uint pulAuthPackage,
            IntPtr pvInAuthBuffer,
            uint ulInAuthBufferSize,
            out IntPtr ppvOutAuthBuffer,
            out uint pulOutAuthBufferSize,
            ref bool pfSave,
            uint dwFlags);

        [DllImport("credui.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool CredUnPackAuthenticationBufferW(
            uint dwFlags,
            IntPtr pAuthBuffer,
            uint cbAuthBuffer,
            StringBuilder pszUserName,
            ref int pcchMaxUserName,
            StringBuilder pszDomainName,
            ref int pcchMaxDomainName,
            StringBuilder pszPassword,
            ref int pcchMaxPassword);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool LogonUserW(
            string lpszUsername,
            string lpszDomain,
            string lpszPassword,
            int dwLogonType,
            int dwLogonProvider,
            out IntPtr phToken);

        [DllImport("ole32.dll")]
        public static extern void CoTaskMemFree(IntPtr pv);

        [DllImport("shell32.dll")]
        public static extern int SHQueryUserNotificationState(out int pquns);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool QueryFullProcessImageName(
            IntPtr hProcess,
            uint dwFlags,
            StringBuilder lpExeName,
            ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);
    }

    // -----------------------------------------------------------------------
    // Built-In Zero-Dependency Recursive Descent Math Evaluator
    // Supports: +, -, *, /, %, ^, ( ), pi, sqrt(), sin(), cos(), tan(), abs()
    // -----------------------------------------------------------------------

    internal static class MathEvaluator
    {
        public static bool TryEvaluate(string expr, out double result)
        {
            result = 0.0;
            if (string.IsNullOrEmpty(expr)) return false;

            string s = expr.Trim();
            if (s.StartsWith("=", StringComparison.Ordinal)) s = s.Substring(1).Trim();
            if (s.Length < 2 || s.Length > 120) return false;

            // Require at least one digit and at least one math operator or function
            bool hasDigit = false;
            bool hasOp = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '0' && c <= '9') hasDigit = true;
                else if (c == '+' || c == '-' || c == '*' || c == '/' || c == '^' || c == '%' || c == '(') hasOp = true;
                else if (c == 'x' || c == 'X' || c == '×' || c == '÷') hasOp = true;
            }
            if (!hasDigit || !hasOp) return false;

            s = s.Replace("×", "*").Replace("÷", "/");

            try
            {
                Parser p = new Parser(s);
                double val = p.ParseExpression();
                p.SkipSpaces();
                if (p.Pos != p.Text.Length) return false;
                if (double.IsNaN(val) || double.IsInfinity(val)) return false;

                // Do not treat plain single numbers like "-5" as calculator queries unless "=" prefix was used
                double plain;
                if (!expr.TrimStart().StartsWith("=", StringComparison.Ordinal) &&
                    double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out plain))
                {
                    return false;
                }

                result = Math.Round(val, 8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private class Parser
        {
            public readonly string Text;
            public int Pos;

            public Parser(string text)
            {
                Text = text;
                Pos = 0;
            }

            public void SkipSpaces()
            {
                while (Pos < Text.Length && char.IsWhiteSpace(Text[Pos])) Pos++;
            }

            public double ParseExpression()
            {
                double v = ParseTerm();
                while (true)
                {
                    SkipSpaces();
                    if (Pos < Text.Length && Text[Pos] == '+')
                    {
                        Pos++;
                        v += ParseTerm();
                    }
                    else if (Pos < Text.Length && Text[Pos] == '-')
                    {
                        Pos++;
                        v -= ParseTerm();
                    }
                    else break;
                }
                return v;
            }

            private double ParseTerm()
            {
                double v = ParsePower();
                while (true)
                {
                    SkipSpaces();
                    if (Pos < Text.Length && Text[Pos] == '*')
                    {
                        Pos++;
                        v *= ParsePower();
                    }
                    else if (Pos < Text.Length && Text[Pos] == '/')
                    {
                        Pos++;
                        double d = ParsePower();
                        if (Math.Abs(d) < 1e-15) throw new DivideByZeroException();
                        v /= d;
                    }
                    else if (Pos < Text.Length && Text[Pos] == '%')
                    {
                        Pos++;
                        double d = ParsePower();
                        if (Math.Abs(d) < 1e-15) throw new DivideByZeroException();
                        v %= d;
                    }
                    else break;
                }
                return v;
            }

            private double ParsePower()
            {
                double v = ParseUnary();
                SkipSpaces();
                if (Pos < Text.Length && Text[Pos] == '^')
                {
                    Pos++;
                    double exp = ParsePower();
                    v = Math.Pow(v, exp);
                }
                return v;
            }

            private double ParseUnary()
            {
                SkipSpaces();
                if (Pos < Text.Length && Text[Pos] == '+')
                {
                    Pos++;
                    return ParseUnary();
                }
                if (Pos < Text.Length && Text[Pos] == '-')
                {
                    Pos++;
                    return -ParseUnary();
                }
                return ParsePrimary();
            }

            private double ParsePrimary()
            {
                SkipSpaces();
                if (Pos >= Text.Length) throw new FormatException();

                if (Text[Pos] == '(')
                {
                    Pos++;
                    double inside = ParseExpression();
                    SkipSpaces();
                    if (Pos >= Text.Length || Text[Pos] != ')') throw new FormatException();
                    Pos++;
                    return inside;
                }

                if (char.IsLetter(Text[Pos]))
                {
                    int start = Pos;
                    while (Pos < Text.Length && char.IsLetter(Text[Pos])) Pos++;
                    string ident = Text.Substring(start, Pos - start).ToLowerInvariant();
                    if (ident == "pi") return Math.PI;
                    if (ident == "e") return Math.E;

                    SkipSpaces();
                    if (Pos >= Text.Length || Text[Pos] != '(') throw new FormatException();
                    Pos++;
                    double arg = ParseExpression();
                    SkipSpaces();
                    if (Pos >= Text.Length || Text[Pos] != ')') throw new FormatException();
                    Pos++;

                    if (ident == "sqrt") return Math.Sqrt(arg);
                    if (ident == "abs") return Math.Abs(arg);
                    if (ident == "sin") return Math.Sin(arg * Math.PI / 180.0);
                    if (ident == "cos") return Math.Cos(arg * Math.PI / 180.0);
                    if (ident == "tan") return Math.Tan(arg * Math.PI / 180.0);
                    if (ident == "round") return Math.Round(arg);
                    throw new FormatException();
                }

                int numStart = Pos;
                bool seenDot = false;
                while (Pos < Text.Length)
                {
                    char c = Text[Pos];
                    if (c >= '0' && c <= '9') Pos++;
                    else if (c == '.' && !seenDot) { seenDot = true; Pos++; }
                    else if (c == ',') Pos++; // allow thousands separator like 1,250 * 4
                    else break;
                }
                if (Pos == numStart) throw new FormatException();
                string rawNum = Text.Substring(numStart, Pos - numStart).Replace(",", "");
                double parsed;
                if (!double.TryParse(rawNum, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                    throw new FormatException();
                return parsed;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Windows Startup Registry Helper (Live Toggle Inside EyeDock UI)
    // -----------------------------------------------------------------------

    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppValueName = "EyeDock";

        public static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppValueName);
                    return val != null && val.ToString().Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetStartupEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        string exe = "\"" + Application.ExecutablePath + "\"";
                        key.SetValue(AppValueName, exe, RegistryValueKind.String);
                    }
                    else
                    {
                        if (key.GetValue(AppValueName) != null)
                            key.DeleteValue(AppValueName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Graphics Helpers & Custom Flicker-Free Controls
    // -----------------------------------------------------------------------

    internal static class GraphicsHelper
    {
        public static GraphicsPath CreateRoundedRect(float x, float y, float width, float height, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(width, height));
            if (d <= 0.5f)
            {
                path.AddRectangle(new RectangleF(x, y, width, height));
                return path;
            }
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + width - d, y, d, d, 270, 90);
            path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
            path.AddArc(x, y + height - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillAndStrokeRounded(Graphics g, float x, float y, float w, float h, float r, Color fill, Color border, float borderW)
        {
            if (w <= 1f || h <= 1f) return;
            using (GraphicsPath path = CreateRoundedRect(x, y, w, h, r))
            using (SolidBrush br = new SolidBrush(fill))
            using (Pen pen = new Pen(border, borderW))
            {
                g.FillPath(br, path);
                if (borderW > 0f) g.DrawPath(pen, path);
            }
        }

        public static void DrawGlassSheet(Graphics g, int w, int h, float radius, Color accentAura, Color borderColor)
        {
            if (w <= 4 || h <= 4) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = CreateRoundedRect(0.5f, 0.5f, w - 1.5f, h - 1.5f, radius))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(0, h),
                    Color.FromArgb(24, 26, 36),
                    Color.FromArgb(11, 12, 18)))
                {
                    g.FillPath(bg, path);
                }

                Region oldClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);

                using (LinearGradientBrush aura = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(0, Math.Min(96, h)),
                    Color.FromArgb(38, accentAura.R, accentAura.G, accentAura.B),
                    Color.FromArgb(0, accentAura.R, accentAura.G, accentAura.B)))
                {
                    g.FillRectangle(aura, 0, 0, w, Math.Min(96, h));
                }

                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(w, 0),
                    Color.FromArgb(0, 255, 255, 255),
                    Color.FromArgb(60, 255, 255, 255)))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[]
                    {
                        Color.FromArgb(0, 255, 255, 255),
                        Color.FromArgb(85, 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255)
                    };
                    cb.Positions = new float[] { 0f, 0.5f, 1f };
                    sheen.InterpolationColors = cb;
                    using (Pen topGlow = new Pen(sheen, 1.4f))
                    {
                        g.DrawLine(topGlow, radius, 1.5f, w - radius, 1.5f);
                    }
                }

                g.Clip = oldClip;

                using (Pen bdr = new Pen(borderColor, 1.2f))
                {
                    g.DrawPath(bdr, path);
                }
            }
        }

        public static bool TryParseHexColor(string text, out Color color)
        {
            color = Color.Empty;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim();
            if (!s.StartsWith("#", StringComparison.Ordinal)) return false;
            string hex = s.Substring(1);
            if (hex.Length == 3)
            {
                hex = new string(new char[] { hex[0], hex[0], hex[1], hex[1], hex[2], hex[2] });
            }
            if (hex.Length != 6 && hex.Length != 8) return false;
            int val;
            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out val)) return false;
            if (hex.Length == 6)
            {
                color = Color.FromArgb(255, (val >> 16) & 0xFF, (val >> 8) & 0xFF, val & 0xFF);
            }
            else
            {
                color = Color.FromArgb((val >> 24) & 0xFF, (val >> 16) & 0xFF, (val >> 8) & 0xFF, val & 0xFF);
            }
            return true;
        }
    }

    internal class SmoothPanel : Panel
    {
        public SmoothPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        }
    }

    internal class PillButton : Control
    {
        public Color FillColor;
        public Color HoverFillColor;
        public Color BorderColor;
        public Color TextColor;
        public int CornerRadius;
        private bool _hovered;

        public PillButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            CornerRadius = 11;
            FillColor = Color.FromArgb(34, 34, 42);
            HoverFillColor = Color.FromArgb(48, 48, 60);
            BorderColor = Color.FromArgb(62, 62, 74);
            TextColor = Color.FromArgb(236, 236, 244);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = _hovered ? HoverFillColor : FillColor;
            GraphicsHelper.FillAndStrokeRounded(g, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f, CornerRadius, bg, BorderColor, 1f);

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(2, 0, Width - 4, Height), TextColor, flags);
        }
    }

    // -----------------------------------------------------------------------
    // 32-Bit Per-Pixel Alpha Layered Window for Floating HD Eye (Zero Jagged Edges!)
    // -----------------------------------------------------------------------

    public class EyeOverlayForm : Form
    {
        private Bitmap _ssBuffer;
        private Bitmap _finalBuffer;
        private int _bufW;
        private int _bufH;
        private int _bufFactor;

        public Action<Graphics, RectangleF> RenderCallback;
        public int EyeCount { get; set; }

        public EyeOverlayForm()
        {
            EyeCount = 1;
            Text = "EyeDock_LivingEye";
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AllowDrop = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED (True 32-bit Per-Pixel Alpha!)
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW (Hidden from Alt+Tab)
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void PresentEye(int screenX, int screenY, int width, int height, byte masterAlpha)
        {
            if (IsDisposed || width < 16 || height < 12) return;
            if (!IsHandleCreated) CreateHandle();

            if (Location.X != screenX || Location.Y != screenY || Width != width || Height != height)
            {
                SetBounds(screenX, screenY, width, height);
            }

            // Automatically boost to 4x Supersampling (16x subpixel AA) when each eye is compact/micro so details stay razor-sharp!
            int singleEyeW = EyeCount == 2 ? (width / 2) : width;
            int ssFactor = singleEyeW < 80 ? 4 : 2;
            int ssW = width * ssFactor;
            int ssH = height * ssFactor;
            if (_ssBuffer == null || _finalBuffer == null || _bufW != width || _bufH != height || _bufFactor != ssFactor)
            {
                DisposeBuffers();
                _ssBuffer = new Bitmap(ssW, ssH, PixelFormat.Format32bppArgb);
                _finalBuffer = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                _bufW = width;
                _bufH = height;
                _bufFactor = ssFactor;
            }

            // 1. Render at 2x Supersampled Retina HD Resolution
            using (Graphics gHi = Graphics.FromImage(_ssBuffer))
            {
                gHi.Clear(Color.Transparent);
                gHi.SmoothingMode = SmoothingMode.HighQuality;
                gHi.InterpolationMode = InterpolationMode.HighQualityBicubic;
                gHi.PixelOffsetMode = PixelOffsetMode.HighQuality;
                gHi.CompositingQuality = CompositingQuality.HighQuality;

                if (RenderCallback != null)
                {
                    RenderCallback(gHi, new RectangleF(0f, 0f, ssW, ssH));
                }
            }

            // 2. Downsample cleanly with HighQualityBicubic onto 32-bit ARGB screen surface
            using (Graphics gOut = Graphics.FromImage(_finalBuffer))
            {
                gOut.Clear(Color.Transparent);
                gOut.SmoothingMode = SmoothingMode.HighQuality;
                gOut.InterpolationMode = InterpolationMode.HighQualityBicubic;
                gOut.PixelOffsetMode = PixelOffsetMode.HighQuality;
                gOut.CompositingQuality = CompositingQuality.HighQuality;

                // Invisible alpha=3 hit-capsule ensures 100% reliable hover, click & file drag-drop even at micro sizes
                float padX = Math.Min(4f, width * 0.08f);
                float padY = Math.Min(3f, height * 0.08f);
                using (GraphicsPath hitPad = GraphicsHelper.CreateRoundedRect(padX, padY, Math.Max(4f, width - padX * 2f), Math.Max(4f, height - padY * 2f), Math.Max(2f, (height - padY * 2f) * 0.48f)))
                using (SolidBrush hitBr = new SolidBrush(Color.FromArgb(3, 0, 0, 0)))
                {
                    gOut.FillPath(hitBr, hitPad);
                }

                gOut.DrawImage(_ssBuffer, new Rectangle(0, 0, width, height), 0, 0, ssW, ssH, GraphicsUnit.Pixel);
            }

            // 3. Push 32-bit Per-Pixel Premultiplied Alpha Frame to DWM via UpdateLayeredWindow
            IntPtr screenDc = IntPtr.Zero;
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                memDc = NativeMethods.CreateCompatibleDC(screenDc);
                hBitmap = _finalBuffer.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.SIZE winSize = new NativeMethods.SIZE(width, height);
                NativeMethods.POINT dstPos = new NativeMethods.POINT(screenX, screenY);
                NativeMethods.POINT srcOrigin = new NativeMethods.POINT(0, 0);
                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = masterAlpha;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(
                    Handle, screenDc, ref dstPos, ref winSize,
                    memDc, ref srcOrigin, 0, ref blend, NativeMethods.ULW_ALPHA);
            }
            catch { }
            finally
            {
                if (oldBitmap != IntPtr.Zero && memDc != IntPtr.Zero) NativeMethods.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                if (memDc != IntPtr.Zero) NativeMethods.DeleteDC(memDc);
                if (screenDc != IntPtr.Zero) NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private void DisposeBuffers()
        {
            if (_ssBuffer != null) { try { _ssBuffer.Dispose(); } catch { } _ssBuffer = null; }
            if (_finalBuffer != null) { try { _finalBuffer.Dispose(); } catch { } _finalBuffer = null; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeBuffers();
            base.Dispose(disposing);
        }
    }

    // -----------------------------------------------------------------------
    // 34 Interactive 3D Animal/Fantasy Head Engine (Unique Motion, 15s Sleep, Snake Tongue!)
    // -----------------------------------------------------------------------

    public enum HeadMotionKind
    {
        AlertTilt = 0,     // Agile playful ear-perked tilt & dart (fox, happy_fox, deer, dog)
        PeekSide = 1,      // Mischievous side-to-side peek (raccoon, skunk)
        HeavyNod = 2,      // Stately slow nod & antler/trunk sway (moose, cow, elephant, horse)
        TwitchHop = 3,     // Energetic twitch & sniff-hop (squirrel, rabbit, hamster)
        PredatorTrack = 4, // Intense low stealth tracking & snap (wolf, lion, tiger, falcon)
        GentleRock = 5,    // Warm cozy slow rock / roly-poly sway (polar_bear, sheep, panda, pig)
        StubbornBob = 6,   // Determined low bob / jaw snap (badger, crocodile)
        PlayfulWobble = 7, // Cheeky rhythmic wobble & bounce (monkey, duck)
        BeatBob = 8,       // Musical crest head-bopping groove (parrot, cockatiel)
        StrutBob = 9,      // Iconic rapid pigeon strutting nod (pigeon)
        CatSway = 10,      // Sleek aloof lean & subtle tilt (cat)
        Slither = 11,      // Sinusoidal serpent weave + forked tongue on click (snake)
        SwimFigure8 = 12,  // Horizontal figure-8 cruise & banking tilt (shark)
        GhostFloat = 13,   // Zero-gravity floating hover & haunting turn (skull, cracked_skull)
        GothicTilt = 14    // Sharp mysterious angled head-tilt snap (raven)
    }

    public class HeadMeta
    {
        public string Key;
        public string ArLabel;
        public string EnLabel;
        public HeadMotionKind Motion;
        public float Speed;
        public float TiltDeg;
        public float ShiftX;
        public float ShiftY;
        public float SwayAmp;
        public float BounceAmp;
        public float PhaseOffset;
        public string ArPatternDesc;
        public string EnPatternDesc;

        public string DisplayLabel { get { return L10n.IsEn ? EnLabel : ArLabel; } }
        public string DisplayPattern { get { return L10n.IsEn ? EnPatternDesc : ArPatternDesc; } }

        public HeadMeta(string key, string ar, string en, HeadMotionKind motion, float speed, float tiltDeg, float shiftX, float shiftY, float swayAmp, float bounceAmp, float phaseOff, string arDesc, string enDesc)
        {
            Key = key; ArLabel = ar; EnLabel = en; Motion = motion;
            Speed = speed; TiltDeg = tiltDeg; ShiftX = shiftX; ShiftY = shiftY;
            SwayAmp = swayAmp; BounceAmp = bounceAmp; PhaseOffset = phaseOff;
            ArPatternDesc = arDesc; EnPatternDesc = enDesc;
        }
    }

    public static class HeadRenderer
    {
        private static readonly object CacheLock = new object();
        private static readonly Dictionary<string, Bitmap> SpriteCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static Func<string, CustomFaceProfile> _customProfileProvider;
        private static Func<string, string> _customImagePathProvider;

        public static void RegisterCustomFaceProvider(Func<string, CustomFaceProfile> profileGetter, Func<string, string> imagePathGetter)
        {
            _customProfileProvider = profileGetter;
            _customImagePathProvider = imagePathGetter;
        }

        public static bool IsCustomKey(string key)
        {
            return !string.IsNullOrEmpty(key) && key.StartsWith("custom:", StringComparison.OrdinalIgnoreCase);
        }

        public static void InvalidateCustomSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            lock (CacheLock)
            {
                Bitmap old;
                if (SpriteCache.TryGetValue(key, out old))
                {
                    SpriteCache.Remove(key);
                    try { if (old != null) old.Dispose(); } catch { }
                }
            }
        }

        public struct HeadEyeSpec
        {
            public float LX, LY, RX, RY, ERX, ERY;
            public float MouthX, MouthY, MouthW;
            public Color Lid;
            public bool IsSkull;
            public bool IsCustomHuman;

            public HeadEyeSpec(float lx, float ly, float rx, float ry, float erx, float ery, int r, int g, int b, bool isSkull)
            {
                LX = lx; LY = ly; RX = rx; RY = ry; ERX = erx; ERY = ery;
                MouthX = 0f; MouthY = 0f; MouthW = 0f;
                Lid = Color.FromArgb(255, r, g, b);
                IsSkull = isSkull;
                IsCustomHuman = false;
            }

            public static HeadEyeSpec FromCustom(CustomFaceProfile p)
            {
                HeadEyeSpec s = new HeadEyeSpec(
                    p.LX, p.LY, p.RX, p.RY,
                    Math.Max(4f, p.ERX), Math.Max(3f, p.ERY),
                    Math.Max(0, Math.Min(255, p.LidR)),
                    Math.Max(0, Math.Min(255, p.LidG)),
                    Math.Max(0, Math.Min(255, p.LidB)),
                    false);
                s.MouthX = p.MouthX;
                s.MouthY = p.MouthY;
                s.MouthW = p.MouthW;
                s.IsCustomHuman = true;
                return s;
            }
        }

        // Exact pixel-verified eye socket coordinates (160x160 sprite space) + sampled fur/skin eyelid colors for ALL 34 heads!
        private static readonly Dictionary<string, HeadEyeSpec> EyeSpecs = new Dictionary<string, HeadEyeSpec>(StringComparer.OrdinalIgnoreCase)
        {
            { "fox",           new HeadEyeSpec(56.5f, 91.5f, 103.5f, 91.5f, 12.8f, 11.8f, 198, 98, 42, false) },
            { "raccoon",       new HeadEyeSpec(54.5f, 84.5f, 105.5f, 84.5f, 11.2f, 10.5f, 40, 38, 40, false) },
            { "moose",         new HeadEyeSpec(64.5f, 82.0f, 98.5f,  82.0f, 8.0f,  9.2f,  118, 76, 46, false) },
            { "squirrel",      new HeadEyeSpec(54.5f, 90.5f, 105.5f, 90.5f, 12.0f, 13.0f, 217, 171, 130, false) },
            { "wolf",          new HeadEyeSpec(59.5f, 77.0f, 100.5f, 77.0f, 11.0f, 7.2f,  156, 152, 146, false) },
            { "polar_bear",    new HeadEyeSpec(56.0f, 68.0f, 104.0f, 68.0f, 8.2f,  8.2f,  220, 212, 198, false) },
            { "deer",          new HeadEyeSpec(56.5f, 92.5f, 103.5f, 92.5f, 12.5f, 12.0f, 208, 164, 127, false) },
            { "badger",        new HeadEyeSpec(56.5f, 83.0f, 103.5f, 83.0f, 9.2f,  9.2f,  34, 34, 36, false) },
            { "monkey",        new HeadEyeSpec(62.5f, 72.5f, 97.5f,  72.5f, 8.8f,  8.2f,  144, 84, 56, false) },
            { "cow",           new HeadEyeSpec(59.5f, 80.5f, 100.5f, 80.5f, 9.5f,  10.2f, 152, 92, 58, false) },
            { "skunk",         new HeadEyeSpec(56.5f, 83.0f, 103.5f, 83.0f, 11.6f, 11.0f, 34, 34, 38, false) },
            { "rabbit",        new HeadEyeSpec(60.5f, 104.5f,99.5f,  104.5f,10.0f, 11.5f, 198, 188, 180, false) },
            { "sheep",         new HeadEyeSpec(60.0f, 82.5f, 100.0f, 82.5f, 10.2f, 9.2f,  218, 204, 190, false) },
            { "pig",           new HeadEyeSpec(58.0f, 76.5f, 102.0f, 76.5f, 8.0f,  8.2f,  234, 160, 152, false) },
            { "dog",           new HeadEyeSpec(59.5f, 76.0f, 100.5f, 76.0f, 10.5f, 10.0f, 166, 102, 54, false) },
            { "duck",          new HeadEyeSpec(52.0f, 77.5f, 108.0f, 77.5f, 11.5f, 13.5f, 232, 218, 164, false) },
            { "falcon",        new HeadEyeSpec(52.0f, 55.2f, 109.0f, 54.8f, 12.2f, 10.8f, 122, 86, 56, false) },
            { "lion",          new HeadEyeSpec(61.5f, 77.0f, 98.5f,  77.0f, 9.0f,  9.0f,  192, 130, 62, false) },
            { "tiger",         new HeadEyeSpec(54.0f, 74.5f, 106.0f, 74.5f, 11.8f, 9.0f,  222, 148, 72, false) },
            { "parrot",        new HeadEyeSpec(51.0f, 51.5f, 109.0f, 51.5f, 7.6f,  8.8f,  232, 220, 206, false) },
            { "pigeon",        new HeadEyeSpec(54.5f, 51.5f, 105.5f, 51.5f, 7.8f,  9.5f,  119, 118, 139, false) },
            { "cat",           new HeadEyeSpec(53.0f, 89.5f, 107.0f, 89.5f, 13.8f, 12.8f, 214, 162, 106, false) },
            { "hamster",       new HeadEyeSpec(55.0f, 70.0f, 105.0f, 70.0f, 9.8f,  10.8f, 215, 149, 85, false) },
            { "panda",         new HeadEyeSpec(53.5f, 82.0f, 106.5f, 82.0f, 10.2f, 10.2f, 34, 34, 38, false) },
            { "snake",         new HeadEyeSpec(47.0f, 50.5f, 113.0f, 50.5f, 14.0f, 17.0f, 116, 160, 58, false) },
            { "crocodile",     new HeadEyeSpec(56.5f, 52.0f, 103.5f, 52.0f, 10.5f, 13.5f, 108, 134, 56, false) },
            { "cockatiel",     new HeadEyeSpec(52.5f, 87.5f, 107.5f, 87.5f, 6.8f,  7.8f,  238, 232, 192, false) },
            { "shark",         new HeadEyeSpec(53.0f, 74.0f, 107.0f, 74.0f, 8.5f,  10.5f, 116, 150, 169, false) },
            { "elephant",      new HeadEyeSpec(61.5f, 79.5f, 98.5f,  79.5f, 7.8f,  7.8f,  160, 151, 143, false) },
            { "horse",         new HeadEyeSpec(61.5f, 71.5f, 114.2f, 71.0f, 8.2f,  10.8f, 162, 100, 62, false) },
            { "happy_fox",     new HeadEyeSpec(57.0f, 90.0f, 103.0f, 90.0f, 12.2f, 11.2f, 202, 92, 36, false) },
            { "skull",         new HeadEyeSpec(60.5f, 70.0f, 99.5f,  70.0f, 13.5f, 11.0f, 224, 206, 174, true) },
            { "cracked_skull", new HeadEyeSpec(58.5f, 73.0f, 101.5f, 73.0f, 14.5f, 12.2f, 200, 182, 154, true) },
            { "raven",         new HeadEyeSpec(57.5f, 52.0f, 102.5f, 52.0f, 7.5f,  7.5f,  38, 40, 46, false) }
        };

        public static readonly HeadMeta[] Heads = new HeadMeta[]
        {
            // Row 1 (7 heads)
            new HeadMeta("fox", "ثعلب", "Fox", HeadMotionKind.AlertTilt, 1.35f, 12f, 5.5f, 4.0f, 1.8f, 1.4f, 0.0f, "ميلان سريع متيقظ مع تتبع ذكي", "Alert agile tilt & dart"),
            new HeadMeta("raccoon", "راكون", "Raccoon", HeadMotionKind.PeekSide, 1.20f, 10f, 6.0f, 3.2f, 2.8f, 1.0f, 0.7f, "تلصص فضولي يميناً ويساراً", "Curious side-to-side peek"),
            new HeadMeta("moose", "مووس", "Moose", HeadMotionKind.HeavyNod, 0.68f, 7f, 4.0f, 3.5f, 2.2f, 1.6f, 1.3f, "إيماءة ثقيلة مهيبة مع تمايل القرون", "Slow majestic antler sway"),
            new HeadMeta("squirrel", "سنجاب", "Squirrel", HeadMotionKind.TwitchHop, 2.35f, 11f, 5.5f, 4.8f, 1.6f, 2.2f, 1.9f, "قفزات خفيفة سريعة والتفاتات خاطفة", "Twitchy energetic micro-hops"),
            new HeadMeta("wolf", "ذئب", "Wolf", HeadMotionKind.PredatorTrack, 0.92f, 9f, 6.2f, 3.2f, 1.5f, 0.8f, 2.4f, "تتبّع هادئ حاد كالمفترس", "Low stealth predator tracking"),
            new HeadMeta("polar_bear", "دب قطبي", "Polar Bear", HeadMotionKind.GentleRock, 0.70f, 7f, 3.8f, 3.0f, 2.4f, 1.1f, 2.9f, "تمايل دافئ بطيء ومريح", "Warm gentle lumbering rock"),
            new HeadMeta("deer", "غزال", "Deer", HeadMotionKind.AlertTilt, 1.10f, 13f, 5.0f, 4.2f, 1.4f, 1.2f, 3.4f, "رفع رشيق للرأس وميلان لطيف", "Graceful alert lift & tilt"),

            // Row 2 (7 heads)
            new HeadMeta("badger", "غرير", "Badger", HeadMotionKind.StubbornBob, 1.25f, 8f, 4.8f, 3.0f, 1.6f, 1.5f, 0.4f, "حركة ثابتة عنيدة وهزّات قصيرة", "Stubborn determined head bob"),
            new HeadMeta("monkey", "قرد", "Monkey", HeadMotionKind.PlayfulWobble, 1.75f, 14f, 6.0f, 4.5f, 3.0f, 2.2f, 1.0f, "ترنّح مرح وارتداد نشيط", "Cheeky playful bounce & wobble"),
            new HeadMeta("cow", "بقرة", "Cow", HeadMotionKind.HeavyNod, 0.62f, 6f, 3.6f, 3.2f, 2.0f, 1.4f, 1.5f, "تمايل هادئ وإيماءة لطيفة", "Calm rhythmic chewing sway"),
            new HeadMeta("skunk", "ظربان", "Skunk", HeadMotionKind.PeekSide, 1.38f, 11f, 5.6f, 3.4f, 2.6f, 1.2f, 2.1f, "انحناءات جانبية مشاكسة", "Sassy playful side-flick"),
            new HeadMeta("rabbit", "أرنب", "Rabbit", HeadMotionKind.TwitchHop, 2.10f, 10f, 5.0f, 5.0f, 1.2f, 2.6f, 2.7f, "قفز نابض مع شمشمات سريعة", "Bouncy spring hop & sniff bob"),
            new HeadMeta("sheep", "خروف", "Sheep", HeadMotionKind.GentleRock, 0.78f, 8f, 3.8f, 3.4f, 2.2f, 1.5f, 3.2f, "طفو ناعم كالسحاب وإيماءة هادئة", "Soft dreamy cotton-cloud sway"),
            new HeadMeta("pig", "خنزير", "Pig", HeadMotionKind.GentleRock, 1.30f, 9f, 4.5f, 4.0f, 2.0f, 1.9f, 3.8f, "اهتزاز مرح وابتسامة نطّاطة", "Cheerful snorting jiggle & hop"),

            // Row 3 (7 heads)
            new HeadMeta("dog", "كلب", "Dog", HeadMotionKind.AlertTilt, 1.50f, 15f, 5.5f, 4.4f, 1.8f, 2.1f, 0.2f, "ميلان جرو فضولي ولهث سعيد", "Eager puppy head-tilt & pant bob"),
            new HeadMeta("duck", "بطة", "Duck", HeadMotionKind.PlayfulWobble, 1.48f, 12f, 5.0f, 4.0f, 3.1f, 1.6f, 0.9f, "تمايل جانبي كالبطة اللطيفة", "Cute waddling side-to-side rock"),
            new HeadMeta("falcon", "صقر", "Falcon", HeadMotionKind.PredatorTrack, 1.15f, 7f, 6.4f, 3.8f, 0.6f, 0.4f, 1.6f, "ثبات فائق والتفاتات حادة كالصقر", "Laser-stabilized raptor snap"),
            new HeadMeta("lion", "أسد", "Lion", HeadMotionKind.PredatorTrack, 0.66f, 8f, 4.8f, 3.4f, 1.9f, 1.0f, 2.2f, "مسح ملكي بطيء ومهيب", "Regal slow stately sweep"),
            new HeadMeta("tiger", "نمر", "Tiger", HeadMotionKind.PredatorTrack, 0.98f, 9f, 6.2f, 3.0f, 2.4f, 0.8f, 2.8f, "انسياب أفقي متسلل ومركز", "Smooth prowling horizontal glide"),
            new HeadMeta("parrot", "ببغاء", "Parrot", HeadMotionKind.BeatBob, 1.90f, 14f, 5.2f, 4.2f, 1.8f, 2.5f, 3.5f, "هزّة إيقاعية استوائية وميلان فضولي", "Tropical cocky beat bob"),
            new HeadMeta("pigeon", "حمامة", "Pigeon", HeadMotionKind.StrutBob, 2.65f, 8f, 4.8f, 4.4f, 1.4f, 2.4f, 4.1f, "هزّة الرقبة السريعة الشهيرة للحمامة", "Iconic pigeon strutting neck bob"),

            // Row 4 (7 heads)
            new HeadMeta("cat", "قطة", "Cat", HeadMotionKind.CatSway, 0.96f, 11f, 5.8f, 3.4f, 2.0f, 0.9f, 0.5f, "انسياب واثق وميلان هادئ", "Sleek aloof lean & curious tilt"),
            new HeadMeta("hamster", "هامستر", "Hamster", HeadMotionKind.TwitchHop, 2.55f, 9f, 4.6f, 3.8f, 1.8f, 2.0f, 1.2f, "مضغ سريع وارتجاف لطيف", "Rapid chubby wiggle-chew"),
            new HeadMeta("panda", "باندا", "Panda", HeadMotionKind.GentleRock, 0.72f, 10f, 4.2f, 3.6f, 2.8f, 1.4f, 1.8f, "تدحرج كسول وميلان مريح", "Clumsy adorable roly-poly roll"),
            new HeadMeta("snake", "ثعبان", "Snake", HeadMotionKind.Slither, 1.42f, 10f, 6.0f, 4.2f, 3.6f, 1.4f, 2.5f, "انسياب أفعى + لسان مشقوق عند النقر!", "Slither weave + tongue flick on click!"),
            new HeadMeta("crocodile", "تمساح", "Crocodile", HeadMotionKind.StubbornBob, 0.74f, 6f, 5.0f, 2.6f, 2.2f, 0.9f, 3.1f, "طفو منخفض ثقيل وعضّة عند النقر", "Heavy low drift & snap on click"),
            new HeadMeta("cockatiel", "كوكاتيل", "Cockatiel", HeadMotionKind.BeatBob, 2.15f, 13f, 4.8f, 4.6f, 1.5f, 2.8f, 3.7f, "رقصة إيقاعية سعيدة للعرف", "Happy musical crest head-bop"),
            new HeadMeta("shark", "قرش", "Shark", HeadMotionKind.SwimFigure8, 1.22f, 12f, 6.8f, 3.2f, 4.4f, 1.6f, 4.4f, "سباحة مستمرة بشكل 8 مع ميلان", "Figure-8 swimming cruise & bank"),

            // Row 5 (6 heads)
            new HeadMeta("elephant", "فيل", "Elephant", HeadMotionKind.HeavyNod, 0.58f, 7f, 3.8f, 3.4f, 2.8f, 1.8f, 0.3f, "تمايل بطيء مهيب للخرطوم والأذنين", "Slow stately trunk & ear sway"),
            new HeadMeta("horse", "حصان", "Horse", HeadMotionKind.HeavyNod, 1.08f, 9f, 4.5f, 4.6f, 1.5f, 2.2f, 1.1f, "إيماءة خبب فخورة للرأس", "Proud rhythmic trotting nod"),
            new HeadMeta("happy_fox", "ثعلب سعيد", "Happy Fox", HeadMotionKind.AlertTilt, 1.58f, 13f, 5.8f, 4.2f, 2.2f, 1.9f, 1.7f, "ابتسامة نشيطة وقفزة فرحة", "Extra cheerful bouncy fox tilt"),
            new HeadMeta("skull", "جمجمة", "Skull", HeadMotionKind.GhostFloat, 0.85f, 10f, 5.2f, 4.8f, 2.0f, 3.0f, 2.3f, "طفو شبحي بانعدام الجاذبية", "Zero-gravity eerie floating hover"),
            new HeadMeta("cracked_skull", "جمجمة مصدّعة", "Cracked Skull", HeadMotionKind.GhostFloat, 1.12f, 13f, 5.6f, 5.0f, 2.4f, 3.2f, 3.0f, "طفو متقطع غامض مع رجفة خفيفة", "Haunted twitchy ghost-drift"),
            new HeadMeta("raven", "غراب", "Raven", HeadMotionKind.GothicTilt, 1.18f, 16f, 5.4f, 3.8f, 1.4f, 1.0f, 3.9f, "إمالة رأس قوطية حادة ومراقِبة", "Sharp gothic angled head-tilt")
        };

        public static HeadMeta GetMeta(string key)
        {
            if (IsCustomKey(key))
            {
                CustomFaceProfile p = _customProfileProvider != null ? _customProfileProvider(key) : null;
                string label = (p != null && !string.IsNullOrEmpty(p.Name)) ? p.Name : L10n.T("وجه شخصي", "My Face");
                return new HeadMeta(
                    key, label, label,
                    HeadMotionKind.AlertTilt, 1.05f, 11.5f, 5.2f, 3.8f, 1.6f, 1.1f, 0.0f,
                    "وجه بشري تفاعلي — عيون، نوم، هزّ، وضحك عند النقر المزدوج!",
                    "Interactive human face — eyes, sleep, shake & double-click laugh!");
            }
            for (int i = 0; i < Heads.Length; i++)
            {
                if (string.Equals(Heads[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return Heads[i];
            }
            return Heads[0];
        }

        public static Bitmap GetSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) key = "fox";
            lock (CacheLock)
            {
                Bitmap existing;
                if (SpriteCache.TryGetValue(key, out existing)) return existing;

                Bitmap loaded = null;
                if (IsCustomKey(key))
                {
                    try
                    {
                        string customPath = _customImagePathProvider != null ? _customImagePathProvider(key) : null;
                        if (!string.IsNullOrEmpty(customPath) && File.Exists(customPath))
                        {
                            byte[] rawBytes = File.ReadAllBytes(customPath);
                            using (MemoryStream ms = new MemoryStream(rawBytes))
                            using (Image tmp = Image.FromStream(ms))
                            {
                                loaded = new Bitmap(tmp);
                            }
                        }
                    }
                    catch { }
                    if (loaded != null) SpriteCache[key] = loaded;
                    return loaded;
                }

                try
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    string resName = "EyeDock.Heads." + key + ".png";
                    using (Stream st = asm.GetManifestResourceStream(resName))
                    {
                        if (st != null)
                        {
                            using (Image tmp = Image.FromStream(st, false, false))
                            {
                                loaded = new Bitmap(tmp);
                            }
                        }
                    }
                }
                catch { }

                if (loaded == null)
                {
                    try
                    {
                        string disk = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "heads", key + ".png");
                        if (File.Exists(disk))
                        {
                            using (Image tmp = Image.FromFile(disk))
                            {
                                loaded = new Bitmap(tmp);
                            }
                        }
                    }
                    catch { }
                }

                if (loaded != null) SpriteCache[key] = loaded;
                return loaded;
            }
        }

        public static void DrawHead(
            Graphics g,
            RectangleF bounds,
            string headKey,
            float lookX,
            float lookY,
            float blinkAmount,
            float phase,
            float sleepBlend,
            float clickBounce,
            float wakeBounce,
            float tongueProgress,
            bool hovered,
            float holdProgress,
            bool isDragging,
            bool isDropTarget)
        {
            DrawHead(g, bounds, headKey, lookX, lookY, blinkAmount, phase, sleepBlend,
                clickBounce, wakeBounce, tongueProgress, hovered, holdProgress, isDragging, isDropTarget,
                true, true, 0f, 1f, 0f, null, null);
        }

        public static void DrawHead(
            Graphics g,
            RectangleF bounds,
            string headKey,
            float lookX,
            float lookY,
            float blinkAmount,
            float phase,
            float sleepBlend,
            float clickBounce,
            float wakeBounce,
            float tongueProgress,
            bool hovered,
            float holdProgress,
            bool isDragging,
            bool isDropTarget,
            bool eyesEnabled,
            bool motionEnabled,
            float laughBlend,
            float laughIntensity,
            float shakeBlend,
            Bitmap customSpriteOverride,
            CustomFaceProfile customProfileOverride)
        {
            if (bounds.Width < 12f || bounds.Height < 12f) return;

            HeadMeta meta = GetMeta(headKey);
            Bitmap sprite = customSpriteOverride ?? GetSprite(meta.Key);
            if (sprite == null)
            {
                meta = Heads[0];
                sprite = GetSprite(meta.Key);
                if (sprite == null) return;
            }

            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            float unit = Math.Min(bounds.Width, bounds.Height) / 86f;
            float awake = 1f - Math.Max(0f, Math.Min(1f, sleepBlend));
            float t = phase * meta.Speed + meta.PhaseOffset;
            float motionMult = motionEnabled ? 1f : 0f;

            // Compute each head's UNIQUE movement pattern (respects HeadMotionEnabled!)
            float animX = 0f;
            float animY = 0f;
            float animRot = 0f;
            float scaleX = 1f;
            float scaleY = 1f;

            if (motionEnabled)
            {
                switch (meta.Motion)
                {
                    case HeadMotionKind.AlertTilt:
                        animX = (float)Math.Sin(t * 0.9) * meta.SwayAmp;
                        animY = (float)(-Math.Abs(Math.Sin(t * 1.4)) * meta.BounceAmp);
                        animRot = (float)(Math.Sin(t * 0.65) * 4.5 + Math.Sin(t * 2.1) * 1.4);
                        break;
                    case HeadMotionKind.PeekSide:
                        animX = (float)Math.Sin(t * 1.15) * meta.SwayAmp * 1.35f;
                        animY = (float)Math.Abs(Math.Sin(t * 1.15)) * -1.4f;
                        animRot = (float)Math.Sin(t * 1.15) * 9.5f;
                        break;
                    case HeadMotionKind.HeavyNod:
                        animX = (float)Math.Sin(t * 0.72) * meta.SwayAmp;
                        animY = (float)Math.Sin(t * 1.44) * meta.BounceAmp;
                        animRot = (float)Math.Sin(t * 0.72) * 5.2f;
                        break;
                    case HeadMotionKind.TwitchHop:
                        double hop = Math.Max(0.0, Math.Sin(t * 2.2));
                        double twitch = Math.Pow(Math.Max(0.0, Math.Sin(t * 0.9)), 9.0) * Math.Sin(t * 9.0);
                        animX = (float)(Math.Sin(t * 1.3) * meta.SwayAmp * 0.7 + twitch * 3.8);
                        animY = (float)(-hop * hop * meta.BounceAmp * 1.4);
                        animRot = (float)(twitch * 11.0 + Math.Sin(t * 1.5) * 3.2);
                        scaleY = 1f + (float)(hop * 0.045);
                        scaleX = 1f - (float)(hop * 0.025);
                        break;
                    case HeadMotionKind.PredatorTrack:
                        animX = (float)Math.Sin(t * 0.85) * meta.SwayAmp;
                        animY = (float)(Math.Cos(t * 1.7) * meta.BounceAmp * 0.6 + 0.6f);
                        animRot = (float)Math.Sin(t * 0.85) * 3.5f;
                        break;
                    case HeadMotionKind.GentleRock:
                        animX = (float)Math.Sin(t * 0.8) * meta.SwayAmp;
                        animY = (float)Math.Sin(t * 1.6) * meta.BounceAmp * 0.85f;
                        animRot = (float)Math.Sin(t * 0.8) * 6.8f;
                        break;
                    case HeadMotionKind.StubbornBob:
                        animX = (float)Math.Sin(t * 1.1) * meta.SwayAmp;
                        animY = (float)(Math.Sin(t * 2.2) * meta.BounceAmp);
                        animRot = (float)Math.Sin(t * 1.1) * 4.0f;
                        if (meta.Key == "crocodile" && clickBounce > 0.02f)
                        {
                            scaleY = 1f - 0.14f * (float)Math.Sin(clickBounce * Math.PI);
                            scaleX = 1f + 0.11f * (float)Math.Sin(clickBounce * Math.PI);
                        }
                        break;
                    case HeadMotionKind.PlayfulWobble:
                        animX = (float)Math.Sin(t * 1.45) * meta.SwayAmp;
                        animY = (float)(-Math.Abs(Math.Cos(t * 1.45)) * meta.BounceAmp);
                        animRot = (float)Math.Sin(t * 1.45) * 11.5f;
                        break;
                    case HeadMotionKind.BeatBob:
                        double beat = Math.Abs(Math.Sin(t * 2.2));
                        animX = (float)Math.Sin(t * 1.1) * meta.SwayAmp * 0.8f;
                        animY = (float)(-Math.Pow(beat, 1.5) * meta.BounceAmp * 1.45f);
                        animRot = (float)Math.Sin(t * 1.1) * 9.0f;
                        scaleY = 1f + (float)(beat * 0.04);
                        break;
                    case HeadMotionKind.StrutBob:
                        double strut = Math.Sin(t * 2.4);
                        animX = (float)(strut * meta.SwayAmp * 1.8f);
                        animY = (float)(-Math.Abs(Math.Sin(t * 2.4)) * meta.BounceAmp * 1.3f);
                        animRot = (float)(Math.Cos(t * 2.4) * 5.0f);
                        scaleX = 1f + (float)(strut * 0.05f);
                        break;
                    case HeadMotionKind.CatSway:
                        animX = (float)Math.Sin(t * 0.78) * meta.SwayAmp;
                        animY = (float)Math.Sin(t * 1.56) * meta.BounceAmp * 0.7f;
                        animRot = (float)(Math.Sin(t * 0.78) * 6.5 + Math.Sin(t * 1.56) * 1.8);
                        break;
                    case HeadMotionKind.Slither:
                        animX = (float)(Math.Sin(t * 1.45) * meta.SwayAmp * 1.25f);
                        animY = (float)(Math.Sin(t * 2.90) * meta.BounceAmp * 0.85f);
                        animRot = (float)(Math.Cos(t * 1.45) * 7.5f);
                        break;
                    case HeadMotionKind.SwimFigure8:
                        animX = (float)(Math.Sin(t * 1.15) * meta.SwayAmp * 1.35f);
                        animY = (float)(Math.Sin(t * 2.30) * meta.BounceAmp * 1.15f);
                        animRot = (float)(Math.Cos(t * 1.15) * 9.5f);
                        break;
                    case HeadMotionKind.GhostFloat:
                        animX = (float)(Math.Sin(t * 0.75) * meta.SwayAmp);
                        animY = (float)(Math.Sin(t * 1.50) * meta.BounceAmp * 1.3f);
                        animRot = (float)(Math.Sin(t * 0.75) * 6.0f);
                        if (meta.Key == "cracked_skull")
                        {
                            double jitter = Math.Pow(Math.Max(0.0, Math.Sin(t * 1.4)), 14.0) * Math.Sin(t * 18.0);
                            animX += (float)(jitter * 3.0);
                            animRot += (float)(jitter * 8.0);
                        }
                        break;
                    case HeadMotionKind.GothicTilt:
                        double snap = Math.Tanh(Math.Sin(t * 0.85) * 3.2);
                        animX = (float)(snap * meta.SwayAmp * 0.8f);
                        animY = (float)(-Math.Abs(Math.Sin(t * 1.7)) * meta.BounceAmp * 0.7f);
                        animRot = (float)(snap * 14.0);
                        break;
                }
            }

            // Smooth sleep blend: stop chasing mouse, droop head gently, breathe slowly!
            float effLookX = lookX * awake;
            float effLookY = lookY * awake;
            float breath = (float)Math.Sin(phase * 0.65);
            float sleepDroopY = sleepBlend * 5.2f;
            float sleepTilt = sleepBlend * 11.5f;
            float sleepScale = 1f + sleepBlend * (breath * 0.036f - 0.045f);

            // Interactive Head-Shake wobble (on mouse wiggle or manual shake trigger!)
            float shakeX = 0f;
            float shakeRot = 0f;
            if (shakeBlend > 0.01f)
            {
                float sw = (float)Math.Sin(phase * 15.5);
                shakeX = sw * 5.4f * shakeBlend;
                shakeRot = sw * 16.5f * shakeBlend;
                scaleX += Math.Abs(sw) * 0.04f * shakeBlend;
            }

            // Joyful Double/Multi-Click Laugh Animation!
            float laughY = 0f;
            float laughRot = 0f;
            float giggleWave = 0f;
            if (laughBlend > 0.01f)
            {
                float freq = 10.5f + laughIntensity * 2.2f;
                giggleWave = (float)Math.Abs(Math.Sin(phase * freq));
                laughY = -giggleWave * (5.0f + laughIntensity * 2.2f) * laughBlend;
                laughRot = (float)Math.Sin(phase * (freq * 0.72f)) * (7.5f + laughIntensity * 2.8f) * laughBlend;
                scaleX += (0.048f - giggleWave * 0.025f) * laughBlend;
                scaleY += (giggleWave * 0.070f - 0.022f) * laughBlend;
            }

            // Click & wake-up joyous spring bounce!
            float clickLift = clickBounce > 0.01f ? (float)(-Math.Sin(clickBounce * Math.PI) * 4.8) : 0f;
            float wakeLift = wakeBounce > 0.01f ? (float)(-Math.Sin(wakeBounce * Math.PI) * 6.5) : 0f;
            float hoverBoost = hovered ? 0.07f : 0f;
            float dragBoost = isDragging ? 0.08f : (isDropTarget ? 0.10f : (holdProgress * 0.05f));

            float tx = (effLookX * meta.ShiftX * motionMult + animX * awake + shakeX) * unit;
            float ty = (effLookY * meta.ShiftY * motionMult + animY * awake + sleepDroopY + clickLift + wakeLift + laughY) * unit;
            float rot = effLookX * meta.TiltDeg * motionMult + animRot * awake + sleepTilt + shakeRot + laughRot;
            float baseScale = (0.76f + hoverBoost + dragBoost) * sleepScale;
            if (clickBounce > 0.01f && meta.Key != "crocodile" && laughBlend < 0.1f)
            {
                float bPop = (float)Math.Sin(clickBounce * Math.PI) * 0.08f;
                scaleX += bPop * 0.65f;
                scaleY += bPop;
            }

            // Soft floating shadow underneath head
            float headSize = Math.Min(bounds.Width, bounds.Height) * baseScale;
            using (GraphicsPath shPath = new GraphicsPath())
            {
                float sw = headSize * 0.72f;
                float sh = headSize * 0.20f;
                shPath.AddEllipse(cx + tx * 0.4f - sw / 2f, cy + headSize * 0.40f + sleepDroopY * 0.4f * unit, sw, sh);
                using (PathGradientBrush pgb = new PathGradientBrush(shPath))
                {
                    pgb.CenterColor = Color.FromArgb((int)(92 - sleepBlend * 22), 0, 0, 0);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, 0, 0, 0) };
                    g.FillPath(pgb, shPath);
                }
            }

            // Resolve EyeSpec (built-in 34 heads or custom human face profile)
            HeadEyeSpec eyeSpec = default(HeadEyeSpec);
            bool hasEyeSpec = false;
            if (customProfileOverride != null)
            {
                eyeSpec = HeadEyeSpec.FromCustom(customProfileOverride);
                hasEyeSpec = true;
            }
            else if (IsCustomKey(meta.Key))
            {
                CustomFaceProfile cp = _customProfileProvider != null ? _customProfileProvider(meta.Key) : null;
                if (cp != null)
                {
                    eyeSpec = HeadEyeSpec.FromCustom(cp);
                    hasEyeSpec = true;
                }
            }
            else
            {
                hasEyeSpec = EyeSpecs.TryGetValue(meta.Key, out eyeSpec);
            }

            GraphicsState st = g.Save();
            try
            {
                g.TranslateTransform(cx + tx, cy + ty);
                g.RotateTransform(rot);
                g.ScaleTransform(scaleX, scaleY);

                RectangleF dst = new RectangleF(-headSize / 2f, -headSize / 2f, headSize, headSize);

                if (sleepBlend > 0.02f)
                {
                    // Gentle cozy luminance dim while sleeping
                    float dim = 1f - 0.18f * sleepBlend;
                    float[][] mat = new float[][]
                    {
                        new float[] { dim, 0, 0, 0, 0 },
                        new float[] { 0, dim, 0, 0, 0 },
                        new float[] { 0, 0, dim * 1.03f, 0, 0 },
                        new float[] { 0, 0, 0, 1, 0 },
                        new float[] { 0, 0, 0, 0, 1 }
                    };
                    using (ImageAttributes ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(new ColorMatrix(mat));
                        g.DrawImage(sprite, Rectangle.Round(dst), 0, 0, sprite.Width, sprite.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                else
                {
                    g.DrawImage(sprite, dst);
                }

                // Live Cursor-Tracking Pupils, Natural Blinking, Sleep Eyelids & Happy Laughing Eyes (^ ^)!
                if (hasEyeSpec)
                {
                    float effBlink = eyesEnabled ? blinkAmount : 0f;
                    float eyeClose = ComputeHeadEyeClose(effBlink, sleepBlend, phase);
                    DrawLivingHeadEyes(g, dst, eyeSpec, effLookX, effLookY, eyeClose, sleepBlend, laughBlend, giggleWave, eyesEnabled);

                    // Rosy giggle cheeks & animated laughing mouth when laughing!
                    if (laughBlend > 0.05f && !eyeSpec.IsSkull)
                    {
                        DrawLaughCheeksAndMouth(g, dst, eyeSpec, laughBlend, giggleWave);
                    }
                }

                // SNAKE SIGNATURE: Animated Forked Crimson Tongue on Mouse Click!
                if (meta.Key == "snake" && tongueProgress > 0.001f && tongueProgress < 1.0f)
                {
                    DrawSnakeForkedTongue(g, dst, tongueProgress);
                }
            }
            finally
            {
                g.Restore(st);
            }

            // Floating animated Z z z sleep bubbles when sleeping!
            if (sleepBlend > 0.15f)
            {
                DrawSleepZzz(g, cx + headSize * 0.22f, cy - headSize * 0.30f, unit, phase, sleepBlend);
            }

            // Floating joyful laugh bubbles when double/multi-clicked!
            if (laughBlend > 0.10f)
            {
                DrawLaughBubbles(g, cx, cy - headSize * 0.34f, headSize * 0.34f, unit, phase, laughBlend, laughIntensity);
            }
        }

        private static float ComputeHeadEyeClose(float blinkAmount, float sleepBlend, float phase)
        {
            float sleepy = 0f;
            if (sleepBlend > 0.02f)
            {
                // Drowsy ramp to full peaceful sleep close, with subtle occasional lazy lid flutter!
                sleepy = Math.Min(1.0f, sleepBlend * 1.18f);
                if (sleepBlend > 0.85f)
                {
                    double rem = Math.Sin(phase * 0.32);
                    if (rem > 0.96) sleepy = 0.78f;
                }
            }
            return Math.Max(0f, Math.Min(1f, Math.Max(blinkAmount, sleepy)));
        }

        private static void DrawLivingHeadEyes(
            Graphics g, RectangleF dst, HeadEyeSpec spec,
            float lookX, float lookY, float eyeClose, float sleepBlend, float laughBlend, float giggleWave, bool eyesEnabled)
        {
            // If user toggled live eyes OFF and we aren't sleeping or laughing, preserve original sprite/photo eyes untouched!
            if (!eyesEnabled && sleepBlend < 0.04f && laughBlend < 0.08f) return;

            float sx = dst.Width / 160f;
            float sy = dst.Height / 160f;
            float[] exs = new float[] { spec.LX, spec.RX };
            float[] eys = new float[] { spec.LY, spec.RY };

            Color lidLight = ControlPaint.Light(spec.Lid, 0.24f);
            Color lidMid = spec.Lid;
            Color lidDark = ControlPaint.Dark(spec.Lid, 0.28f);
            bool darkFur = (spec.Lid.R + spec.Lid.G + spec.Lid.B) < 165;
            Color lashInk = darkFur
                ? Color.FromArgb(215, 168, 176, 192)
                : Color.FromArgb(240, Math.Max(8, spec.Lid.R / 5), Math.Max(8, spec.Lid.G / 5), Math.Max(8, spec.Lid.B / 5));

            for (int i = 0; i < 2; i++)
            {
                float ex = dst.X + exs[i] * sx;
                float ey = dst.Y + eys[i] * sy;
                float erx = spec.ERX * sx;
                float ery = spec.ERY * sy;
                if (erx < 1.5f || ery < 1.5f) continue;

                // Slightly expanded cover clip for blink/sleep/laugh so 100% of dark eye rims are cleanly hidden!
                float lidScale = (eyeClose > 0.02f || laughBlend > 0.08f) ? 1.09f : 1.00f;
                float crx = erx * lidScale;
                float cry = ery * lidScale;
                float cw = crx * 2f;
                float ch = cry * 2f;

                GraphicsState eyeState = g.Save();
                try
                {
                    using (GraphicsPath clipPath = new GraphicsPath())
                    {
                        clipPath.AddEllipse(ex - crx, ey - cry, cw, ch);
                        g.SetClip(clipPath, CombineMode.Intersect);

                        // 1. Live Cursor-Tracking Glossy Pupils (Zero Double-Dot! Masked cleanly inside iris!)
                        if (eyesEnabled && eyeClose < 0.86f && laughBlend < 0.45f)
                        {
                            float px = ex + lookX * erx * (spec.IsCustomHuman ? 0.28f : 0.24f);
                            float py = ey + lookY * ery * 0.20f;

                            if (spec.IsSkull)
                            {
                                float orbAlpha = (1f - sleepBlend) * (1f - eyeClose);
                                if (orbAlpha > 0.05f)
                                {
                                    float or = Math.Max(2f, erx * 0.42f);
                                    using (GraphicsPath op = new GraphicsPath())
                                    {
                                        op.AddEllipse(px - or * 1.4f, py - or * 1.4f, or * 2.8f, or * 2.8f);
                                        using (PathGradientBrush og = new PathGradientBrush(op))
                                        {
                                            og.CenterColor = Color.FromArgb((int)(225 * orbAlpha), 145, 245, 255);
                                            og.SurroundColors = new Color[] { Color.FromArgb(0, 40, 180, 225) };
                                            g.FillPath(og, op);
                                        }
                                    }
                                    using (SolidBrush core = new SolidBrush(Color.FromArgb((int)(245 * orbAlpha), 240, 255, 255)))
                                    {
                                        g.FillEllipse(core, px - or * 0.48f, py - or * 0.48f, or * 0.96f, or * 0.96f);
                                    }
                                }
                            }
                            else if (spec.IsCustomHuman)
                            {
                                // Realistic moving human iris + crisp specular glint with opaque-core sclera mask (zero double-iris!)
                                float ir = Math.Max(1.8f, Math.Min(erx * 0.45f, ery * 0.78f));
                                using (GraphicsPath irCover = new GraphicsPath())
                                {
                                    irCover.AddEllipse(ex - erx * 0.92f, ey - ery * 0.94f, erx * 1.84f, ery * 1.88f);
                                    using (PathGradientBrush scBr = new PathGradientBrush(irCover))
                                    {
                                        ColorBlend scCb = new ColorBlend(3);
                                        scCb.Colors = new Color[]
                                        {
                                            Color.FromArgb(0, 232, 226, 220),
                                            Color.FromArgb(238, 240, 236, 232),
                                            Color.FromArgb(248, 246, 243, 240)
                                        };
                                        scCb.Positions = new float[] { 0.0f, 0.34f, 1.0f };
                                        scBr.InterpolationColors = scCb;
                                        g.FillPath(scBr, irCover);
                                    }
                                }
                                using (GraphicsPath irPath = new GraphicsPath())
                                {
                                    irPath.AddEllipse(px - ir, py - ir, ir * 2f, ir * 2f);
                                    using (PathGradientBrush irBr = new PathGradientBrush(irPath))
                                    {
                                        irBr.CenterColor = Color.FromArgb(246, 98, 64, 40);
                                        irBr.SurroundColors = new Color[] { Color.FromArgb(250, 32, 20, 14) };
                                        g.FillPath(irBr, irPath);
                                    }
                                }
                                float pr = ir * 0.50f;
                                using (SolidBrush pBr = new SolidBrush(Color.FromArgb(250, 12, 10, 14)))
                                {
                                    g.FillEllipse(pBr, px - pr, py - pr, pr * 2f, pr * 2f);
                                }
                                float gr1 = Math.Max(0.8f, ir * 0.27f);
                                using (SolidBrush hi = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
                                {
                                    g.FillEllipse(hi, px - ir * 0.32f - gr1, py - ir * 0.32f - gr1, gr1 * 2f, gr1 * 2f);
                                }
                            }
                            else
                            {
                                // Opaque-core radial dark iris globe completely masks the sprite's static baked white catchlight
                                // while preserving the animal's natural outer iris ring & white sclera! Zero double-dot ghosting!
                                using (GraphicsPath globe = new GraphicsPath())
                                {
                                    float gx = erx * 0.84f;
                                    float gy = ery * 0.84f;
                                    globe.AddEllipse(ex - gx, ey - gy, gx * 2f, gy * 2f);
                                    using (PathGradientBrush maskBr = new PathGradientBrush(globe))
                                    {
                                        ColorBlend cb = new ColorBlend(3);
                                        cb.Colors = new Color[]
                                        {
                                            Color.FromArgb(0, 14, 10, 14),
                                            Color.FromArgb(236, 14, 10, 14),
                                            Color.FromArgb(248, 12, 10, 14)
                                        };
                                        cb.Positions = new float[] { 0.0f, 0.42f, 1.0f };
                                        maskBr.InterpolationColors = cb;
                                        g.FillPath(maskBr, globe);
                                    }
                                }

                                // Smooth glossy 3D dark pupil shifting naturally inside the iris toward cursor
                                float prX = erx * 0.47f;
                                float prY = ery * 0.49f;
                                using (SolidBrush pBr = new SolidBrush(Color.FromArgb(250, 10, 8, 12)))
                                {
                                    g.FillEllipse(pBr, px - prX, py - prY, prX * 2f, prY * 2f);
                                }

                                // Crisp SINGLE primary + subtle secondary moving specular catchlights!
                                float gx1 = px - prX * 0.34f;
                                float gy1 = py - prY * 0.36f;
                                float gr1 = Math.Max(1.0f, erx * 0.24f);
                                float gr2 = Math.Max(0.55f, erx * 0.11f);
                                using (SolidBrush hi = new SolidBrush(Color.FromArgb(252, 255, 255, 255)))
                                using (SolidBrush hi2 = new SolidBrush(Color.FromArgb(140, 218, 240, 255)))
                                {
                                    g.FillEllipse(hi, gx1 - gr1, gy1 - gr1, gr1 * 2f, gr1 * 2f);
                                    g.FillEllipse(hi2, px + prX * 0.30f - gr2, py + prY * 0.32f - gr2, gr2 * 2f, gr2 * 2f);
                                }
                            }
                        }

                        // 2A. Joyful Laughing Squinted Eyes (^  ^) when double/multi-clicked!
                        if (laughBlend > 0.08f)
                        {
                            if (spec.IsSkull)
                            {
                                // Skulls burst with cheerful golden-cyan glowing sockets while laughing!
                                float or = Math.Max(2.2f, erx * (0.48f + giggleWave * 0.16f));
                                using (GraphicsPath op = new GraphicsPath())
                                {
                                    op.AddEllipse(ex - or * 1.4f, ey - or * 1.4f, or * 2.8f, or * 2.8f);
                                    using (PathGradientBrush og = new PathGradientBrush(op))
                                    {
                                        og.CenterColor = Color.FromArgb((int)(245 * laughBlend), 255, 232, 110);
                                        og.SurroundColors = new Color[] { Color.FromArgb(0, 255, 160, 40) };
                                        g.FillPath(og, op);
                                    }
                                }
                            }
                            else
                            {
                                float lCov = Math.Min(1f, laughBlend * 1.35f);
                                int aFill = (int)(255 * lCov);
                                using (LinearGradientBrush lBr = new LinearGradientBrush(
                                    new PointF(ex, ey - cry - 1f), new PointF(ex, ey + cry + 1f),
                                    Color.FromArgb(aFill, lidLight), Color.FromArgb(aFill, lidDark)))
                                {
                                    ColorBlend cb = new ColorBlend(3);
                                    cb.Colors = new Color[] { Color.FromArgb(aFill, lidDark), Color.FromArgb(aFill, lidMid), Color.FromArgb(aFill, lidDark) };
                                    cb.Positions = new float[] { 0f, 0.50f, 1f };
                                    lBr.InterpolationColors = cb;
                                    g.FillPath(lBr, clipPath);
                                }
                                float penW = Math.Max(1.3f, Math.Min(2.8f, erx * 0.21f));
                                float liftY = giggleWave * ery * 0.14f;
                                using (Pen happyPen = new Pen(Color.FromArgb(aFill, lashInk.R, lashInk.G, lashInk.B), penW))
                                {
                                    happyPen.StartCap = LineCap.Round;
                                    happyPen.EndCap = LineCap.Round;
                                    g.DrawBezier(happyPen,
                                        ex - erx * 0.78f, ey + ery * 0.16f - liftY,
                                        ex - erx * 0.28f, ey - ery * 0.44f - liftY,
                                        ex + erx * 0.28f, ey - ery * 0.44f - liftY,
                                        ex + erx * 0.78f, ey + ery * 0.16f - liftY);
                                }
                            }
                        }
                        // 2B. Smooth 3D Upper & Lower Eyelid Closing for Blinking & Sleep!
                        else if (eyeClose > 0.02f && !spec.IsSkull)
                        {
                            float upperH = (ch + 3f) * Math.Min(1f, eyeClose * 0.90f + 0.12f * eyeClose);
                            float lowerH = ch * 0.24f * eyeClose;

                            // Upper lid descending cleanly over entire socket with spherical 3D fur/skin shading
                            using (GraphicsPath uLid = new GraphicsPath())
                            {
                                float lidBot = ey - cry - 1f + upperH;
                                float curveDrop = Math.Min(cry * 0.42f, cry * 0.34f * eyeClose);
                                uLid.AddRectangle(new RectangleF(ex - crx - 2f, ey - cry - 3f, cw + 4f, Math.Max(0f, upperH + 2f - curveDrop)));
                                uLid.AddEllipse(ex - crx - 2f, lidBot - curveDrop * 1.35f, cw + 4f, Math.Max(2f, curveDrop * 2.2f));
                                using (LinearGradientBrush lBr = new LinearGradientBrush(
                                    new PointF(ex, ey - cry - 2f), new PointF(ex, Math.Max(ey - cry + 2f, lidBot + 2f)),
                                    lidLight, lidDark))
                                {
                                    ColorBlend cb = new ColorBlend(3);
                                    cb.Colors = new Color[] { lidDark, lidMid, lidDark };
                                    cb.Positions = new float[] { 0f, 0.50f, 1f };
                                    lBr.InterpolationColors = cb;
                                    g.FillPath(lBr, uLid);
                                }
                            }

                            // Lower lid subtly rising so shut eyelids meet cleanly with zero dark gap!
                            if (lowerH > 0.5f)
                            {
                                using (SolidBrush lowBr = new SolidBrush(ControlPaint.Dark(lidMid, 0.08f)))
                                {
                                    g.FillRectangle(lowBr, ex - crx - 2f, ey + cry - lowerH, cw + 4f, lowerH + 3f);
                                }
                            }

                            // Soft vignette shadow around eye socket rim so closed lids blend seamlessly into fur/skin
                            using (Pen rimShadow = new Pen(Color.FromArgb((int)(95 * eyeClose), lidDark.R, lidDark.G, lidDark.B), Math.Max(1.2f, erx * 0.16f)))
                            {
                                g.DrawPath(rimShadow, clipPath);
                            }

                            // Crisp curved closing-lash seam line (peaceful sleeping smile curve when shut!)
                            float arcY = ey - cry + upperH * 0.85f;
                            float penW = Math.Max(1.1f, Math.Min(2.4f, erx * 0.17f));
                            using (Pen lashPen = new Pen(lashInk, penW))
                            {
                                lashPen.StartCap = LineCap.Round;
                                lashPen.EndCap = LineCap.Round;
                                if (eyeClose >= 0.72f)
                                {
                                    float cyClosed = ey + cry * 0.14f;
                                    g.DrawBezier(lashPen,
                                        ex - crx * 0.74f, cyClosed - cry * 0.10f,
                                        ex - crx * 0.28f, cyClosed + cry * 0.30f,
                                        ex + crx * 0.28f, cyClosed + cry * 0.30f,
                                        ex + crx * 0.74f, cyClosed - cry * 0.10f);
                                }
                                else
                                {
                                    g.DrawBezier(lashPen,
                                        ex - crx * 0.82f, arcY - cry * 0.06f,
                                        ex - crx * 0.28f, arcY + cry * 0.20f,
                                        ex + crx * 0.28f, arcY + cry * 0.20f,
                                        ex + crx * 0.82f, arcY - cry * 0.06f);
                                }
                            }
                        }
                    }
                }
                finally
                {
                    g.Restore(eyeState);
                }
            }
        }

        private static void DrawLaughCheeksAndMouth(Graphics g, RectangleF dst, HeadEyeSpec spec, float laughBlend, float giggleWave)
        {
            float sx = dst.Width / 160f;
            float sy = dst.Height / 160f;

            // 1. Soft warm rosy giggle blush under both eyes!
            float[] exs = new float[] { spec.LX, spec.RX };
            float[] eys = new float[] { spec.LY, spec.RY };
            for (int i = 0; i < 2; i++)
            {
                float bx = dst.X + exs[i] * sx + (i == 0 ? -spec.ERX * 0.25f : spec.ERX * 0.25f) * sx;
                float by = dst.Y + (eys[i] + spec.ERY * 1.38f) * sy;
                float brx = Math.Max(3f, spec.ERX * 0.95f * sx);
                float bry = Math.Max(2f, spec.ERY * 0.56f * sy);
                using (GraphicsPath bp = new GraphicsPath())
                {
                    bp.AddEllipse(bx - brx, by - bry, brx * 2f, bry * 2f);
                    using (PathGradientBrush bBr = new PathGradientBrush(bp))
                    {
                        bBr.CenterColor = Color.FromArgb((int)(115 * laughBlend), 255, 92, 128);
                        bBr.SurroundColors = new Color[] { Color.FromArgb(0, 255, 92, 128) };
                        g.FillPath(bBr, bp);
                    }
                }
            }

            // 2. Animated Open Laughing Mouth for Custom Human Faces (when MouthW > 2)!
            if (spec.MouthW > 2f)
            {
                float mx = dst.X + spec.MouthX * sx;
                float my = dst.Y + spec.MouthY * sy;
                float mw = spec.MouthW * sx * (0.92f + 0.14f * giggleWave);
                float mh = Math.Max(3.5f, mw * (0.36f + 0.28f * giggleWave) * laughBlend);

                using (GraphicsPath mp = new GraphicsPath())
                {
                    mp.AddBezier(
                        mx - mw * 0.50f, my - mh * 0.15f,
                        mx - mw * 0.20f, my - mh * 0.30f,
                        mx + mw * 0.20f, my - mh * 0.30f,
                        mx + mw * 0.50f, my - mh * 0.15f);
                    mp.AddBezier(
                        mx + mw * 0.50f, my - mh * 0.15f,
                        mx + mw * 0.42f, my + mh * 0.95f,
                        mx - mw * 0.42f, my + mh * 0.95f,
                        mx - mw * 0.50f, my - mh * 0.15f);
                    mp.CloseFigure();

                    int alpha = (int)(235 * Math.Min(1f, laughBlend * 1.3f));
                    using (SolidBrush darkMouth = new SolidBrush(Color.FromArgb(alpha, 96, 22, 34)))
                    using (SolidBrush tongue = new SolidBrush(Color.FromArgb(alpha, 232, 92, 114)))
                    using (SolidBrush teeth = new SolidBrush(Color.FromArgb(alpha, 252, 250, 248)))
                    using (Pen rim = new Pen(Color.FromArgb(alpha, 155, 58, 68), Math.Max(1.0f, sx * 1.4f)))
                    {
                        g.FillPath(darkMouth, mp);
                        GraphicsState ms = g.Save();
                        try
                        {
                            g.SetClip(mp, CombineMode.Intersect);
                            g.FillEllipse(tongue, mx - mw * 0.32f, my + mh * 0.26f, mw * 0.64f, mh * 0.72f);
                            g.FillRectangle(teeth, mx - mw * 0.46f, my - mh * 0.34f, mw * 0.92f, mh * 0.34f);
                        }
                        finally { g.Restore(ms); }
                        g.DrawPath(rim, mp);
                    }
                }
            }
        }

        private static void DrawLaughBubbles(Graphics g, float centerX, float topY, float spreadX, float unit, float phase, float laughBlend, float intensity)
        {
            string[] tokens = L10n.IsEn
                ? new string[] { "Ha!", "Haha!", "★" }
                : new string[] { "ههه", "هاها", "✦" };
            int count = intensity > 1.15f ? 3 : 2;
            float[] sideMult = new float[] { 0.85f, -0.95f, 0.25f };
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                if (!L10n.IsEn) sf.FormatFlags = StringFormatFlags.DirectionRightToLeft;
                for (int i = 0; i < count; i++)
                {
                    float cyc = (float)((phase * 0.62 + i * 0.34) % 1.0);
                    float alphaF = (float)Math.Sin(cyc * Math.PI) * laughBlend;
                    int a = (int)Math.Max(0, Math.Min(255, alphaF * 248));
                    if (a < 14) continue;

                    float bx = centerX + sideMult[i] * spreadX + (float)Math.Sin(cyc * Math.PI * 2.0 + i) * 3.0f * unit;
                    float by = topY - cyc * 14f * unit;
                    float fs = Math.Max(6.0f, (7.4f + (i == 1 ? 1.0f : 0f)) * unit);

                    using (Font f = new Font("Segoe UI", fs, FontStyle.Bold))
                    using (SolidBrush sh = new SolidBrush(Color.FromArgb((int)(a * 0.65), 14, 18, 32)))
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(a, 255, 224, 92)))
                    {
                        g.DrawString(tokens[i], f, sh, bx + 1f, by + 1f, sf);
                        g.DrawString(tokens[i], f, br, bx, by, sf);
                    }
                }
            }
        }

        private static void DrawSnakeForkedTongue(Graphics g, RectangleF dst, float progress)
        {
            // Fast shoot out (0..0.14), double serpent flick (0.14..0.82), smooth retract (0.82..1.0)
            float ext;
            if (progress < 0.14f) ext = progress / 0.14f;
            else if (progress < 0.82f) ext = 1f - 0.08f * (float)Math.Abs(Math.Sin((progress - 0.14f) * 14.0));
            else ext = Math.Max(0f, 1f - (progress - 0.82f) / 0.18f);

            float flick = (progress > 0.12f && progress < 0.86f)
                ? (float)Math.Sin((progress - 0.12f) * 28.0)
                : 0f;

            // Exact mouth seam of snake.png (0.50, 0.555)
            float mx = dst.X + dst.Width * 0.50f;
            float my = dst.Y + dst.Height * 0.555f;
            float len = dst.Height * 0.36f * ext;
            if (len < 1.5f) return;

            float tipX = mx + flick * dst.Width * 0.065f * ext;
            float tipY = my + len;
            float midX = mx + flick * dst.Width * 0.024f * ext;
            float midY = my + len * 0.52f;
            float halfW = Math.Max(1.4f, dst.Width * 0.028f);
            float forkLen = dst.Height * 0.088f * ext;
            float forkSpread = dst.Width * 0.048f * ext;

            using (GraphicsPath tp = new GraphicsPath())
            {
                tp.AddBezier(mx - halfW, my, midX - halfW * 0.9f, midY, tipX - halfW * 0.7f, tipY - forkLen * 0.6f, tipX - forkSpread, tipY + forkLen);
                tp.AddLine(tipX - forkSpread, tipY + forkLen, tipX, tipY + forkLen * 0.18f);
                tp.AddLine(tipX, tipY + forkLen * 0.18f, tipX + forkSpread, tipY + forkLen);
                tp.AddBezier(tipX + forkSpread, tipY + forkLen, tipX + halfW * 0.7f, tipY - forkLen * 0.6f, midX + halfW * 0.9f, midY, mx + halfW, my);
                tp.CloseFigure();

                using (SolidBrush fill = new SolidBrush(Color.FromArgb(245, 224, 34, 62)))
                using (Pen edge = new Pen(Color.FromArgb(235, 118, 12, 26), Math.Max(0.9f, dst.Width * 0.011f)))
                using (Pen sheen = new Pen(Color.FromArgb(190, 255, 148, 168), Math.Max(0.6f, dst.Width * 0.008f)))
                {
                    edge.LineJoin = LineJoin.Round;
                    g.FillPath(fill, tp);
                    g.DrawPath(edge, tp);
                    g.DrawBezier(sheen, mx, my + 1f, midX, midY, tipX, tipY - 1f, tipX, tipY + 1f);
                }
            }
        }

        public static void DrawSleepZzz(Graphics g, float startX, float startY, float unit, float phase, float sleepBlend)
        {
            string[] letters = new string[] { "z", "z", "Z" };
            float[] baseSizes = new float[] { 7.5f, 9.8f, 12.6f };
            for (int i = 0; i < 3; i++)
            {
                float cyc = (float)((phase * 0.28 + i * 0.333) % 1.0);
                float alphaF = (float)Math.Sin(cyc * Math.PI) * sleepBlend;
                int a = (int)Math.Max(0, Math.Min(255, alphaF * 240));
                if (a < 10) continue;

                float zx = startX + (float)Math.Sin(cyc * Math.PI * 2.0) * 3.5f * unit + cyc * 14f * unit;
                float zy = startY - cyc * 24f * unit;
                float fs = Math.Max(5f, baseSizes[i] * unit);

                using (Font f = new Font("Segoe UI", fs, FontStyle.Bold))
                using (SolidBrush sh = new SolidBrush(Color.FromArgb((int)(a * 0.55), 14, 18, 32)))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(a, 148, 214, 255)))
                {
                    g.DrawString(letters[i], f, sh, zx + 1f, zy + 1f);
                    g.DrawString(letters[i], f, br, zx, zy);
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    // Native Zero-Dependency Human Face Photo Cutout & Skin-Tone Processor
    // -----------------------------------------------------------------------

    public static class FaceImageProcessor
    {
        public const int ModeKeepTransparent = 0;
        public const int ModeAutoRemoveBg = 1;
        public const int ModeSoftOval = 2;

        public static bool HasTransparentEdges(Bitmap src)
        {
            if (src == null || src.Width < 4 || src.Height < 4) return false;
            int w = src.Width;
            int h = src.Height;
            int stepX = Math.Max(1, w / 32);
            int stepY = Math.Max(1, h / 32);
            int total = 0;
            int transp = 0;
            for (int x = 0; x < w; x += stepX)
            {
                if (src.GetPixel(x, 0).A < 235) transp++;
                if (src.GetPixel(x, h - 1).A < 235) transp++;
                total += 2;
            }
            for (int y = 0; y < h; y += stepY)
            {
                if (src.GetPixel(0, y).A < 235) transp++;
                if (src.GetPixel(w - 1, y).A < 235) transp++;
                total += 2;
            }
            return total > 0 && ((double)transp / total) >= 0.16;
        }

        public static Bitmap ProcessFaceBitmap(Bitmap raw, int mode, int bgTolerance)
        {
            if (raw == null) return null;

            // 1. Scale working copy to <= 420px for fast, high-quality cutout processing
            int maxDim = 420;
            int rw = raw.Width;
            int rh = raw.Height;
            double scale = 1.0;
            if (rw > maxDim || rh > maxDim) scale = (double)maxDim / Math.Max(rw, rh);
            int ww = Math.Max(24, (int)Math.Round(rw * scale));
            int wh = Math.Max(24, (int)Math.Round(rh * scale));

            Bitmap work = new Bitmap(ww, wh, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(work))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(raw, 0, 0, ww, wh);
            }

            try
            {
                if (mode == ModeAutoRemoveBg)
                {
                    RemoveBackgroundFloodFill(work, Math.Max(12, Math.Min(110, bgTolerance)));
                }
                else if (mode == ModeSoftOval)
                {
                    Bitmap oval = ApplySoftOvalPortrait(work);
                    work.Dispose();
                    work = oval;
                }

                return TrimAndCenterToSquare(work, 200, 12);
            }
            finally
            {
                if (work != null) work.Dispose();
            }
        }

        private static void RemoveBackgroundFloodFill(Bitmap bmp, int tol)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData bd = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte[] px = new byte[Math.Abs(bd.Stride) * h];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);
            int stride = bd.Stride;

            // Sample top & upper-side border pixels to estimate backdrop color cleanly (ignoring shoulders at bottom)
            long sumR = 0, sumG = 0, sumB = 0;
            int cnt = 0;
            int sideMaxY = Math.Max(2, (int)(h * 0.62));
            for (int x = 0; x < w; x += Math.Max(1, w / 40))
            {
                int idx = x * 4;
                if (px[idx + 3] > 200) { sumB += px[idx]; sumG += px[idx + 1]; sumR += px[idx + 2]; cnt++; }
            }
            for (int y = 0; y < sideMaxY; y += Math.Max(1, sideMaxY / 28))
            {
                int iL = y * stride;
                if (px[iL + 3] > 200) { sumB += px[iL]; sumG += px[iL + 1]; sumR += px[iL + 2]; cnt++; }
                int iR = y * stride + (w - 1) * 4;
                if (px[iR + 3] > 200) { sumB += px[iR]; sumG += px[iR + 1]; sumR += px[iR + 2]; cnt++; }
            }
            if (cnt == 0)
            {
                bmp.UnlockBits(bd);
                return;
            }
            int bgR = (int)(sumR / cnt);
            int bgG = (int)(sumG / cnt);
            int bgB = (int)(sumB / cnt);

            bool[] visited = new bool[w * h];
            bool[] isBg = new bool[w * h];
            Queue<int> q = new Queue<int>();
            double tolSq = (double)tol * tol * 3.0;
            double softSq = tolSq * 1.48;
            double stepSq = (double)tol * tol * 0.52;

            Action<int, int> trySeed = delegate(int sx, int sy)
            {
                int p = sy * w + sx;
                if (visited[p]) return;
                int off = sy * stride + sx * 4;
                if (px[off + 3] < 40)
                {
                    visited[p] = true; isBg[p] = true; q.Enqueue(p);
                    return;
                }
                int db = px[off] - bgB;
                int dg = px[off + 1] - bgG;
                int dr = px[off + 2] - bgR;
                if ((double)(dr * dr + dg * dg + db * db) <= softSq)
                {
                    visited[p] = true; isBg[p] = true; q.Enqueue(p);
                }
            };

            for (int x = 0; x < w; x++) { trySeed(x, 0); trySeed(x, h - 1); }
            for (int y = 0; y < h; y++) { trySeed(0, y); trySeed(w - 1, y); }

            int[] dx = new int[] { -1, 1, 0, 0 };
            int[] dy = new int[] { 0, 0, -1, 1 };

            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                int cx = cur % w;
                int cy = cur / w;
                int cOff = cy * stride + cx * 4;
                int cB = px[cOff], cG = px[cOff + 1], cR = px[cOff + 2];

                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    int np = ny * w + nx;
                    if (visited[np]) continue;
                    int nOff = ny * stride + nx * 4;
                    if (px[nOff + 3] < 35)
                    {
                        visited[np] = true; isBg[np] = true; q.Enqueue(np);
                        continue;
                    }
                    int db = px[nOff] - bgB;
                    int dg = px[nOff + 1] - bgG;
                    int dr = px[nOff + 2] - bgR;
                    double dBg = (double)(dr * dr + dg * dg + db * db);
                    if (dBg <= tolSq)
                    {
                        visited[np] = true; isBg[np] = true; q.Enqueue(np);
                    }
                    else if (dBg <= softSq)
                    {
                        int lb = px[nOff] - cB;
                        int lg = px[nOff + 1] - cG;
                        int lr = px[nOff + 2] - cR;
                        if ((double)(lr * lr + lg * lg + lb * lb) <= stepSq)
                        {
                            visited[np] = true; isBg[np] = true; q.Enqueue(np);
                        }
                    }
                }
            }

            // Apply transparent alpha + 2px smooth anti-aliased edge feathering!
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int p = y * w + x;
                    int off = y * stride + x * 4;
                    if (isBg[p])
                    {
                        px[off + 3] = 0;
                    }
                    else
                    {
                        int bgNeighbors = 0;
                        if (x > 0 && isBg[p - 1]) bgNeighbors++;
                        if (x < w - 1 && isBg[p + 1]) bgNeighbors++;
                        if (y > 0 && isBg[p - w]) bgNeighbors++;
                        if (y < h - 1 && isBg[p + w]) bgNeighbors++;
                        if (bgNeighbors > 0)
                        {
                            float keep = bgNeighbors >= 3 ? 0.25f : (bgNeighbors == 2 ? 0.52f : 0.78f);
                            px[off + 3] = (byte)(px[off + 3] * keep);
                        }
                    }
                }
            }

            Marshal.Copy(px, 0, bd.Scan0, px.Length);
            bmp.UnlockBits(bd);
        }

        private static Bitmap ApplySoftOvalPortrait(Bitmap src)
        {
            int side = Math.Min(src.Width, src.Height);
            int cropX = (src.Width - side) / 2;
            int cropY = (int)((src.Height - side) * 0.24);
            Bitmap sq = new Bitmap(side, side, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(sq))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, new Rectangle(0, 0, side, side), new Rectangle(cropX, cropY, side, side), GraphicsUnit.Pixel);
            }

            Rectangle rect = new Rectangle(0, 0, side, side);
            BitmapData bd = sq.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte[] px = new byte[Math.Abs(bd.Stride) * side];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);
            int stride = bd.Stride;

            double cx = side * 0.50;
            double cy = side * 0.49;
            double rx = side * 0.41;
            double ry = side * 0.47;

            for (int y = 0; y < side; y++)
            {
                double ny = (y - cy) / ry;
                for (int x = 0; x < side; x++)
                {
                    double nx = (x - cx) / rx;
                    double d = Math.Sqrt(nx * nx + ny * ny);
                    int off = y * stride + x * 4;
                    if (d >= 1.0)
                    {
                        px[off + 3] = 0;
                    }
                    else if (d > 0.85)
                    {
                        double t = (1.0 - d) / 0.15;
                        double smooth = t * t * (3.0 - 2.0 * t);
                        px[off + 3] = (byte)(px[off + 3] * smooth);
                    }
                }
            }

            Marshal.Copy(px, 0, bd.Scan0, px.Length);
            sq.UnlockBits(bd);
            return sq;
        }

        private static Bitmap TrimAndCenterToSquare(Bitmap src, int outSize, int pad)
        {
            int w = src.Width;
            int h = src.Height;
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData bd = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] px = new byte[Math.Abs(bd.Stride) * h];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);
            int stride = bd.Stride;
            src.UnlockBits(bd);

            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int x = 0; x < w; x++)
                {
                    if (px[row + x * 4 + 3] > 24)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = 0; minY = 0; maxX = w - 1; maxY = h - 1;
            }

            int cw = maxX - minX + 1;
            int ch = maxY - minY + 1;
            int avail = outSize - pad * 2;
            double scale = Math.Min((double)avail / cw, (double)avail / ch);
            int dw = Math.Max(4, (int)Math.Round(cw * scale));
            int dh = Math.Max(4, (int)Math.Round(ch * scale));
            int dx = (outSize - dw) / 2;
            int dy = (outSize - dh) / 2;

            Bitmap dest = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(dest))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(dx, dy, dw, dh), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
            }
            return dest;
        }

        public static Color SampleEyelidSkinColor(Bitmap face200, float lx, float ly, float rx, float ry, float ery)
        {
            if (face200 == null) return Color.FromArgb(214, 168, 138);
            int w = face200.Width;
            int h = face200.Height;
            long sr = 0, sg = 0, sb = 0;
            int cnt = 0;
            float[] xs = new float[] { lx, rx };
            float[] ys = new float[] { ly - ery * 1.15f, ry - ery * 1.15f };
            for (int e = 0; e < 2; e++)
            {
                int cx = (int)Math.Round(xs[e] * w / 160.0);
                int cy = (int)Math.Round(ys[e] * h / 160.0);
                for (int dy = -3; dy <= 3; dy++)
                {
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int px = cx + dx;
                        int py = cy + dy;
                        if (px < 0 || px >= w || py < 0 || py >= h) continue;
                        Color c = face200.GetPixel(px, py);
                        if (c.A > 200)
                        {
                            sr += c.R; sg += c.G; sb += c.B; cnt++;
                        }
                    }
                }
            }
            if (cnt == 0) return Color.FromArgb(214, 168, 138);
            return Color.FromArgb(255, (int)(sr / cnt), (int)(sg / cnt), (int)(sb / cnt));
        }
    }

    // -----------------------------------------------------------------------
    // Interactive Custom Human Face Calibration & Live Test Dialog (AR/EN)
    // -----------------------------------------------------------------------

    public class FaceEditorDialog : Form
    {
        private static readonly Color DlgBg = Color.FromArgb(20, 22, 30);
        private static readonly Color DlgCard = Color.FromArgb(28, 30, 42);
        private static readonly Color DlgBorder = Color.FromArgb(62, 66, 86);
        private static readonly Color DlgText = Color.FromArgb(246, 248, 252);
        private static readonly Color DlgMuted = Color.FromArgb(156, 162, 180);
        private static readonly Color DlgAccent = Color.FromArgb(10, 132, 255);
        private static readonly Color DlgSuccess = Color.FromArgb(48, 209, 88);
        private static readonly Color DlgGold = Color.FromArgb(245, 158, 11);

        private Bitmap _rawBitmap;
        private Bitmap _processedBitmap;
        private CustomFaceProfile _profile;
        private int _cutoutMode = FaceImageProcessor.ModeKeepTransparent;
        private int _bgTolerance = 44;
        private bool _userPickedLidColor;

        private SmoothPanel _canvas;
        private TextBox _nameBox;
        private Label _photoStatusLbl;
        private Label _tolValLbl;
        private Label _erxValLbl;
        private Label _eryValLbl;
        private Label _mouthValLbl;
        private SmoothPanel _lidSwatch;
        private PillButton _modeKeepBtn;
        private PillButton _modeAutoBtn;
        private PillButton _modeOvalBtn;
        private PillButton _saveBtn;

        private int _dragTarget; // 0=none, 1=LeftEye, 2=RightEye, 3=Mouth
        private int _testMode;   // 0=Calibrate, 1=Blink, 2=Sleep, 3=Shake, 4=Laugh
        private float _testPhase;
        private long _testStartTicks;
        private float _previewLookX;
        private float _previewLookY;
        private System.Windows.Forms.Timer _animTimer;

        public CustomFaceProfile ResultProfile { get; private set; }
        public Bitmap ResultBitmap { get; private set; }

        public FaceEditorDialog(CustomFaceProfile existingProfile, Bitmap existingBitmap)
        {
            Text = L10n.T("👤 استوديو إضافة وتخصيص وجه بشري — EyeDock", "👤 Human Face Creator & Calibrator — EyeDock");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = DlgBg;
            ForeColor = DlgText;
            RightToLeft = L10n.Rtl;
            ClientSize = new Size(556, 444);
            Font = new Font("Segoe UI", 8.8f);

            if (existingProfile != null)
            {
                _profile = existingProfile.Clone();
                _userPickedLidColor = true;
            }
            else
            {
                _profile = new CustomFaceProfile();
                _profile.Id = "face_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                _profile.Name = L10n.T("وجهي", "My Face");
            }

            if (existingBitmap != null)
            {
                _rawBitmap = new Bitmap(existingBitmap);
                _processedBitmap = new Bitmap(existingBitmap);
                _cutoutMode = FaceImageProcessor.ModeKeepTransparent;
            }

            BuildDialogUi();

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 20;
            _animTimer.Tick += OnPreviewAnimTick;
            _animTimer.Start();
        }

        private void BuildDialogUi()
        {
            // Left: 264x264 Interactive Calibration & Live Preview Canvas
            _canvas = new SmoothPanel();
            _canvas.Location = new Point(14, 14);
            _canvas.Size = new Size(264, 264);
            _canvas.BackColor = Color.FromArgb(14, 16, 24);
            _canvas.Cursor = Cursors.Cross;
            _canvas.Paint += OnCanvasPaint;
            _canvas.MouseDown += OnCanvasMouseDown;
            _canvas.MouseMove += OnCanvasMouseMove;
            _canvas.MouseUp += delegate { _dragTarget = 0; };
            Controls.Add(_canvas);

            // Live Animation Test Buttons right below canvas
            FlowLayoutPanel testRow = new FlowLayoutPanel();
            testRow.Location = new Point(14, 286);
            testRow.Size = new Size(264, 34);
            testRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            testRow.WrapContents = false;
            testRow.BackColor = Color.Transparent;

            AddTestBtn(testRow, L10n.T("👁 رمش", "👁 Blink"), 1, DlgAccent);
            AddTestBtn(testRow, L10n.T("💤 نوم", "💤 Sleep"), 2, Color.FromArgb(148, 163, 255));
            AddTestBtn(testRow, L10n.T("↔ هز", "↔ Shake"), 3, DlgGold);
            AddTestBtn(testRow, L10n.T("😂 ضحك", "😂 Laugh"), 4, DlgSuccess);
            Controls.Add(testRow);

            Label legend = new Label();
            legend.Location = new Point(14, 324);
            legend.Size = new Size(264, 54);
            legend.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
            legend.ForeColor = DlgMuted;
            legend.RightToLeft = L10n.Rtl;
            legend.Text = L10n.T(
                "🟢 العين اليسرى   🔵 العين اليمنى   🔴 الفم\r\nاسحب الدوائر فوق صورتك لضبط مكان العيون والفم بدقة، ثم جرّب الرمش والنوم والضحك!",
                "🟢 Left Eye   🔵 Right Eye   🔴 Mouth\r\nDrag the dots onto your eyes & mouth, then test Blink, Sleep, Shake & Laugh live!");
            Controls.Add(legend);

            Label tipLbl = new Label();
            tipLbl.Location = new Point(14, 382);
            tipLbl.Size = new Size(264, 48);
            tipLbl.Font = new Font("Segoe UI", 7.8f, FontStyle.Italic);
            tipLbl.ForeColor = Color.FromArgb(120, 210, 240);
            tipLbl.RightToLeft = L10n.Rtl;
            tipLbl.Text = L10n.T(
                "💡 يقبل صوراً مقصوصة الحواف جاهزة (PNG شفاف) أو أي صورة عادية مع قص تلقائي أو بيضاوي ناعم!",
                "💡 Accepts ready transparent PNG cutouts OR normal photos with Auto BG Removal or Soft Oval!");
            Controls.Add(tipLbl);

            // Right Controls Column (x=292..542)
            int rx = 292;
            int rw = 248;

            PillButton pickBtn = new PillButton();
            pickBtn.Location = new Point(rx, 14);
            pickBtn.Size = new Size(rw, 32);
            pickBtn.Text = L10n.T("📂 اختيار صورة وجهك (PNG / JPG)...", "📂 Choose Your Photo (PNG / JPG)...");
            pickBtn.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            pickBtn.FillColor = Color.FromArgb(20, 56, 98);
            pickBtn.BorderColor = DlgAccent;
            pickBtn.TextColor = Color.White;
            pickBtn.Click += OnChoosePhotoClick;
            Controls.Add(pickBtn);

            _photoStatusLbl = new Label();
            _photoStatusLbl.Location = new Point(rx, 50);
            _photoStatusLbl.Size = new Size(rw, 20);
            _photoStatusLbl.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            _photoStatusLbl.ForeColor = _processedBitmap != null ? DlgSuccess : DlgGold;
            _photoStatusLbl.RightToLeft = L10n.Rtl;
            _photoStatusLbl.Text = _processedBitmap != null
                ? L10n.T("✓ الصورة جاهزة — اسحب النقاط للمعايرة", "✓ Photo loaded — drag dots to calibrate")
                : L10n.T("اختر صورة أولاً لتبدأ المعايرة الحية", "Choose a photo first to start live calibration");
            Controls.Add(_photoStatusLbl);

            // Name Field
            Label nameLbl = new Label();
            nameLbl.Location = new Point(rx, 76);
            nameLbl.Size = new Size(rw, 18);
            nameLbl.Font = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            nameLbl.ForeColor = DlgMuted;
            nameLbl.Text = L10n.T("الاسم:", "Display Name:");
            Controls.Add(nameLbl);

            _nameBox = new TextBox();
            _nameBox.Location = new Point(rx, 96);
            _nameBox.Size = new Size(rw, 24);
            _nameBox.BackColor = DlgCard;
            _nameBox.ForeColor = DlgText;
            _nameBox.BorderStyle = BorderStyle.FixedSingle;
            _nameBox.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            _nameBox.Text = _profile.Name ?? L10n.T("وجهي", "My Face");
            Controls.Add(_nameBox);

            // Cutout Mode Row
            Label cutLbl = new Label();
            cutLbl.Location = new Point(rx, 126);
            cutLbl.Size = new Size(rw, 18);
            cutLbl.Font = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            cutLbl.ForeColor = DlgMuted;
            cutLbl.Text = L10n.T("✂️ معالجة الحواف والخلفية:", "✂️ Edge & Background Cutout:");
            Controls.Add(cutLbl);

            _modeKeepBtn = CreateSmallPill(L10n.T("جاهزة", "Keep PNG"), new Point(rx, 148), new Size(78, 26));
            _modeAutoBtn = CreateSmallPill(L10n.T("قص خلفية", "Auto Cut"), new Point(rx + 84, 148), new Size(80, 26));
            _modeOvalBtn = CreateSmallPill(L10n.T("بيضاوي", "Soft Oval"), new Point(rx + 170, 148), new Size(78, 26));
            _modeKeepBtn.Click += delegate { SetCutoutMode(FaceImageProcessor.ModeKeepTransparent); };
            _modeAutoBtn.Click += delegate { SetCutoutMode(FaceImageProcessor.ModeAutoRemoveBg); };
            _modeOvalBtn.Click += delegate { SetCutoutMode(FaceImageProcessor.ModeSoftOval); };
            Controls.Add(_modeKeepBtn);
            Controls.Add(_modeAutoBtn);
            Controls.Add(_modeOvalBtn);

            // Tolerance + Eye/Mouth Size steppers
            _tolValLbl = AddStepperRow(rx, 182, rw, L10n.T("حساسية قص الخلفية:", "Cutout Sensitivity:"),
                delegate { _bgTolerance = Math.Max(14, _bgTolerance - 6); RefreshCutout(); },
                delegate { _bgTolerance = Math.Min(104, _bgTolerance + 6); RefreshCutout(); });

            _erxValLbl = AddStepperRow(rx, 214, rw, L10n.T("عرض العين:", "Eye Width:"),
                delegate { _profile.ERX = Math.Max(5f, _profile.ERX - 0.8f); UpdateStepperLabels(); _canvas.Invalidate(); },
                delegate { _profile.ERX = Math.Min(26f, _profile.ERX + 0.8f); UpdateStepperLabels(); _canvas.Invalidate(); });

            _eryValLbl = AddStepperRow(rx, 246, rw, L10n.T("ارتفاع العين:", "Eye Height:"),
                delegate { _profile.ERY = Math.Max(4f, _profile.ERY - 0.8f); UpdateStepperLabels(); _canvas.Invalidate(); },
                delegate { _profile.ERY = Math.Min(24f, _profile.ERY + 0.8f); UpdateStepperLabels(); _canvas.Invalidate(); });

            _mouthValLbl = AddStepperRow(rx, 278, rw, L10n.T("عرض فم الضحك:", "Laugh Mouth Width:"),
                delegate { _profile.MouthW = Math.Max(0f, _profile.MouthW - 3f); UpdateStepperLabels(); _canvas.Invalidate(); },
                delegate { _profile.MouthW = Math.Min(56f, _profile.MouthW + 3f); UpdateStepperLabels(); _canvas.Invalidate(); });

            // Eyelid Skin Tone Row
            Label skinLbl = new Label();
            skinLbl.Location = new Point(rx, 314);
            skinLbl.Size = new Size(rw, 18);
            skinLbl.Font = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            skinLbl.ForeColor = DlgMuted;
            skinLbl.Text = L10n.T("🎨 لون الجفن (للرمش والنوم):", "🎨 Eyelid Skin Color (Blink & Sleep):");
            Controls.Add(skinLbl);

            _lidSwatch = new SmoothPanel();
            _lidSwatch.Location = new Point(rx, 336);
            _lidSwatch.Size = new Size(34, 26);
            _lidSwatch.BackColor = Color.Transparent;
            _lidSwatch.Paint += delegate(object s, PaintEventArgs e)
            {
                Color c = Color.FromArgb(255, _profile.LidR, _profile.LidG, _profile.LidB);
                GraphicsHelper.FillAndStrokeRounded(e.Graphics, 1f, 1f, 32f, 24f, 7f, c, Color.White, 1.4f);
            };
            Controls.Add(_lidSwatch);

            PillButton autoSkinBtn = CreateSmallPill(L10n.T("تلقائي من البشرة", "Auto Skin"), new Point(rx + 42, 336), new Size(116, 26));
            autoSkinBtn.Click += delegate
            {
                _userPickedLidColor = false;
                AutoSampleSkinTone();
                _lidSwatch.Invalidate();
                _canvas.Invalidate();
            };
            Controls.Add(autoSkinBtn);

            PillButton pickSkinBtn = CreateSmallPill(L10n.T("لون...", "Pick..."), new Point(rx + 164, 336), new Size(84, 26));
            pickSkinBtn.Click += delegate
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.FullOpen = true;
                    cd.Color = Color.FromArgb(255, _profile.LidR, _profile.LidG, _profile.LidB);
                    if (cd.ShowDialog(this) == DialogResult.OK)
                    {
                        _userPickedLidColor = true;
                        _profile.LidR = cd.Color.R;
                        _profile.LidG = cd.Color.G;
                        _profile.LidB = cd.Color.B;
                        _lidSwatch.Invalidate();
                        _canvas.Invalidate();
                    }
                }
            };
            Controls.Add(pickSkinBtn);

            // Save & Cancel Buttons
            _saveBtn = new PillButton();
            _saveBtn.Location = new Point(rx, 388);
            _saveBtn.Size = new Size(156, 36);
            _saveBtn.Text = L10n.T("💾 حفظ واستخدام الوجه", "💾 Save & Use Face");
            _saveBtn.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            _saveBtn.FillColor = Color.FromArgb(24, 62, 38);
            _saveBtn.BorderColor = DlgSuccess;
            _saveBtn.TextColor = Color.White;
            _saveBtn.Click += OnSaveClick;
            Controls.Add(_saveBtn);

            PillButton cancelBtn = new PillButton();
            cancelBtn.Location = new Point(rx + 164, 388);
            cancelBtn.Size = new Size(84, 36);
            cancelBtn.Text = L10n.T("إلغاء", "Cancel");
            cancelBtn.Font = new Font("Segoe UI", 8.6f, FontStyle.Bold);
            cancelBtn.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancelBtn);

            RefreshCutoutButtons();
            UpdateStepperLabels();
        }

        private void AddTestBtn(FlowLayoutPanel row, string text, int mode, Color accent)
        {
            PillButton b = new PillButton();
            b.Text = text;
            b.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            b.Size = new Size(61, 27);
            b.Margin = new Padding(2, 2, 2, 2);
            b.CornerRadius = 9;
            b.BorderColor = Color.FromArgb(130, accent);
            b.Click += delegate
            {
                if (_processedBitmap == null) return;
                _testMode = (_testMode == mode && mode == 2) ? 0 : mode;
                _testStartTicks = DateTime.UtcNow.Ticks;
                _canvas.Invalidate();
            };
            row.Controls.Add(b);
        }

        private PillButton CreateSmallPill(string text, Point loc, Size sz)
        {
            PillButton b = new PillButton();
            b.Text = text;
            b.Location = loc;
            b.Size = sz;
            b.Font = new Font("Segoe UI", 7.9f, FontStyle.Bold);
            b.CornerRadius = 9;
            return b;
        }

        private Label AddStepperRow(int x, int y, int w, string title, Action onMinus, Action onPlus)
        {
            Label lbl = new Label();
            lbl.Location = new Point(x, y + 4);
            lbl.Size = new Size(134, 20);
            lbl.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
            lbl.ForeColor = DlgMuted;
            lbl.Text = title;
            Controls.Add(lbl);

            PillButton minus = CreateSmallPill("−", new Point(x + 138, y), new Size(30, 25));
            minus.Click += delegate { onMinus(); };
            Controls.Add(minus);

            Label val = new Label();
            val.Location = new Point(x + 170, y + 3);
            val.Size = new Size(44, 20);
            val.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            val.ForeColor = Color.FromArgb(120, 220, 255);
            val.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(val);

            PillButton plus = CreateSmallPill("+", new Point(x + 216, y), new Size(30, 25));
            plus.Click += delegate { onPlus(); };
            Controls.Add(plus);

            return val;
        }

        private void UpdateStepperLabels()
        {
            if (_tolValLbl != null) _tolValLbl.Text = _bgTolerance.ToString();
            if (_erxValLbl != null) _erxValLbl.Text = _profile.ERX.ToString("0.0");
            if (_eryValLbl != null) _eryValLbl.Text = _profile.ERY.ToString("0.0");
            if (_mouthValLbl != null) _mouthValLbl.Text = _profile.MouthW <= 1f ? L10n.T("إخفاء", "Off") : _profile.MouthW.ToString("0");
        }

        private void RefreshCutoutButtons()
        {
            PillButton[] btns = new PillButton[] { _modeKeepBtn, _modeAutoBtn, _modeOvalBtn };
            int[] modes = new int[] { FaceImageProcessor.ModeKeepTransparent, FaceImageProcessor.ModeAutoRemoveBg, FaceImageProcessor.ModeSoftOval };
            for (int i = 0; i < btns.Length; i++)
            {
                if (btns[i] == null) continue;
                bool act = _cutoutMode == modes[i];
                btns[i].FillColor = act ? Color.FromArgb(24, 54, 90) : Color.FromArgb(34, 34, 44);
                btns[i].BorderColor = act ? DlgAccent : DlgBorder;
                btns[i].TextColor = act ? Color.White : DlgMuted;
                btns[i].Invalidate();
            }
        }

        private void SetCutoutMode(int mode)
        {
            _cutoutMode = mode;
            RefreshCutoutButtons();
            RefreshCutout();
        }

        private void OnChoosePhotoClick(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = L10n.T("اختر صورة وجهك (PNG مقصوصة الحواف أو JPG/PNG عادية)", "Select your face photo (transparent PNG or normal JPG/PNG)");
                ofd.Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    byte[] rawBytes = File.ReadAllBytes(ofd.FileName);
                    Bitmap loaded;
                    using (MemoryStream ms = new MemoryStream(rawBytes))
                    using (Image tmp = Image.FromStream(ms))
                    {
                        loaded = new Bitmap(tmp);
                    }

                    if (_rawBitmap != null) _rawBitmap.Dispose();
                    _rawBitmap = loaded;

                    bool alreadyCut = FaceImageProcessor.HasTransparentEdges(_rawBitmap);
                    _cutoutMode = alreadyCut ? FaceImageProcessor.ModeKeepTransparent : FaceImageProcessor.ModeSoftOval;
                    _photoStatusLbl.ForeColor = DlgSuccess;
                    _photoStatusLbl.Text = alreadyCut
                        ? L10n.T("✓ تم اكتشاف صورة مقصوصة الحواف جاهزة!", "✓ Ready transparent cutout detected!")
                        : L10n.T("📷 صورة عادية — تم تطبيق قص بيضاوي ناعم (يمكن تغييره)", "📷 Standard photo — Soft Oval applied (or try Auto Cut)");

                    string defaultAr = "وجهي";
                    string defaultEn = "My Face";
                    if (string.IsNullOrEmpty(_nameBox.Text.Trim()) || _nameBox.Text.Trim() == defaultAr || _nameBox.Text.Trim() == defaultEn)
                    {
                        string stem = Path.GetFileNameWithoutExtension(ofd.FileName);
                        if (!string.IsNullOrEmpty(stem) && stem.Length <= 18) _nameBox.Text = stem;
                    }

                    _userPickedLidColor = false;
                    RefreshCutoutButtons();
                    RefreshCutout();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, L10n.T("تعذر فتح الصورة: ", "Failed to load image: ") + ex.Message, "EyeDock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void RefreshCutout()
        {
            UpdateStepperLabels();
            if (_rawBitmap == null) return;
            Bitmap next = FaceImageProcessor.ProcessFaceBitmap(_rawBitmap, _cutoutMode, _bgTolerance);
            if (_processedBitmap != null) _processedBitmap.Dispose();
            _processedBitmap = next;
            if (!_userPickedLidColor) AutoSampleSkinTone();
            _lidSwatch.Invalidate();
            _canvas.Invalidate();
        }

        private void AutoSampleSkinTone()
        {
            if (_processedBitmap == null) return;
            Color c = FaceImageProcessor.SampleEyelidSkinColor(_processedBitmap, _profile.LX, _profile.LY, _profile.RX, _profile.RY, _profile.ERY);
            _profile.LidR = c.R;
            _profile.LidG = c.G;
            _profile.LidB = c.B;
        }

        private RectangleF GetSpriteRectInCanvas()
        {
            return new RectangleF(22f, 22f, 220f, 220f);
        }

        private PointF SpecToCanvas(float sx160, float sy160)
        {
            RectangleF r = GetSpriteRectInCanvas();
            return new PointF(r.X + sx160 * r.Width / 160f, r.Y + sy160 * r.Height / 160f);
        }

        private PointF CanvasToSpec(int cx, int cy)
        {
            RectangleF r = GetSpriteRectInCanvas();
            float sx = Math.Max(14f, Math.Min(146f, (cx - r.X) * 160f / r.Width));
            float sy = Math.Max(14f, Math.Min(146f, (cy - r.Y) * 160f / r.Height));
            return new PointF(sx, sy);
        }

        private void OnCanvasMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _processedBitmap == null) return;
            if (_testMode != 0)
            {
                _testMode = 0;
                _canvas.Invalidate();
            }

            PointF pL = SpecToCanvas(_profile.LX, _profile.LY);
            PointF pR = SpecToCanvas(_profile.RX, _profile.RY);
            PointF pM = SpecToCanvas(_profile.MouthX, _profile.MouthY);
            double dL = Math.Sqrt(Math.Pow(e.X - pL.X, 2) + Math.Pow(e.Y - pL.Y, 2));
            double dR = Math.Sqrt(Math.Pow(e.X - pR.X, 2) + Math.Pow(e.Y - pR.Y, 2));
            double dM = Math.Sqrt(Math.Pow(e.X - pM.X, 2) + Math.Pow(e.Y - pM.Y, 2));

            double best = 24.0;
            _dragTarget = 0;
            if (dL < best) { best = dL; _dragTarget = 1; }
            if (dR < best) { best = dR; _dragTarget = 2; }
            if (dM < best) { best = dM; _dragTarget = 3; }
        }

        private void OnCanvasMouseMove(object sender, MouseEventArgs e)
        {
            float nx = Math.Max(-1f, Math.Min(1f, (e.X - 132f) / 110f));
            float ny = Math.Max(-1f, Math.Min(1f, (e.Y - 132f) / 110f));
            _previewLookX = nx;
            _previewLookY = ny;

            if (_dragTarget == 0 || _processedBitmap == null) return;
            PointF sp = CanvasToSpec(e.X, e.Y);
            if (_dragTarget == 1) { _profile.LX = sp.X; _profile.LY = sp.Y; }
            else if (_dragTarget == 2) { _profile.RX = sp.X; _profile.RY = sp.Y; }
            else if (_dragTarget == 3) { _profile.MouthX = sp.X; _profile.MouthY = sp.Y; }

            if (!_userPickedLidColor && (_dragTarget == 1 || _dragTarget == 2))
            {
                AutoSampleSkinTone();
                _lidSwatch.Invalidate();
            }
            _canvas.Invalidate();
        }

        private void OnPreviewAnimTick(object sender, EventArgs e)
        {
            _testPhase += 0.042f;
            if (_testMode != 0)
            {
                double elapsed = (DateTime.UtcNow.Ticks - _testStartTicks) / 10000000.0;
                if ((_testMode == 1 && elapsed > 0.55) ||
                    (_testMode == 3 && elapsed > 0.90) ||
                    (_testMode == 4 && elapsed > 1.85))
                {
                    _testMode = 0;
                }
                _canvas.Invalidate();
            }
        }

        private void OnCanvasPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // Subtle dark checkerboard to clearly reveal transparent edges
            using (SolidBrush c1 = new SolidBrush(Color.FromArgb(20, 22, 32)))
            using (SolidBrush c2 = new SolidBrush(Color.FromArgb(28, 31, 44)))
            {
                int cell = 12;
                for (int y = 0; y < _canvas.Height; y += cell)
                {
                    for (int x = 0; x < _canvas.Width; x += cell)
                    {
                        g.FillRectangle(((x / cell + y / cell) % 2 == 0) ? c1 : c2, x, y, cell, cell);
                    }
                }
            }

            if (_processedBitmap == null)
            {
                TextRenderer.DrawText(g, L10n.T("👤\r\nاضغط «اختيار صورة وجهك»\r\nلبدء المعايرة", "👤\r\nClick 'Choose Your Photo'\r\nto begin"),
                    new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    new Rectangle(12, 12, _canvas.Width - 24, _canvas.Height - 24),
                    DlgMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            }
            else if (_testMode != 0)
            {
                double elapsed = (DateTime.UtcNow.Ticks - _testStartTicks) / 10000000.0;
                float blink = _testMode == 1 ? (float)Math.Sin(Math.Min(1.0, elapsed / 0.50) * Math.PI) : 0f;
                float sleep = _testMode == 2 ? (float)Math.Min(1.0, elapsed / 0.45) : 0f;
                float shake = _testMode == 3 ? (float)Math.Sin(Math.Min(1.0, elapsed / 0.85) * Math.PI) : 0f;
                float laugh = _testMode == 4 ? (float)Math.Min(1.0, Math.Sin(Math.Min(1.0, elapsed / 1.80) * Math.PI) * 1.4) : 0f;

                HeadRenderer.DrawHead(
                    g, new RectangleF(12f, 12f, 240f, 240f),
                    "custom:" + _profile.Id,
                    _previewLookX, _previewLookY, blink, _testPhase, sleep,
                    0f, 0f, 0f, false, 0f, false, false,
                    true, true, laugh, 1.15f, shake, _processedBitmap, _profile);
            }
            else
            {
                RectangleF r = GetSpriteRectInCanvas();
                g.DrawImage(_processedBitmap, r);

                float sx = r.Width / 160f;
                float sy = r.Height / 160f;

                // Draw draggable Left Eye (Green), Right Eye (Cyan), Mouth (Coral) guides!
                PointF pL = SpecToCanvas(_profile.LX, _profile.LY);
                PointF pR = SpecToCanvas(_profile.RX, _profile.RY);
                PointF pM = SpecToCanvas(_profile.MouthX, _profile.MouthY);

                using (Pen pGreen = new Pen(Color.FromArgb(230, 52, 235, 118), 2.0f))
                using (Pen pCyan = new Pen(Color.FromArgb(230, 48, 206, 255), 2.0f))
                using (Pen pMouth = new Pen(Color.FromArgb(230, 255, 102, 130), 2.2f))
                using (SolidBrush bGreen = new SolidBrush(Color.FromArgb(235, 52, 235, 118)))
                using (SolidBrush bCyan = new SolidBrush(Color.FromArgb(235, 48, 206, 255)))
                using (SolidBrush bMouth = new SolidBrush(Color.FromArgb(235, 255, 102, 130)))
                {
                    float erx = _profile.ERX * sx;
                    float ery = _profile.ERY * sy;
                    g.DrawEllipse(pGreen, pL.X - erx, pL.Y - ery, erx * 2f, ery * 2f);
                    g.FillEllipse(bGreen, pL.X - 4f, pL.Y - 4f, 8f, 8f);

                    g.DrawEllipse(pCyan, pR.X - erx, pR.Y - ery, erx * 2f, ery * 2f);
                    g.FillEllipse(bCyan, pR.X - 4f, pR.Y - 4f, 8f, 8f);

                    if (_profile.MouthW > 2f)
                    {
                        float mw = _profile.MouthW * sx;
                        g.DrawArc(pMouth, pM.X - mw / 2f, pM.Y - mw * 0.25f, mw, mw * 0.50f, 10f, 160f);
                    }
                    g.FillEllipse(bMouth, pM.X - 4.5f, pM.Y - 4.5f, 9f, 9f);
                }
            }

            using (Pen borderPen = new Pen(DlgBorder, 1.4f))
            {
                g.DrawRectangle(borderPen, 0.5f, 0.5f, _canvas.Width - 1.5f, _canvas.Height - 1.5f);
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (_processedBitmap == null)
            {
                MessageBox.Show(this, L10n.T("الرجاء اختيار صورة أولاً قبل الحفظ.", "Please choose a photo first before saving."), "EyeDock", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string nm = (_nameBox.Text ?? "").Trim();
            if (nm.Length == 0) nm = L10n.T("وجهي", "My Face");
            if (nm.Length > 20) nm = nm.Substring(0, 20);
            _profile.Name = nm;
            if (string.IsNullOrEmpty(_profile.FileName)) _profile.FileName = _profile.Id + ".png";

            ResultProfile = _profile.Clone();
            ResultBitmap = new Bitmap(_processedBitmap);
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); }
            if (_rawBitmap != null) { _rawBitmap.Dispose(); _rawBitmap = null; }
            if (_processedBitmap != null) { _processedBitmap.Dispose(); _processedBitmap = null; }
            base.OnFormClosed(e);
        }
    }

    // -----------------------------------------------------------------------
    // Ultra-Realistic & Anime HD Living Eye Renderer (22 Species in v6.0!)
    // -----------------------------------------------------------------------

    public static class EyeRenderer
    {
        public static readonly KeyValuePair<string, string>[] Shapes = new KeyValuePair<string, string>[]
        {
            // Group 1: 7 Brand-New v6.0 HD Anime Collection (Drawn from reference art!)
            new KeyValuePair<string, string>("starlight", "✨ نجمة"),
            new KeyValuePair<string, string>("lime_leaf", "🌿 ليمونية"),
            new KeyValuePair<string, string>("teary", "💧 دامعة"),
            new KeyValuePair<string, string>("citrus", "🍋 حمضية"),
            new KeyValuePair<string, string>("stoic", "⚔️ حادة"),
            new KeyValuePair<string, string>("sunset", "🔥 لهبية"),
            new KeyValuePair<string, string>("honey", "🍯 عسلية"),

            // Group 2: Ultra-HD Anatomical & Fantasy Collection
            new KeyValuePair<string, string>("real_human", "✦ بشرية حقيقية"),
            new KeyValuePair<string, string>("horror", "🩸 مرعبة"),
            new KeyValuePair<string, string>("cute", "💖 لطيفة"),
            new KeyValuePair<string, string>("falcon", "🦅 صقر حر"),
            new KeyValuePair<string, string>("diamond", "💎 ألماسية"),

            // Group 3: Classics, Mythic & Sci-Fi Collection
            new KeyValuePair<string, string>("cat", "🐱 قطة"),
            new KeyValuePair<string, string>("human", "👁 كلاسيكية"),
            new KeyValuePair<string, string>("wolf", "🐺 ذئب"),
            new KeyValuePair<string, string>("sharingan", "🌀 شارينغان"),
            new KeyValuePair<string, string>("galaxy", "🌌 مجرة"),
            new KeyValuePair<string, string>("phoenix", "🔥 عنقاء"),
            new KeyValuePair<string, string>("dragon", "🐉 تنين"),
            new KeyValuePair<string, string>("owl", "🦉 بومة"),
            new KeyValuePair<string, string>("masonic", "🔺 هرمية"),
            new KeyValuePair<string, string>("cyber", "🤖 سايبربنك")
        };

        public static bool IsCustomAnimeEye(string shape)
        {
            return shape == "starlight" || shape == "lime_leaf" || shape == "teary" ||
                   shape == "citrus" || shape == "stoic" || shape == "sunset" || shape == "honey";
        }

        public static bool TryGetSignatureColor(string shape, out Color color)
        {
            if (shape == "starlight") { color = Color.FromArgb(30, 144, 242); return true; }
            if (shape == "lime_leaf") { color = Color.FromArgb(62, 224, 42); return true; }
            if (shape == "teary") { color = Color.FromArgb(14, 114, 228); return true; }
            if (shape == "citrus") { color = Color.FromArgb(172, 242, 34); return true; }
            if (shape == "stoic") { color = Color.FromArgb(30, 112, 212); return true; }
            if (shape == "sunset") { color = Color.FromArgb(242, 54, 22); return true; }
            if (shape == "honey") { color = Color.FromArgb(178, 102, 34); return true; }
            if (shape == "real_human") { color = Color.FromArgb(56, 168, 142); return true; }
            if (shape == "horror") { color = Color.FromArgb(225, 28, 48); return true; }
            if (shape == "cute") { color = Color.FromArgb(236, 92, 188); return true; }
            if (shape == "falcon") { color = Color.FromArgb(196, 132, 38); return true; }
            if (shape == "diamond") { color = Color.FromArgb(88, 205, 255); return true; }
            color = Color.Empty;
            return false;
        }

        public static string GetShapeLabel(string key, string arFallback)
        {
            if (!L10n.IsEn) return arFallback;
            switch (key)
            {
                case "starlight": return "✨ Starlight";
                case "lime_leaf": return "🌿 Lime";
                case "teary": return "💧 Teary";
                case "citrus": return "🍋 Citrus";
                case "stoic": return "⚔️ Stoic";
                case "sunset": return "🔥 Sunset";
                case "honey": return "🍯 Honey";
                case "real_human": return "✦ Real Human";
                case "horror": return "🩸 Horror";
                case "cute": return "💖 Cute";
                case "falcon": return "🦅 Falcon";
                case "diamond": return "💎 Diamond";
                case "cat": return "🐱 Cat";
                case "human": return "👁 Classic";
                case "wolf": return "🐺 Wolf";
                case "sharingan": return "🌀 Sharingan";
                case "galaxy": return "🌌 Galaxy";
                case "phoenix": return "🔥 Phoenix";
                case "dragon": return "🐉 Dragon";
                case "owl": return "🦉 Owl";
                case "masonic": return "🔺 Pyramid";
                case "cyber": return "🤖 Cyber";
                default: return arFallback;
            }
        }

        public static readonly KeyValuePair<string, Color>[] PresetColors = new KeyValuePair<string, Color>[]
        {
            new KeyValuePair<string, Color>("بندقي طبيعي", Color.FromArgb(56, 168, 142)),
            new KeyValuePair<string, Color>("عسلي دافئ", Color.FromArgb(182, 118, 46)),
            new KeyValuePair<string, Color>("زمردي", Color.FromArgb(48, 209, 88)),
            new KeyValuePair<string, Color>("سماوي", Color.FromArgb(56, 189, 248)),
            new KeyValuePair<string, Color>("ذهبي", Color.FromArgb(245, 158, 11)),
            new KeyValuePair<string, Color>("قرمزي", Color.FromArgb(235, 42, 78)),
            new KeyValuePair<string, Color>("بنفسجي", Color.FromArgb(191, 90, 242)),
            new KeyValuePair<string, Color>("تركوازي", Color.FromArgb(6, 182, 212)),
            new KeyValuePair<string, Color>("رمادي ثلجي", Color.FromArgb(188, 204, 222)),
            new KeyValuePair<string, Color>("برتقالي ناري", Color.FromArgb(255, 126, 32))
        };

        public static bool HasAmbientAnimation(string shape)
        {
            return shape == "starlight" || shape == "teary" || shape == "lime_leaf" ||
                   shape == "citrus" || shape == "sunset" || shape == "honey" ||
                   shape == "horror" || shape == "cute" || shape == "diamond" ||
                   shape == "sharingan" || shape == "galaxy" || shape == "phoenix" ||
                   shape == "cyber" || shape == "masonic";
        }

        public static float GetPairGapUnits(string shape)
        {
            if (shape == "cat" || shape == "wolf") return 14f;
            if (shape == "phoenix" || shape == "masonic" || shape == "dragon") return 10f;
            if (shape == "stoic") return 6f;
            if (shape == "sunset") return 4f;
            if (shape == "teary" || shape == "lime_leaf") return -6f;
            if (shape == "citrus") return -18f;
            if (shape == "owl" || shape == "honey" || shape == "cute") return -12f;
            if (shape == "real_human" || shape == "human" || shape == "horror" || shape == "sharingan") return -8f;
            return -10f;
        }

        private static bool IsRightOrientedEye(string shape)
        {
            // These single-eye canvases have their INNER (nose-bridge / tear-duct / inner-brow-frown) side on the LEFT
            // and their OUTER (temple / winged-lash / elevated-brow) side on the RIGHT, so they belong un-mirrored
            // in the RIGHT eye slot and mirrored in the LEFT eye slot for true anatomical symmetry!
            return shape == "stoic" || shape == "sunset" || shape == "honey" ||
                   shape == "real_human" || shape == "human" || shape == "horror" ||
                   shape == "cute" || shape == "cat" || shape == "sharingan";
        }

        public static void DrawEyeOrPair(
            Graphics g,
            RectangleF bounds,
            string shape,
            Color irisColor,
            float lookX,
            float lookY,
            float blink,
            bool hovered,
            float glowPhase,
            float holdProgress,
            bool isDragging,
            bool isDropTarget,
            int eyeCount)
        {
            if (eyeCount != 2)
            {
                DrawEye(g, bounds, shape, irisColor, lookX, lookY, blink, hovered, glowPhase, holdProgress, isDragging, isDropTarget);
                return;
            }

            if (bounds.Width < 16f || bounds.Height < 6f) return;

            float gapUnits = GetPairGapUnits(shape);
            float totalCanonW = 96f * 2f + gapUnits;
            float totalCanonH = 52f;
            float unitScale = Math.Min(bounds.Width / totalCanonW, bounds.Height / totalCanonH);
            float drawnW = totalCanonW * unitScale;
            float drawnH = totalCanonH * unitScale;
            float leftX = bounds.X + (bounds.Width - drawnW) / 2f;
            float topY = bounds.Y + (bounds.Height - drawnH) / 2f;
            float eyeW = 96f * unitScale;

            RectangleF leftRect = new RectangleF(leftX, topY, eyeW, drawnH);
            RectangleF rightRect = new RectangleF(leftX + (96f + gapUnits) * unitScale, topY, eyeW, drawnH);

            bool rightOriented = IsRightOrientedEye(shape);
            DrawEyeSlot(g, leftRect, rightOriented, shape, irisColor, lookX, lookY, blink, hovered, glowPhase, holdProgress, isDragging, isDropTarget);
            DrawEyeSlot(g, rightRect, !rightOriented, shape, irisColor, lookX, lookY, blink, hovered, glowPhase, holdProgress, isDragging, isDropTarget);
        }

        private static void DrawEyeSlot(
            Graphics g,
            RectangleF slotRect,
            bool mirrorX,
            string shape,
            Color irisColor,
            float lookX,
            float lookY,
            float blink,
            bool hovered,
            float glowPhase,
            float holdProgress,
            bool isDragging,
            bool isDropTarget)
        {
            GraphicsState st = g.Save();
            try
            {
                if (mirrorX)
                {
                    float mcx = slotRect.X + slotRect.Width / 2f;
                    g.TranslateTransform(mcx, 0f);
                    g.ScaleTransform(-1f, 1f);
                    g.TranslateTransform(-mcx, 0f);
                }
                // Pass negated lookX on mirrored eye so BOTH pupils track the cursor in the exact same screen direction!
                DrawEye(g, slotRect, shape, irisColor, mirrorX ? -lookX : lookX, lookY, blink, hovered, glowPhase, holdProgress, isDragging, isDropTarget);
            }
            finally
            {
                g.Restore(st);
            }
        }

        public static void DrawEye(
            Graphics g,
            RectangleF bounds,
            string shape,
            Color irisColor,
            float lookX,
            float lookY,
            float blink,
            bool hovered,
            float glowPhase,
            float holdProgress,
            bool isDragging,
            bool isDropTarget)
        {
            if (bounds.Width < 8f || bounds.Height < 6f) return;

            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            float pulse = (float)(0.5 + 0.5 * Math.Sin(glowPhase));

            // High-definition canonical design grid (96 x 52)
            float fitScale = Math.Min(bounds.Width / 96f, bounds.Height / 52f);
            GraphicsState savedState = g.Save();
            float pressBoost = isDragging ? 0.07f : (isDropTarget ? 0.09f : (holdProgress * 0.05f));
            float scale = (0.91f + pressBoost) * fitScale;
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(-cx, -cy);
            {
                if (IsCustomAnimeEye(shape))
                {
                    DrawCustomAnimeEye(g, cx, cy, shape, irisColor, lookX, lookY, blink, hovered || isDropTarget, glowPhase, pulse);
                }
                else
                {
                    // 0. Soft 3D Floating Per-Pixel Ambient Drop Shadow & Aura
                    DrawFloatingAmbientShadow(g, cx, cy, shape, irisColor, hovered, pulse);

                    // 1. Species Orbital Anatomy / Skin Crease / Fur / Feathers / Horror Bruising / Cute Blush
                    if (shape == "real_human") DrawRealHumanOrbitalSkin(g, cx, cy, lookY);
                    else if (shape == "horror") DrawHorrorBruisedSocket(g, cx, cy, pulse, glowPhase);
                    else if (shape == "cute") DrawCuteBlushAndSparkles(g, cx, cy, irisColor, pulse, glowPhase);
                    else if (shape == "falcon") DrawFalconPlumageAndBrow(g, cx, cy);
                    else if (shape == "diamond") DrawDiamondFrostCrown(g, cx, cy, irisColor, pulse, glowPhase);
                    else if (shape == "cat") DrawCatFurAndWhiskers(g, cx, cy);
                    else if (shape == "wolf") DrawWolfFur(g, cx, cy);
                    else if (shape == "dragon") DrawDragonScales(g, cx, cy, irisColor);
                    else if (shape == "owl") DrawOwlFeathers(g, cx, cy);
                    else if (shape == "masonic") DrawMasonicPyramid(g, cx, cy, pulse);
                    else if (shape == "cyber") DrawCyberHousing(g, cx, cy, irisColor, pulse);
                    else if (shape == "phoenix") DrawPhoenixFlames(g, cx, cy, irisColor, pulse);
                    else if (shape == "galaxy") DrawGalaxyHalo(g, cx, cy, irisColor, glowPhase);
                    else DrawHumanEyelidCrease(g, cx, cy, lookY);

                    // 2. Eye Aperture Dimensions per Species (Scaled up to crisp HD coordinate space!)
                    float eyeW = 62f;
                    float eyeH = 29f;
                    if (shape == "real_human") { eyeW = 64f; eyeH = 29.5f; }
                    else if (shape == "horror") { eyeW = 64f; eyeH = 34.5f; }
                    else if (shape == "cute") { eyeW = 60f; eyeH = 36.5f; }
                    else if (shape == "falcon") { eyeW = 60f; eyeH = 29f; }
                    else if (shape == "diamond") { eyeW = 63f; eyeH = 30.5f; }
                    else if (shape == "cat") { eyeW = 62f; eyeH = 30.5f; }
                    else if (shape == "wolf") { eyeW = 65f; eyeH = 26.5f; }
                    else if (shape == "dragon") { eyeW = 66f; eyeH = 28f; }
                    else if (shape == "owl") { eyeW = 42f; eyeH = 39f; }
                    else if (shape == "masonic") { eyeW = 42f; eyeH = 21f; }
                    else if (shape == "cyber") { eyeW = 60f; eyeH = 29f; }
                    else if (shape == "sharingan") { eyeW = 62f; eyeH = 30f; }
                    else if (shape == "galaxy") { eyeW = 62f; eyeH = 32f; }
                    else if (shape == "phoenix") { eyeW = 64f; eyeH = 29.5f; }

                    float openFactor = Math.Max(0.02f, 1f - blink);
                    float curH = eyeH * openFactor;

                    // Subtle physiological upper-eyelid vertical gaze follow
                    float lidFollowY = lookY * 1.6f * openFactor;

                    if (curH < 3.4f)
                    {
                        DrawClosedEyelidWithRestingLashes(g, shape, cx, cy, eyeW, irisColor);
                    }
                    else using (GraphicsPath eyeContour = CreateEyeContour(shape, cx, cy + lidFollowY * 0.35f, eyeW, curH))
                    {
                        float maxOffX = eyeW * (shape == "cute" ? 0.19f : 0.23f);
                        float maxOffY = Math.Max(3.2f, eyeH * 0.20f);

                        // Subtle horror micro-tremor jitter on gaze
                        float jitterX = 0f;
                        float jitterY = 0f;
                        if (shape == "horror")
                        {
                            jitterX = (float)(Math.Sin(glowPhase * 19.0) * 0.65 + Math.Cos(glowPhase * 31.0) * 0.45);
                            jitterY = (float)(Math.Cos(glowPhase * 23.0) * 0.55);
                        }

                        float ix = cx + lookX * maxOffX + jitterX;
                        float iy = cy + lookY * maxOffY + jitterY;

                        // 3D Spherical Sclera + Tear Duct + Capillaries
                        DrawSclera(g, eyeContour, shape, cx, cy + lidFollowY * 0.35f, eyeW, curH, ix, iy, glowPhase);

                        Region eyeOldClip = g.Clip;
                        g.SetClip(eyeContour, CombineMode.Intersect);

                        float irisR = 13.4f;
                        if (shape == "real_human") irisR = 13.8f;
                        else if (shape == "cute") irisR = 17.6f;
                        else if (shape == "horror") irisR = 12.2f;
                        else if (shape == "falcon") irisR = 14.8f;
                        else if (shape == "diamond") irisR = 14.2f;
                        else if (shape == "cat" || shape == "sharingan" || shape == "galaxy") irisR = 14.4f;
                        else if (shape == "owl") irisR = 16.2f;
                        else if (shape == "masonic") irisR = 8.6f;
                        else if (shape == "wolf" || shape == "dragon" || shape == "phoenix") irisR = 13.6f;
                        if (hovered || isDropTarget) irisR += 0.6f;

                        // Multi-Layered Macro Photorealistic / Species Iris
                        DrawDetailedIris(g, shape, ix, iy, irisR, irisColor, hovered || isDropTarget, glowPhase);

                        // Curved 3D Upper Eyelid & Lash Shadow Cast onto Eyeball
                        float topEdge = (cy + lidFollowY * 0.35f) - curH / 2f;
                        float shadowDepth = shape == "horror" ? 15f : (shape == "falcon" ? 14f : 12.5f);
                        using (LinearGradientBrush lidShadow = new LinearGradientBrush(
                            new PointF(cx, topEdge - 2f),
                            new PointF(cx, topEdge + shadowDepth),
                            Color.FromArgb(shape == "horror" ? 195 : 155, 6, 5, 12),
                            Color.FromArgb(0, 6, 5, 12)))
                        {
                            g.FillRectangle(lidShadow, cx - eyeW, topEdge - 2f, eyeW * 2f, shadowDepth + 2f);
                        }

                        // Realistic Studio Window-Pane Corneal Reflections & Species Catchlights
                        DrawCornealCatchlights(g, shape, ix, iy, irisR, cx, cy, eyeW, curH, glowPhase);

                        g.Clip = eyeOldClip;

                        // Eyelid Rim, Waterline Meniscus, Falcon Golden Cere & Tapered 3D Eyelashes!
                        DrawEyelidAndLashes(g, eyeContour, shape, cx, cy + lidFollowY * 0.35f, eyeW, curH, blink, irisColor);
                    }
                }
            }
            g.Restore(savedState);

            // Interactive DropZone / Drag / Long-Press Progress Ring
            if (isDropTarget)
            {
                using (Pen dropPen = new Pen(Color.FromArgb(235, 6, 182, 212), 2.8f))
                {
                    dropPen.DashStyle = DashStyle.Dash;
                    g.DrawEllipse(dropPen, bounds.X + 4f, bounds.Y + 3f, bounds.Width - 8f, bounds.Height - 6f);
                }
            }
            else if (isDragging)
            {
                using (Pen dragPen = new Pen(irisColor, 2.4f))
                {
                    dragPen.DashStyle = DashStyle.Dot;
                    g.DrawEllipse(dragPen, bounds.X + 5f, bounds.Y + 3f, bounds.Width - 10f, bounds.Height - 6f);
                }
            }
            else if (holdProgress > 0.02f)
            {
                float sweep = Math.Min(360f, holdProgress * 360f);
                using (Pen trackPen = new Pen(Color.FromArgb(130, 255, 255, 255), 2.0f))
                using (Pen progPen = new Pen(irisColor, 2.8f))
                {
                    progPen.StartCap = LineCap.Round;
                    progPen.EndCap = LineCap.Round;
                    RectangleF arcRect = new RectangleF(bounds.X + 6f, bounds.Y + 4f, bounds.Width - 12f, bounds.Height - 8f);
                    g.DrawEllipse(trackPen, arcRect);
                    g.DrawArc(progPen, arcRect, -90f, sweep);
                }
            }
        }

        // -------------------------------------------------------------------
        // 7 High-Definition Illustrated Anime Eyes (EyeDock v6.0 Collection)
        //   1. starlight  — Sparkling Sapphire Starburst Anime Eye
        //   2. lime_leaf  — Two-Tone Green-to-Yellow Leaf Lash Anime Eye
        //   3. teary      — Emotional Teary Ocean Blue Anime Eye (Animated Tear!)
        //   4. citrus     — Side-Angle Lime/Lemon Crescent Notch Anime Eye
        //   5. stoic      — Sharp Cool Blue Shonen Anime Eye
        //   6. sunset     — Narrow Fierce Crimson & Gold Rim Anime Eye
        //   7. honey      — Warm Amber-Brown Heart Catchlight Anime Eye
        // -------------------------------------------------------------------

        private static void DrawCustomAnimeEye(
            Graphics g, float cx, float cy, string shape, Color irisColor,
            float lookX, float lookY, float blink, bool hovered, float phase, float pulse)
        {
            // Subtle warm-ivory translucent halo behind the eye so dark ink lashes & brows pop cleanly on ANY wallpaper!
            Color haloTint = Color.FromArgb(124, 248, 243, 238);
            if (shape == "starlight" || shape == "teary" || shape == "stoic")
                haloTint = Color.FromArgb(122, 238, 245, 255);
            else if (shape == "lime_leaf" || shape == "citrus")
                haloTint = Color.FromArgb(122, 245, 252, 236);
            else if (shape == "sunset")
                haloTint = Color.FromArgb(122, 255, 246, 236);
            else if (shape == "honey")
                haloTint = Color.FromArgb(126, 255, 244, 234);

            float haloRx = (shape == "stoic" || shape == "sunset") ? 46f : (shape == "citrus" ? 37f : 43f);
            float haloRy = (shape == "stoic" || shape == "sunset") ? 23f : 28.5f;
            DrawAnimeSoftBackdrop(g, cx, cy - 2.2f, haloRx, haloRy, haloTint, shape, irisColor, pulse);

            float openFactor = Math.Max(0.02f, 1f - blink);

            if (shape == "starlight") DrawAnimeStarlight(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
            else if (shape == "lime_leaf") DrawAnimeLimeLeaf(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
            else if (shape == "teary") DrawAnimeTeary(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
            else if (shape == "citrus") DrawAnimeCitrus(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
            else if (shape == "stoic") DrawAnimeStoic(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
            else if (shape == "sunset") DrawAnimeSunset(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
            else if (shape == "honey") DrawAnimeHoney(g, cx, cy, irisColor, lookX, lookY, openFactor, hovered, phase, pulse);
        }

        private static void DrawAnimeSoftBackdrop(
            Graphics g, float cx, float cy, float rx, float ry,
            Color tint, string shape, Color irisColor, float pulse)
        {
            using (GraphicsPath bp = new GraphicsPath())
            {
                bp.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(bp))
                {
                    pgb.CenterColor = Color.FromArgb(tint.A, tint.R, tint.G, tint.B);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, tint.R, tint.G, tint.B) };
                    ColorBlend cb = new ColorBlend(4);
                    cb.Colors = new Color[]
                    {
                        Color.FromArgb(0, tint.R, tint.G, tint.B),
                        Color.FromArgb((int)(tint.A * 0.42f), tint.R, tint.G, tint.B),
                        Color.FromArgb((int)(tint.A * 0.86f), tint.R, tint.G, tint.B),
                        Color.FromArgb(tint.A, tint.R, tint.G, tint.B)
                    };
                    cb.Positions = new float[] { 0f, 0.35f, 0.72f, 1f };
                    pgb.InterpolationColors = cb;
                    g.FillPath(pgb, bp);
                }
            }

            // Very delicate colored outer rim-glow around the translucent porcelain halo
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - rx * 0.90f, cy - ry * 0.88f, rx * 1.80f, ry * 1.76f);
                using (PathGradientBrush gpb = new PathGradientBrush(gp))
                {
                    int ga = (int)(22 + 12 * pulse);
                    gpb.CenterColor = Color.FromArgb(ga, irisColor.R, irisColor.G, irisColor.B);
                    gpb.SurroundColors = new Color[] { Color.FromArgb(0, irisColor.R, irisColor.G, irisColor.B) };
                    g.FillPath(gpb, gp);
                }
            }
        }

        private static Color BlendColor(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        private static void DrawRadiantStarBurst(Graphics g, float x, float y, float rMain, float rDiag, Color glowCol)
        {
            // Soft outer glow halo
            using (GraphicsPath sg = new GraphicsPath())
            {
                sg.AddEllipse(x - rMain * 0.85f, y - rMain * 0.85f, rMain * 1.7f, rMain * 1.7f);
                using (PathGradientBrush pgb = new PathGradientBrush(sg))
                {
                    pgb.CenterColor = Color.FromArgb(170, 255, 255, 255);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, glowCol.R, glowCol.G, glowCol.B) };
                    g.FillPath(pgb, sg);
                }
            }

            // 8 sharp long tapered star rays (6 primary crystal spikes + vertical sparkle accent)
            using (SolidBrush whiteBr = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
            {
                float[] anglesDeg = new float[] { -90f, 90f, -35f, 145f, 35f, -145f, 0f, 180f };
                float[] lens = new float[] { rMain * 1.10f, rMain * 1.04f, rDiag, rDiag * 0.94f, rDiag * 0.94f, rDiag, rDiag * 0.62f, rDiag * 0.62f };
                float[] widths = new float[] { 2.3f, 2.2f, 1.9f, 1.9f, 1.9f, 1.9f, 1.1f, 1.1f };

                for (int i = 0; i < anglesDeg.Length; i++)
                {
                    double rad = anglesDeg[i] * Math.PI / 180.0;
                    double perp = rad + Math.PI / 2.0;
                    float tx = x + (float)(Math.Cos(rad) * lens[i]);
                    float ty = y + (float)(Math.Sin(rad) * lens[i]);
                    float wx = (float)(Math.Cos(perp) * widths[i]);
                    float wy = (float)(Math.Sin(perp) * widths[i]);
                    PointF[] spike = new PointF[]
                    {
                        new PointF(x - wx, y - wy),
                        new PointF(tx, ty),
                        new PointF(x + wx, y + wy)
                    };
                    g.FillPolygon(whiteBr, spike);
                }

                // Bright luminous diamond core
                g.FillEllipse(whiteBr, x - 3.0f, y - 3.0f, 6.0f, 6.0f);
            }
        }

        private static void DrawAnimeClosedArc(Graphics g, float cx, float cy, float hw, Color col, float thickness, bool lashDown, bool flippedWingLeft)
        {
            using (Pen lid = new Pen(col, thickness))
            {
                lid.StartCap = LineCap.Round;
                lid.EndCap = LineCap.Round;
                g.DrawBezier(lid, cx - hw, cy + 1f, cx - hw * 0.4f, cy + 6.5f, cx + hw * 0.4f, cy + 6.5f, cx + hw, cy + 1f);
            }
            if (lashDown)
            {
                using (SolidBrush br = new SolidBrush(col))
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        float lx = cx + i * (hw * 0.30f);
                        float arch = 1f - Math.Abs(i) * 0.25f;
                        float ly = cy + 4.4f * arch;
                        DrawTaperedLash(g, br, lx, ly, (flippedWingLeft ? -1.8f : 1.8f) + i * 1.1f, 4.4f + arch, 0.72f);
                    }
                }
            }
        }

        // 1) ✨ Starlight Sapphire Crystal Star Anime Eye (Top-Right of Sketch)
        private static void DrawAnimeStarlight(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy + 3.5f;
            float eyeW = 48f;
            float eyeH = 33f * openFactor;
            float inkCol_R = 46, inkCol_G = 38, inkCol_B = 34;
            Color ink = Color.FromArgb(245, (int)inkCol_R, (int)inkCol_G, (int)inkCol_B);

            // Delicate thin arched eyebrow above (with subtle luminous edge so crisp on dark & light!)
            float browLift = -lookY * 1.5f - (hovered ? 1.0f : 0f);
            using (Pen browHalo = new Pen(Color.FromArgb(115, 244, 248, 255), 3.1f))
            using (Pen brow = new Pen(Color.FromArgb(238, 34, 30, 28), 1.55f))
            {
                browHalo.StartCap = LineCap.Round; browHalo.EndCap = LineCap.Round;
                brow.StartCap = LineCap.Round; brow.EndCap = LineCap.Round;
                g.DrawBezier(browHalo, cx - 22f, cyEye - 20f + browLift, cx - 4f, cyEye - 25.5f + browLift, cx + 14f, cyEye - 26f + browLift, cx + 28f, cyEye - 21f + browLift);
                g.DrawBezier(brow, cx - 22f, cyEye - 20f + browLift, cx - 4f, cyEye - 25.5f + browLift, cx + 14f, cyEye - 26f + browLift, cx + 28f, cyEye - 21f + browLift);
            }

            if (eyeH < 3.6f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 2f, eyeW * 0.46f, ink, 3.0f, true, true);
                return;
            }

            // Build expressive tall almond eye contour (outer wing left, softer rounded right)
            float hw = eyeW / 2f;
            float hh = eyeH / 2f;
            using (GraphicsPath contour = new GraphicsPath())
            {
                contour.AddBezier(cx - hw, cyEye + 1.5f, cx - hw * 0.55f, cyEye - hh * 1.18f, cx + hw * 0.55f, cyEye - hh * 1.24f, cx + hw * 0.88f, cyEye + 2.5f);
                contour.AddBezier(cx + hw * 0.88f, cyEye + 2.5f, cx + hw * 0.42f, cyEye + hh * 1.18f, cx - hw * 0.48f, cyEye + hh * 1.18f, cx - hw, cyEye + 1.5f);
                contour.CloseFigure();

                // Crisp porcelain-white sclera
                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(252, 253, 255)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                // Tall glowing Sapphire-to-Ice-Cyan Anime Iris
                float ix = cx + lookX * 5.8f + 1.2f;
                float iy = cyEye + 0.5f + lookY * 3.8f;
                float irX = 14.5f;
                float irY = 17.8f + (hovered ? 0.8f : 0f);

                Color topDeep = BlendColor(ControlPaint.Dark(irisColor, 0.45f), Color.FromArgb(14, 42, 168), 0.35f);
                Color midBright = BlendColor(irisColor, Color.FromArgb(32, 152, 248), 0.25f);
                Color botIce = BlendColor(ControlPaint.Light(irisColor, 0.72f), Color.FromArgb(165, 242, 255), 0.45f);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - irX, iy - irY, irX * 2f, irY * 2f);
                    using (LinearGradientBrush ig = new LinearGradientBrush(
                        new PointF(ix, iy - irY - 1f), new PointF(ix, iy + irY + 1f), topDeep, botIce))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { topDeep, midBright, botIce };
                        cb.Positions = new float[] { 0f, 0.52f, 1f };
                        ig.InterpolationColors = cb;
                        g.FillPath(ig, ip);
                    }

                    // Crystalline diagonal inner ice facets along bottom half of iris
                    Region iClip = g.Clip;
                    g.SetClip(ip, CombineMode.Intersect);

                    using (SolidBrush facet = new SolidBrush(Color.FromArgb(105, 225, 252, 255)))
                    {
                        g.FillPolygon(facet, new PointF[] { new PointF(ix, iy + 2f), new PointF(ix - 11f, iy + irY), new PointF(ix - 1f, iy + irY) });
                        g.FillPolygon(facet, new PointF[] { new PointF(ix, iy + 2f), new PointF(ix + 11f, iy + irY), new PointF(ix + 2f, iy + irY) });
                    }
                    // Subtle radial crystal streaks
                    using (Pen rayPen = new Pen(Color.FromArgb(115, 16, 48, 155), 1.0f))
                    {
                        for (int r = -3; r <= 3; r++)
                        {
                            g.DrawLine(rayPen, ix + r * 3.5f, iy - irY, ix + r * 1.4f, iy);
                        }
                    }

                    // Upper lid cast shadow
                    using (LinearGradientBrush sh = new LinearGradientBrush(
                        new PointF(ix, cyEye - hh - 2f), new PointF(ix, cyEye - hh + 11f),
                        Color.FromArgb(95, 10, 22, 68), Color.FromArgb(0, 10, 22, 68)))
                    {
                        g.FillRectangle(sh, ix - irX - 2f, cyEye - hh - 2f, irX * 2f + 4f, 13f);
                    }

                    // Scattered crisp sparkle dust dots along iris rim
                    using (SolidBrush dotBr = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
                    {
                        g.FillEllipse(dotBr, ix - 9.5f, iy - 6.5f, 2.3f, 2.3f);
                        g.FillEllipse(dotBr, ix - 11.0f, iy + 2.5f, 2.0f, 2.0f);
                        g.FillEllipse(dotBr, ix - 7.5f, iy + 6.8f, 1.9f, 1.9f);
                        g.FillEllipse(dotBr, ix + 8.5f, iy - 4.0f, 2.2f, 2.2f);
                        g.FillEllipse(dotBr, ix + 9.8f, iy + 4.8f, 2.5f, 2.5f);
                        g.FillEllipse(dotBr, ix + 6.0f, iy + 9.2f, 1.7f, 1.7f);
                    }

                    // SIGNATURE RADIANT WHITE STARBURST right in the center of the sapphire iris!
                    float starScale = 1f + 0.08f * pulse + (hovered ? 0.06f : 0f);
                    DrawRadiantStarBurst(g, ix, iy + 0.5f, 11.5f * starScale, 9.8f * starScale, botIce);

                    g.Clip = iClip;

                    // Crisp dark sapphire-slate outer iris outline
                    using (Pen irisRim = new Pen(Color.FromArgb(205, 24, 52, 110), 1.25f))
                    {
                        g.DrawPath(irisRim, ip);
                    }
                }

                g.Clip = oldClip;

                // Subtle fine lower lid line + tiny delicate bottom lashes
                using (Pen lowLid = new Pen(Color.FromArgb(225, 48, 42, 40), 1.35f))
                {
                    lowLid.StartCap = LineCap.Round; lowLid.EndCap = LineCap.Round;
                    g.DrawBezier(lowLid, cx - 12f, cyEye + hh * 0.90f, cx - 2f, cyEye + hh * 1.12f, cx + 10f, cyEye + hh * 1.06f, cx + 17f, cyEye + hh * 0.80f);
                }
                using (Pen tiny = new Pen(Color.FromArgb(190, 48, 42, 40), 0.9f))
                {
                    g.DrawLine(tiny, cx - 7f, cyEye + hh * 0.98f, cx - 9f, cyEye + hh * 0.98f + 3.2f);
                    g.DrawLine(tiny, cx - 2f, cyEye + hh * 1.08f, cx - 3f, cyEye + hh * 1.08f + 3.4f);
                    g.DrawLine(tiny, cx + 4f, cyEye + hh * 1.06f, cx + 4.5f, cyEye + hh * 1.06f + 3.0f);
                }
            }

            // Bold Sculpted Expressive Dark Upper Eyelash Band + Wing Flare Left + Crisp Spikes!
            using (GraphicsPath upperLash = new GraphicsPath())
            {
                upperLash.AddBezier(cx - hw - 10f, cyEye - 2.5f, cx - hw * 0.45f, cyEye - hh * 1.22f - 4.5f, cx + hw * 0.48f, cyEye - hh * 1.28f - 4.2f, cx + hw * 0.92f, cyEye - 1.5f);
                upperLash.AddBezier(cx + hw * 0.92f, cyEye - 1.5f, cx + hw * 0.46f, cyEye - hh * 1.08f + 1.2f, cx - hw * 0.36f, cyEye - hh * 1.02f + 1.4f, cx - hw - 1.5f, cyEye + 2.5f);
                upperLash.CloseFigure();
                using (SolidBrush lb = new SolidBrush(ink))
                {
                    g.FillPath(lb, upperLash);
                    // Characteristic outer wing & upper flick spikes from drawing
                    DrawTaperedLash(g, lb, cx - hw + 1f, cyEye - hh * 0.35f, -10f, -4.5f, 2.0f);
                    DrawTaperedLash(g, lb, cx - 10f, cyEye - hh * 0.98f, -6.5f, -7.2f, 1.0f);
                    DrawTaperedLash(g, lb, cx - 2f, cyEye - hh * 1.12f, -3.5f, -7.0f, 0.95f);
                    DrawTaperedLash(g, lb, cx + 6f, cyEye - hh * 1.10f, 1.5f, -6.4f, 0.9f);
                    DrawTaperedLash(g, lb, cx + 15f, cyEye - hh * 0.85f, 6.2f, -5.2f, 1.6f);
                }
            }
            // Delicate floating upper eyelid crease line
            using (Pen crease = new Pen(Color.FromArgb(145, 52, 46, 42), 0.9f))
            {
                g.DrawBezier(crease, cx - 17f, cyEye - hh - 4.2f, cx - 4f, cyEye - hh - 6.8f, cx + 10f, cyEye - hh - 6.2f, cx + 21f, cyEye - hh - 2.0f);
            }
        }

        // 2) 🌿 Lime Leaf Two-Tone Anime Eye (Second-Right of Sketch)
        private static void DrawAnimeLimeLeaf(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy + 2.5f;
            float eyeW = 48f;
            float eyeH = 34f * openFactor;
            Color forestGreen = BlendColor(ControlPaint.Dark(irisColor, 0.56f), Color.FromArgb(18, 76, 18), 0.58f);
            Color limeMid = BlendColor(irisColor, Color.FromArgb(62, 232, 34), 0.25f);
            Color neonYellow = BlendColor(ControlPaint.Light(irisColor, 0.72f), Color.FromArgb(248, 252, 24), 0.68f);

            if (eyeH < 3.6f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 2f, eyeW * 0.45f, forestGreen, 3.2f, true, true);
                return;
            }

            float hw = eyeW / 2f;
            float hh = eyeH / 2f;

            // Round wide expressive white aperture
            using (GraphicsPath contour = new GraphicsPath())
            {
                contour.AddEllipse(cx - hw * 0.92f, cyEye - hh * 0.94f, eyeW * 0.92f, eyeH * 0.96f);
                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(252, 254, 248)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                float ix = cx + lookX * 5.2f + 1.5f;
                float iy = cyEye + 1.8f + lookY * 3.8f;
                float irX = 16.5f;
                float irY = 17.6f + (hovered ? 0.8f : 0f);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - irX, iy - irY, irX * 2f, irY * 2f);
                    // Vivid Lime-Green top/sides fading to luminous pale Lemon-Yellow crescent bottom!
                    using (LinearGradientBrush ig = new LinearGradientBrush(
                        new PointF(ix, iy - irY), new PointF(ix, iy + irY), limeMid, Color.FromArgb(246, 255, 162)))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { Color.FromArgb(46, 212, 32), limeMid, Color.FromArgb(248, 255, 152) };
                        cb.Positions = new float[] { 0f, 0.56f, 1f };
                        ig.InterpolationColors = cb;
                        g.FillPath(ig, ip);
                    }

                    Region iClip = g.Clip;
                    g.SetClip(ip, CombineMode.Intersect);

                    // Signature large glossy dark-olive dome pupil with glowing lime inner half-moon arc!
                    float pr = 9.0f;
                    using (SolidBrush pupilBr = new SolidBrush(Color.FromArgb(248, 26, 30, 18)))
                    {
                        g.FillEllipse(pupilBr, ix - pr, iy - pr * 0.88f, pr * 2f, pr * 1.72f);
                    }
                    using (SolidBrush innerMoon = new SolidBrush(Color.FromArgb(245, 224, 255, 92)))
                    {
                        g.FillEllipse(innerMoon, ix - pr * 0.86f, iy + pr * 0.14f, pr * 1.72f, pr * 0.92f);
                    }
                    // Soft pale-yellow lower iris crescent rim
                    using (GraphicsPath botArc = new GraphicsPath())
                    {
                        botArc.AddEllipse(ix - irX * 0.82f, iy + irY * 0.18f, irX * 1.64f, irY * 0.85f);
                        using (SolidBrush bBr = new SolidBrush(Color.FromArgb(145, 250, 255, 195)))
                        {
                            g.FillPath(bBr, botArc);
                        }
                    }

                    // Crisp large white oval highlight on upper-right (matching sketch!)
                    using (SolidBrush hi = new SolidBrush(Color.FromArgb(252, 255, 255, 255)))
                    {
                        g.FillEllipse(hi, ix + 1.8f, iy - 12.2f, 11.2f, 10.6f);
                        g.FillEllipse(hi, ix - 8.5f, iy - 9.0f, 3.4f, 3.0f);
                    }

                    g.Clip = iClip;

                    using (Pen rim = new Pen(forestGreen, 1.35f))
                    {
                        g.DrawPath(rim, ip);
                    }
                }

                g.Clip = oldClip;
            }

            // Signature Two-Tone Feathered Green-to-Yellow Leafy Upper Lash Arch!
            using (GraphicsPath archPath = new GraphicsPath())
            {
                archPath.AddBezier(cx - hw - 10f, cyEye - 4.5f, cx - hw * 0.45f, cyEye - hh * 1.30f - 2f, cx + hw * 0.48f, cyEye - hh * 1.28f - 1f, cx + hw * 0.92f, cyEye + 1.5f);
                archPath.AddBezier(cx + hw * 0.92f, cyEye + 1.5f, cx + hw * 0.42f, cyEye - hh * 0.88f, cx - hw * 0.36f, cyEye - hh * 0.90f, cx - hw + 1.5f, cyEye + 1.5f);
                archPath.CloseFigure();

                using (LinearGradientBrush leafGrad = new LinearGradientBrush(
                    new PointF(cx - hw - 10f, cyEye - 4f), new PointF(cx + hw * 0.85f, cyEye - 12f),
                    neonYellow, forestGreen))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { neonYellow, Color.FromArgb(95, 196, 36), forestGreen };
                    cb.Positions = new float[] { 0f, 0.34f, 1f };
                    leafGrad.InterpolationColors = cb;
                    g.FillPath(leafGrad, archPath);
                }

                // Leafy outer wing tufts & spikes (signature chartreuse curl on the left!)
                using (SolidBrush yellowBr = new SolidBrush(neonYellow))
                using (SolidBrush greenBr = new SolidBrush(forestGreen))
                using (SolidBrush midBr = new SolidBrush(Color.FromArgb(92, 184, 34)))
                {
                    DrawTaperedLash(g, yellowBr, cx - hw + 1f, cyEye - 5f, -12.5f, -2.5f, 2.5f);
                    DrawTaperedLash(g, yellowBr, cx - hw + 2f, cyEye - 8f, -10.0f, -8.0f, 1.9f);
                    DrawTaperedLash(g, midBr, cx - 12f, cyEye - hh * 0.94f, -7.5f, -5.0f, 1.6f);
                    DrawTaperedLash(g, greenBr, cx + 6f, cyEye - hh * 0.95f, 6.2f, -4.5f, 1.6f);
                    DrawTaperedLash(g, greenBr, cx + 16f, cyEye - hh * 0.56f, 6.8f, -1.8f, 1.3f);
                }

                // Crisp thin olive-green outline around arch top
                using (Pen outline = new Pen(Color.FromArgb(190, 32, 74, 24), 1.0f))
                {
                    g.DrawBezier(outline, cx - hw - 10f, cyEye - 4.5f, cx - hw * 0.45f, cyEye - hh * 1.30f - 2f, cx + hw * 0.48f, cyEye - hh * 1.28f - 1f, cx + hw * 0.92f, cyEye + 1.5f);
                }
            }

            // Very delicate thin lower lid curve with 3 tiny lashes
            using (Pen low = new Pen(Color.FromArgb(155, 58, 72, 42), 1.1f))
            {
                low.StartCap = LineCap.Round; low.EndCap = LineCap.Round;
                g.DrawBezier(low, cx - 11f, cyEye + hh * 0.96f, cx - 1f, cyEye + hh * 1.12f, cx + 10f, cyEye + hh * 1.06f, cx + 16f, cyEye + hh * 0.86f);
                g.DrawLine(low, cx - 7f, cyEye + hh * 1.0f, cx - 9f, cyEye + hh * 1.0f + 3.2f);
                g.DrawLine(low, cx - 2f, cyEye + hh * 1.08f, cx - 3.5f, cyEye + hh * 1.08f + 3.4f);
                g.DrawLine(low, cx + 3f, cyEye + hh * 1.08f, cx + 2.5f, cyEye + hh * 1.08f + 3.0f);
            }
        }

        // 3) 💧 Teary Ocean Blue Emotional Anime Eye (Third-Right of Sketch — Animated Teardrop!)
        private static void DrawAnimeTeary(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy - 0.5f;
            float eyeW = 50f;
            float eyeH = 31f * openFactor;
            Color ink = Color.FromArgb(248, 28, 26, 28);

            // Emotional pleading tilted eyebrow (cleanly raised above lash wing!)
            float browLift = -lookY * 1.4f;
            using (Pen browHalo = new Pen(Color.FromArgb(115, 242, 247, 255), 4.0f))
            using (Pen brow = new Pen(Color.FromArgb(238, 32, 28, 30), 2.3f))
            {
                browHalo.StartCap = LineCap.Round; browHalo.EndCap = LineCap.Round;
                brow.StartCap = LineCap.Round; brow.EndCap = LineCap.Round;
                g.DrawBezier(browHalo, cx - 22f, cyEye - 20.5f + browLift, cx - 4f, cyEye - 24.5f + browLift, cx + 14f, cyEye - 26.0f + browLift, cx + 26f, cyEye - 27.2f + browLift);
                g.DrawBezier(brow, cx - 22f, cyEye - 20.5f + browLift, cx - 4f, cyEye - 24.5f + browLift, cx + 14f, cyEye - 26.0f + browLift, cx + 26f, cyEye - 27.2f + browLift);
            }

            if (eyeH < 3.6f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 2f, eyeW * 0.45f, ink, 3.2f, true, true);
                return;
            }

            float hw = eyeW / 2f;
            float hh = eyeH / 2f;

            using (GraphicsPath contour = new GraphicsPath())
            {
                contour.AddBezier(cx - hw, cyEye - 1f, cx - hw * 0.50f, cyEye - hh * 1.24f, cx + hw * 0.54f, cyEye - hh * 1.20f, cx + hw * 0.86f, cyEye + 4.5f);
                contour.AddBezier(cx + hw * 0.86f, cyEye + 4.5f, cx + hw * 0.40f, cyEye + hh * 1.18f, cx - hw * 0.52f, cyEye + hh * 1.18f, cx - hw, cyEye - 1f);
                contour.CloseFigure();

                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(250, 253, 255)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                float ix = cx + lookX * 5.4f + 2.0f;
                float iy = cyEye + 1.2f + lookY * 3.5f;
                float irX = 15.6f;
                float irY = 16.8f + (hovered ? 0.7f : 0f);

                Color topNavy = BlendColor(ControlPaint.Dark(irisColor, 0.58f), Color.FromArgb(8, 22, 92), 0.45f);
                Color midCobalt = BlendColor(irisColor, Color.FromArgb(14, 108, 228), 0.25f);
                Color botAqua = BlendColor(ControlPaint.Light(irisColor, 0.65f), Color.FromArgb(98, 228, 255), 0.45f);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - irX, iy - irY, irX * 2f, irY * 2f);
                    using (LinearGradientBrush ig = new LinearGradientBrush(
                        new PointF(ix, iy - irY), new PointF(ix, iy + irY), topNavy, botAqua))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { topNavy, midCobalt, botAqua };
                        cb.Positions = new float[] { 0f, 0.55f, 1f };
                        ig.InterpolationColors = cb;
                        g.FillPath(ig, ip);
                    }

                    Region iClip = g.Clip;
                    g.SetClip(ip, CombineMode.Intersect);

                    // Deep dark expressive pupil dome
                    using (SolidBrush pBr = new SolidBrush(Color.FromArgb(245, 10, 18, 48)))
                    {
                        g.FillEllipse(pBr, ix - 8.8f, iy - 9.2f, 17.6f, 16.2f);
                    }
                    // Luminous lower watery aqua crescent wave
                    using (SolidBrush waveBr = new SolidBrush(Color.FromArgb(215, 118, 232, 255)))
                    {
                        g.FillEllipse(waveBr, ix - 11.8f, iy + 5.2f, 23.6f, 9.8f);
                    }

                    // Iconic huge wet white glossy anime catchlight + smaller glassy bubbles!
                    using (SolidBrush hi = new SolidBrush(Color.FromArgb(252, 255, 255, 255)))
                    {
                        g.FillEllipse(hi, ix - 2.0f, iy - 12.2f, 13.0f, 12.0f);
                        g.FillEllipse(hi, ix - 11.5f, iy - 6.0f, 6.2f, 6.0f);
                        g.FillEllipse(hi, ix - 9.5f, iy + 5.5f, 4.0f, 3.6f);
                        g.FillEllipse(hi, ix + 5.8f, iy + 2.8f, 2.8f, 2.6f);
                    }

                    g.Clip = iClip;
                    using (Pen irisRim = new Pen(topNavy, 1.5f))
                    {
                        g.DrawPath(irisRim, ip);
                    }
                }

                g.Clip = oldClip;
            }

            // Thick sweeping dark lash arch with sharp feathered wing lashes on the left!
            using (GraphicsPath upperLash = new GraphicsPath())
            {
                upperLash.AddBezier(cx - hw - 10f, cyEye - 7.5f, cx - hw * 0.45f, cyEye - hh * 1.32f - 4.0f, cx + hw * 0.50f, cyEye - hh * 1.24f - 2.5f, cx + hw * 0.90f, cyEye + 2.0f);
                upperLash.AddBezier(cx + hw * 0.90f, cyEye + 2.0f, cx + hw * 0.42f, cyEye - hh * 0.95f + 1.5f, cx - hw * 0.36f, cyEye - hh * 0.98f + 1.5f, cx - hw, cyEye - 0.5f);
                upperLash.CloseFigure();
                using (SolidBrush lb = new SolidBrush(ink))
                {
                    g.FillPath(lb, upperLash);
                    DrawTaperedLash(g, lb, cx - hw + 2f, cyEye - 4f, -12.5f, -5.5f, 2.4f);
                    DrawTaperedLash(g, lb, cx - hw + 5f, cyEye - 8f, -10.5f, -8.8f, 1.8f);
                    DrawTaperedLash(g, lb, cx - hw + 10f, cyEye - 11f, -6.5f, -8.5f, 1.4f);
                }
            }

            // Subtle lower rim + 3 tiny lashes
            using (Pen lowLid = new Pen(Color.FromArgb(200, 38, 36, 40), 1.3f))
            {
                lowLid.StartCap = LineCap.Round; lowLid.EndCap = LineCap.Round;
                g.DrawBezier(lowLid, cx - 10f, cyEye + hh * 0.96f, cx + 2f, cyEye + hh * 1.14f, cx + 12f, cyEye + hh * 1.06f, cx + 18f, cyEye + hh * 0.80f);
            }

            // SIGNATURE SHIMMERING TEAR POOL & ANIMATED DRIPPING TEARDROP!
            using (LinearGradientBrush poolGrad = new LinearGradientBrush(
                new PointF(cx - 14f, cyEye + hh * 0.72f), new PointF(cx + 12f, cyEye + hh * 1.24f),
                Color.FromArgb(205, 165, 238, 255), Color.FromArgb(145, 92, 208, 250)))
            {
                g.FillEllipse(poolGrad, cx - 13f, cyEye + hh * 0.70f, 27f, 6.2f);
            }
            using (Pen tearGlint = new Pen(Color.FromArgb(230, 255, 255, 255), 1.15f))
            {
                tearGlint.StartCap = LineCap.Round; tearGlint.EndCap = LineCap.Round;
                g.DrawArc(tearGlint, cx - 10f, cyEye + hh * 0.76f, 20f, 3.6f, 10, 145);
            }

            // Animated swelling glistening teardrop falling smoothly from lower-left corner!
            float dropCycle = (float)((phase * 0.42) % 1.0);
            float dropY = cyEye + hh * 0.92f + dropCycle * 6.5f;
            float dropScale = 0.72f + 0.28f * (float)Math.Sin(dropCycle * Math.PI);
            float dropAlpha = dropCycle < 0.82f ? 1f : (1f - (dropCycle - 0.82f) / 0.18f);
            float dx = cx - 9.5f;
            using (GraphicsPath dropPath = new GraphicsPath())
            {
                dropPath.AddBezier(dx, dropY - 4.8f * dropScale, dx + 4.2f * dropScale, dropY + 0.5f, dx + 3.6f * dropScale, dropY + 5.8f * dropScale, dx, dropY + 6.2f * dropScale);
                dropPath.AddBezier(dx, dropY + 6.2f * dropScale, dx - 3.6f * dropScale, dropY + 5.8f * dropScale, dx - 4.2f * dropScale, dropY + 0.5f, dx, dropY - 4.8f * dropScale);
                dropPath.CloseFigure();
                using (SolidBrush db = new SolidBrush(Color.FromArgb((int)(185 * dropAlpha), 160, 232, 255)))
                using (Pen dr = new Pen(Color.FromArgb((int)(195 * dropAlpha), 112, 202, 240), 0.9f))
                using (SolidBrush dg = new SolidBrush(Color.FromArgb((int)(240 * dropAlpha), 255, 255, 255)))
                {
                    g.FillPath(db, dropPath);
                    g.DrawPath(dr, dropPath);
                    g.FillEllipse(dg, dx - 1.3f * dropScale, dropY + 1.2f * dropScale, 2.0f * dropScale, 2.6f * dropScale);
                }
            }
        }

        // 4) 🍋 Citrus Split-Tone Side Anime Eye (Bottom-Right of Sketch)
        private static void DrawAnimeCitrus(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy + 2.5f;
            float eyeW = 42f;
            float eyeH = 31f * openFactor;
            Color ink = Color.FromArgb(245, 28, 30, 26);

            // Delicate arched eyebrow closely above lid
            float browLift = -lookY * 1.2f;
            using (Pen browHalo = new Pen(Color.FromArgb(115, 246, 252, 238), 3.2f))
            using (Pen brow = new Pen(Color.FromArgb(235, 32, 32, 26), 1.65f))
            {
                browHalo.StartCap = LineCap.Round; browHalo.EndCap = LineCap.Round;
                brow.StartCap = LineCap.Round; brow.EndCap = LineCap.Round;
                g.DrawBezier(browHalo, cx - 22f, cyEye - 14.5f + browLift, cx - 6f, cyEye - 22.5f + browLift, cx + 10f, cyEye - 21.5f + browLift, cx + 21f, cyEye - 14f + browLift);
                g.DrawBezier(brow, cx - 22f, cyEye - 14.5f + browLift, cx - 6f, cyEye - 22.5f + browLift, cx + 10f, cyEye - 21.5f + browLift, cx + 21f, cyEye - 14f + browLift);
            }

            if (eyeH < 3.6f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 2f, eyeW * 0.45f, ink, 2.8f, true, true);
                return;
            }

            float hw = eyeW / 2f;
            float hh = eyeH / 2f;

            using (GraphicsPath contour = new GraphicsPath())
            {
                contour.AddBezier(cx - hw, cyEye - 0.5f, cx - hw * 0.55f, cyEye - hh * 1.22f, cx + hw * 0.55f, cyEye - hh * 1.22f, cx + hw * 0.85f, cyEye + 4.5f);
                contour.AddBezier(cx + hw * 0.85f, cyEye + 4.5f, cx + hw * 0.42f, cyEye + hh * 1.15f, cx - hw * 0.46f, cyEye + hh * 1.15f, cx - hw, cyEye - 0.5f);
                contour.CloseFigure();

                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(252, 254, 248)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                // Tall side-angled split-tone lime green & bright sunny yellow iris!
                float ix = cx + 2.2f + lookX * 4.2f;
                float iy = cyEye + 1.4f + lookY * 3.4f;
                float irX = 12.6f;
                float irY = 16.5f + (hovered ? 0.6f : 0f);

                Color greenEdge = BlendColor(ControlPaint.Dark(irisColor, 0.25f), Color.FromArgb(66, 224, 34), 0.35f);
                Color lemonCore = BlendColor(ControlPaint.Light(irisColor, 0.62f), Color.FromArgb(245, 252, 52), 0.55f);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - irX, iy - irY, irX * 2f, irY * 2f);
                    using (LinearGradientBrush ig = new LinearGradientBrush(
                        new PointF(ix - irX, iy), new PointF(ix + irX, iy + 6f), greenEdge, lemonCore))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { greenEdge, BlendColor(greenEdge, lemonCore, 0.42f), lemonCore };
                        cb.Positions = new float[] { 0f, 0.42f, 1f };
                        ig.InterpolationColors = cb;
                        g.FillPath(ig, ip);
                    }

                    Region iClip = g.Clip;
                    g.SetClip(ip, CombineMode.Intersect);

                    // Top glowing yellow-lime highlights & crisp white specular dots
                    using (SolidBrush shine = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
                    {
                        g.FillEllipse(shine, ix - 4.5f, iy - 13.5f, 8.8f, 8.4f);
                        g.FillEllipse(shine, ix + 3.0f, iy + 6.0f, 3.6f, 3.4f);
                    }
                    // Iconic pale-yellow glow crescent inside bottom
                    using (SolidBrush glowBot = new SolidBrush(Color.FromArgb(140, 255, 255, 195)))
                    {
                        g.FillEllipse(glowBot, ix - 8f, iy + 6.5f, 17f, 9f);
                    }

                    g.Clip = iClip;
                    using (Pen rim = new Pen(Color.FromArgb(215, 74, 152, 30), 1.3f))
                    {
                        g.DrawPath(rim, ip);
                    }

                    // SIGNATURE cute semicircular white notch indent on the lower-left edge of the iris!
                    using (SolidBrush notchFill = new SolidBrush(Color.FromArgb(252, 254, 248)))
                    using (Pen notchRim = new Pen(Color.FromArgb(200, 74, 152, 30), 1.15f))
                    {
                        g.FillEllipse(notchFill, ix - irX - 3.6f, iy + 0.8f, 8.2f, 8.2f);
                        g.DrawArc(notchRim, ix - irX - 3.6f, iy + 0.8f, 8.2f, 8.2f, -68f, 145f);
                    }
                }

                g.Clip = oldClip;
            }

            // Crisp curved black upper lash band + 2 sharp winged left flicks
            using (GraphicsPath lash = new GraphicsPath())
            {
                lash.AddBezier(cx - hw - 8f, cyEye - 5.5f, cx - hw * 0.45f, cyEye - hh * 1.28f - 2.6f, cx + hw * 0.55f, cyEye - hh * 1.22f - 2.2f, cx + hw * 0.88f, cyEye + 2.0f);
                lash.AddBezier(cx + hw * 0.88f, cyEye + 2.0f, cx + hw * 0.42f, cyEye - hh * 0.94f + 1.2f, cx - hw * 0.40f, cyEye - hh * 0.96f + 1.2f, cx - hw + 0.5f, cyEye + 0.5f);
                lash.CloseFigure();
                using (SolidBrush lb = new SolidBrush(ink))
                {
                    g.FillPath(lb, lash);
                    DrawTaperedLash(g, lb, cx - hw + 1.5f, cyEye - 3.5f, -10.5f, -5.0f, 1.9f);
                    DrawTaperedLash(g, lb, cx - hw + 5.5f, cyEye - 7.5f, -7.2f, -6.5f, 1.3f);
                }
            }
            using (Pen low = new Pen(Color.FromArgb(190, 46, 48, 40), 1.1f))
            {
                low.StartCap = LineCap.Round; low.EndCap = LineCap.Round;
                g.DrawBezier(low, cx - 8f, cyEye + hh * 0.95f, cx + 2f, cyEye + hh * 1.08f, cx + 10f, cyEye + hh * 1.0f, cx + 15f, cyEye + hh * 0.72f);
            }
        }

        // 5) ⚔️ Sharp Stoic Cool-Blue Shonen Anime Eye (Top-Left of Sketch)
        private static void DrawAnimeStoic(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy + 3.2f;
            float eyeW = 60f;
            float eyeH = 19.0f * openFactor;
            Color ink = Color.FromArgb(250, 20, 22, 26);

            // Re-sculpted sharp intense shonen eyebrow: inner (LEFT = nose bridge) dips confidently low,
            // outer (RIGHT = temple) sweeps cleanly upward with smooth anatomical taper & subtle halo underneath!
            float browDrop = lookY * 1.1f;
            using (GraphicsPath brow = new GraphicsPath())
            {
                brow.AddBezier(cx - 31f, cyEye - 12.6f + browDrop, cx - 15f, cyEye - 16.4f + browDrop, cx + 8f, cyEye - 18.2f + browDrop, cx + 31f, cyEye - 16.6f + browDrop);
                brow.AddBezier(cx + 31f, cyEye - 16.6f + browDrop, cx + 10f, cyEye - 15.6f + browDrop, cx - 13f, cyEye - 13.0f + browDrop, cx - 28f, cyEye - 9.2f + browDrop);
                brow.CloseFigure();
                using (Pen bHalo = new Pen(Color.FromArgb(88, 240, 246, 255), 3.2f))
                using (SolidBrush br = new SolidBrush(ink))
                {
                    bHalo.LineJoin = LineJoin.Round;
                    g.DrawPath(bHalo, brow);
                    g.FillPath(br, brow);
                }
            }

            if (eyeH < 3.0f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 1f, eyeW * 0.48f, ink, 2.8f, false, false);
                return;
            }

            float hw = eyeW / 2f;
            float hh = eyeH / 2f;

            using (GraphicsPath contour = new GraphicsPath())
            {
                // Sleek flat-angled cool shonen eye aperture (inner nose corner lower left, outer corner higher right)
                contour.AddBezier(cx - hw, cyEye - 0.8f, cx - hw * 0.35f, cyEye - hh * 1.14f, cx + hw * 0.50f, cyEye - hh * 1.06f, cx + hw, cyEye - 3.6f);
                contour.AddBezier(cx + hw, cyEye - 3.6f, cx + hw * 0.65f, cyEye + hh * 1.24f, cx - hw * 0.35f, cyEye + hh * 1.20f, cx - hw, cyEye - 0.8f);
                contour.CloseFigure();

                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(248, 250, 254)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                // Piercing deep royal-blue iris tucked partially beneath heavy upper lid!
                float ix = cx - 2.0f + lookX * 9.5f;
                float iy = cyEye - 1.0f + lookY * 2.8f;
                float ir = 11.4f + (hovered ? 0.5f : 0f);

                Color topNavy = BlendColor(ControlPaint.Dark(irisColor, 0.52f), Color.FromArgb(12, 34, 92), 0.35f);
                Color midBlue = BlendColor(irisColor, Color.FromArgb(28, 108, 212), 0.25f);
                Color botSky = BlendColor(ControlPaint.Light(irisColor, 0.60f), Color.FromArgb(118, 206, 255), 0.35f);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - ir, iy - ir, ir * 2f, ir * 2f);
                    using (LinearGradientBrush ig = new LinearGradientBrush(
                        new PointF(ix, iy - ir), new PointF(ix, iy + ir), topNavy, botSky))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { topNavy, midBlue, botSky };
                        cb.Positions = new float[] { 0f, 0.55f, 1f };
                        ig.InterpolationColors = cb;
                        g.FillPath(ig, ip);
                    }

                    Region iClip = g.Clip;
                    g.SetClip(ip, CombineMode.Intersect);

                    // Luminous cool lower crescent reflection
                    using (SolidBrush arc = new SolidBrush(Color.FromArgb(175, 138, 218, 255)))
                    {
                        g.FillEllipse(arc, ix - ir * 0.72f, iy + ir * 0.28f, ir * 1.44f, ir * 0.76f);
                    }
                    // Focused dark pupil center
                    using (SolidBrush pBr = new SolidBrush(Color.FromArgb(245, 8, 14, 34)))
                    {
                        g.FillEllipse(pBr, ix - 4.6f, iy - 4.6f, 9.2f, 9.2f);
                    }
                    // Crisp small white glint
                    using (SolidBrush hi = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
                    {
                        g.FillEllipse(hi, ix + 3.2f, iy - 2.6f, 3.2f, 3.2f);
                        g.FillEllipse(hi, ix - 4.8f, iy + 3.2f, 1.9f, 1.8f);
                    }

                    g.Clip = iClip;
                    using (Pen iRim = new Pen(topNavy, 1.45f))
                    {
                        g.DrawPath(iRim, ip);
                    }
                }

                // Crisp upper lid cast shadow across sclera & top of iris
                using (LinearGradientBrush sh = new LinearGradientBrush(
                    new PointF(cx, cyEye - hh - 2f), new PointF(cx, cyEye - hh + 8f),
                    Color.FromArgb(88, 12, 16, 28), Color.FromArgb(0, 12, 16, 28)))
                {
                    g.FillRectangle(sh, cx - hw - 2f, cyEye - hh - 2f, eyeW + 4f, 10f);
                }

                g.Clip = oldClip;
            }

            // Bold tapered heavy shonen upper lid + clean crisp tapered lower lid!
            using (GraphicsPath upper = new GraphicsPath())
            {
                upper.AddBezier(cx - hw - 1.5f, cyEye + 0.0f, cx - hw * 0.35f, cyEye - hh * 1.25f - 2.0f, cx + hw * 0.52f, cyEye - hh * 1.16f - 1.8f, cx + hw + 2.8f, cyEye - 4.4f);
                upper.AddBezier(cx + hw + 2.8f, cyEye - 4.4f, cx + hw * 0.52f, cyEye - hh * 0.90f + 1.0f, cx - hw * 0.32f, cyEye - hh * 0.92f + 1.2f, cx - hw + 1.5f, cyEye + 0.8f);
                upper.CloseFigure();
                using (SolidBrush ub = new SolidBrush(ink))
                {
                    g.FillPath(ub, upper);
                }
            }
            using (Pen lower = new Pen(Color.FromArgb(228, 22, 24, 28), 1.85f))
            {
                lower.StartCap = LineCap.Round; lower.EndCap = LineCap.Round;
                g.DrawBezier(lower, cx - hw * 0.62f, cyEye + hh * 0.86f, cx + hw * 0.16f, cyEye + hh * 1.12f, cx + hw * 0.68f, cyEye + hh * 0.72f, cx + hw, cyEye - 3.6f);
            }
        }

        // 6) 🔥 Sunset Fierce Crimson & Golden-Rim Narrow Anime Eye (Middle-Left of Sketch)
        private static void DrawAnimeSunset(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy + 3.0f;
            float eyeW = 64f;
            float eyeH = 16.5f * openFactor;
            Color ink = Color.FromArgb(248, 28, 24, 24);

            // Signature minimal double parallel thin crease + crisp sharp brow line (inner left slightly lower, outer right lifted!)
            float browLift = -lookY * 1.1f;
            using (Pen browHalo = new Pen(Color.FromArgb(84, 255, 248, 238), 3.4f))
            using (Pen brow = new Pen(Color.FromArgb(242, 28, 24, 22), 2.05f))
            using (Pen crease = new Pen(Color.FromArgb(165, 58, 52, 48), 1.05f))
            {
                browHalo.StartCap = LineCap.Round; browHalo.EndCap = LineCap.Round;
                brow.StartCap = LineCap.Round; brow.EndCap = LineCap.Round;
                crease.StartCap = LineCap.Round; crease.EndCap = LineCap.Round;
                g.DrawBezier(browHalo, cx - 30f, cyEye - 13.8f + browLift, cx - 8f, cyEye - 16.0f + browLift, cx + 12f, cyEye - 17.6f + browLift, cx + 29f, cyEye - 17.4f + browLift);
                g.DrawBezier(brow, cx - 30f, cyEye - 13.8f + browLift, cx - 8f, cyEye - 16.0f + browLift, cx + 12f, cyEye - 17.6f + browLift, cx + 29f, cyEye - 17.4f + browLift);
                g.DrawBezier(crease, cx - 30f, cyEye - 9.2f + browLift, cx - 10f, cyEye - 11.4f + browLift, cx + 10f, cyEye - 11.4f + browLift, cx + 29f, cyEye - 8.6f + browLift);
                g.DrawLine(crease, cx - 21f, cyEye - 6.2f + browLift, cx - 10f, cyEye - 6.7f + browLift);
            }

            if (eyeH < 2.8f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 1f, eyeW * 0.48f, ink, 2.4f, false, false);
                return;
            }

            float hw = eyeW / 2f;
            float hh = eyeH / 2f;

            using (GraphicsPath contour = new GraphicsPath())
            {
                // Calm razor-sharp flat-top narrow aperture
                contour.AddBezier(cx - hw, cyEye + 0.5f, cx - hw * 0.35f, cyEye - hh * 0.98f, cx + hw * 0.48f, cyEye - hh * 1.02f, cx + hw, cyEye - 2.0f);
                contour.AddBezier(cx + hw, cyEye - 2.0f, cx + hw * 0.55f, cyEye + hh * 1.32f, cx - hw * 0.42f, cyEye + hh * 1.32f, cx - hw, cyEye + 0.5f);
                contour.CloseFigure();

                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(250, 250, 248)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                // Vivid fiery Crimson Core surrounded by glowing Golden-Yellow Outer Ring!
                float ix = cx - 4.0f + lookX * 9.5f;
                float iy = cyEye - 0.5f + lookY * 2.5f;
                float ir = 11.2f + (hovered ? 0.6f : 0f);

                Color coreRed = BlendColor(irisColor, Color.FromArgb(236, 46, 20), 0.38f);
                Color outerGold = Color.FromArgb(255, 244, 210, 18);
                Color midAmber = Color.FromArgb(255, 255, 134, 14);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - ir, iy - ir, ir * 2f, ir * 2f);
                    using (PathGradientBrush pg = new PathGradientBrush(ip))
                    {
                        pg.CenterColor = coreRed;
                        pg.SurroundColors = new Color[] { outerGold };
                        ColorBlend cb = new ColorBlend(4);
                        cb.Colors = new Color[] { outerGold, midAmber, coreRed, coreRed };
                        cb.Positions = new float[] { 0f, 0.36f, 0.60f, 1f };
                        pg.InterpolationColors = cb;
                        g.FillPath(pg, ip);
                    }

                    // Fiery crimson center core + tiny deep pupil
                    using (SolidBrush pCore = new SolidBrush(Color.FromArgb(245, 128, 12, 8)))
                    using (SolidBrush glintDot = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
                    using (Pen glintRim = new Pen(Color.FromArgb(180, 165, 58, 12), 0.9f))
                    {
                        g.FillEllipse(pCore, ix - 3.0f, iy - 3.0f, 6.0f, 6.0f);
                        // Signature glossy white bubble straddling the outer right iris edge!
                        float gx = ix + ir * 0.68f;
                        float gy = iy - 2.6f;
                        g.FillEllipse(glintDot, gx - 2.9f, gy - 2.9f, 5.8f, 5.8f);
                        g.DrawEllipse(glintRim, gx - 2.9f, gy - 2.9f, 5.8f, 5.8f);
                    }

                    using (Pen rim = new Pen(Color.FromArgb(215, 208, 124, 12), 1.35f))
                    {
                        g.DrawPath(rim, ip);
                    }
                }

                g.Clip = oldClip;
            }

            // Sharp straight upper lid & crisp delicate lower curve + inner corner lash tick
            using (Pen upper = new Pen(ink, 2.35f))
            using (Pen lower = new Pen(Color.FromArgb(220, 42, 38, 36), 1.35f))
            {
                upper.StartCap = LineCap.Round; upper.EndCap = LineCap.Round;
                lower.StartCap = LineCap.Round; lower.EndCap = LineCap.Round;
                g.DrawBezier(upper, cx - hw - 1.5f, cyEye + 0.5f, cx - hw * 0.35f, cyEye - hh * 1.05f, cx + hw * 0.48f, cyEye - hh * 1.08f, cx + hw + 2.5f, cyEye - 2.0f);
                g.DrawBezier(lower, cx - hw * 0.85f, cyEye + hh * 0.88f, cx - hw * 0.2f, cyEye + hh * 1.32f, cx + hw * 0.55f, cyEye + hh * 1.15f, cx + hw, cyEye - 2.0f);
                // Tiny left corner downward wing tick
                g.DrawLine(upper, cx - hw + 0.5f, cyEye + 0.5f, cx - hw + 2.5f, cyEye + 3.2f);
            }
        }

        // 7) 🍯 Warm Honey Amber Heart-Catchlight Anime Eye (Bottom-Left of Sketch)
        private static void DrawAnimeHoney(
            Graphics g, float cx, float cy, Color irisColor,
            float lookX, float lookY, float openFactor, bool hovered, float phase, float pulse)
        {
            float cyEye = cy + 2.5f;
            float eyeW = 54f;
            float eyeH = 36f * openFactor;
            Color ink = Color.FromArgb(248, 34, 22, 16);

            // Delicate thin arched eyelid crease floating above
            float creaseLift = -lookY * 1.4f;
            using (Pen crease = new Pen(Color.FromArgb(170, 86, 56, 40), 1.05f))
            {
                crease.StartCap = LineCap.Round; crease.EndCap = LineCap.Round;
                g.DrawBezier(crease, cx - 26f, cyEye - 10f + creaseLift, cx - 10f, cyEye - 26.5f + creaseLift, cx + 10f, cyEye - 26.5f + creaseLift, cx + 24f, cyEye - 12f + creaseLift);
            }

            if (eyeH < 3.6f)
            {
                DrawAnimeClosedArc(g, cx, cyEye + 2f, eyeW * 0.46f, ink, 3.2f, true, false);
                return;
            }

            float hw = eyeW / 2f;
            float hh = eyeH / 2f;

            using (GraphicsPath contour = new GraphicsPath())
            {
                // Lush wide-open rounded doe/shoujo eye!
                contour.AddBezier(cx - hw, cyEye + 4.5f, cx - hw * 0.62f, cyEye - hh * 1.28f, cx + hw * 0.62f, cyEye - hh * 1.28f, cx + hw, cyEye + 2.0f);
                contour.AddBezier(cx + hw, cyEye + 2.0f, cx + hw * 0.56f, cyEye + hh * 1.18f, cx - hw * 0.56f, cyEye + hh * 1.18f, cx - hw, cyEye + 4.5f);
                contour.CloseFigure();

                using (SolidBrush sclera = new SolidBrush(Color.FromArgb(253, 251, 248)))
                {
                    g.FillPath(sclera, contour);
                }

                Region oldClip = g.Clip;
                g.SetClip(contour, CombineMode.Intersect);

                float ix = cx - 1.5f + lookX * 5.6f;
                float iy = cyEye + 1.0f + lookY * 3.8f;
                float irX = 16.5f;
                float irY = 17.8f + (hovered ? 0.7f : 0f);

                Color topBrown = BlendColor(ControlPaint.Dark(irisColor, 0.55f), Color.FromArgb(72, 34, 12), 0.35f);
                Color midAmber = BlendColor(irisColor, Color.FromArgb(182, 108, 42), 0.25f);
                Color botCream = BlendColor(ControlPaint.Light(irisColor, 0.68f), Color.FromArgb(248, 204, 148), 0.45f);

                using (GraphicsPath ip = new GraphicsPath())
                {
                    ip.AddEllipse(ix - irX, iy - irY, irX * 2f, irY * 2f);
                    using (LinearGradientBrush ig = new LinearGradientBrush(
                        new PointF(ix, iy - irY), new PointF(ix, iy + irY), topBrown, botCream))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { topBrown, midAmber, botCream };
                        cb.Positions = new float[] { 0f, 0.58f, 1f };
                        ig.InterpolationColors = cb;
                        g.FillPath(ig, ip);
                    }

                    Region iClip = g.Clip;
                    g.SetClip(ip, CombineMode.Intersect);

                    // Warm watercolor concentric shading & chestnut dome pupil
                    using (SolidBrush darkDome = new SolidBrush(Color.FromArgb(175, 58, 26, 8)))
                    {
                        g.FillEllipse(darkDome, ix - 9.0f, iy - 9.5f, 18.0f, 16.5f);
                    }
                    // Luminous warm peach-honey lower scalloped crescent!
                    using (SolidBrush peachArc = new SolidBrush(Color.FromArgb(170, 252, 224, 184)))
                    {
                        g.FillEllipse(peachArc, ix - 13.5f, iy + 5.8f, 27.0f, 12.2f);
                    }

                    // Large glossy white circular catchlight on upper-left!
                    using (SolidBrush whiteHi = new SolidBrush(Color.FromArgb(252, 255, 255, 255)))
                    {
                        g.FillEllipse(whiteHi, ix - 12.8f, iy - 10.6f, 11.4f, 11.4f);
                        g.FillEllipse(whiteHi, ix + 5.5f, iy + 5.2f, 3.0f, 2.8f);
                    }

                    // SIGNATURE cute tiny cream-peach HEART catchlight nestled cleanly inside upper-right!
                    float hx = ix + 7.6f;
                    float hy = iy - 7.4f + (float)Math.Sin(phase * 2.2) * 0.4f;
                    float hs = 1.0f + 0.08f * pulse;
                    using (SolidBrush heartBr = new SolidBrush(Color.FromArgb(240, 252, 232, 206)))
                    {
                        g.FillEllipse(heartBr, hx - 2.6f * hs, hy - 1.8f * hs, 3.1f * hs, 3.0f * hs);
                        g.FillEllipse(heartBr, hx - 0.5f * hs, hy - 1.8f * hs, 3.1f * hs, 3.0f * hs);
                        g.FillPolygon(heartBr, new PointF[]
                        {
                            new PointF(hx - 2.5f * hs, hy - 0.1f * hs),
                            new PointF(hx + 2.5f * hs, hy - 0.1f * hs),
                            new PointF(hx, hy + 3.2f * hs)
                        });
                    }

                    g.Clip = iClip;
                    using (Pen rim = new Pen(Color.FromArgb(225, 68, 34, 14), 1.45f))
                    {
                        g.DrawPath(rim, ip);
                    }
                }

                g.Clip = oldClip;
            }

            // Bold smooth rounded dark-brown upper lash arch + delicate wispy outer lashes on right!
            using (GraphicsPath upperLash = new GraphicsPath())
            {
                upperLash.AddBezier(cx - hw - 1.5f, cyEye + 4.8f, cx - hw * 0.62f, cyEye - hh * 1.38f - 2.5f, cx + hw * 0.62f, cyEye - hh * 1.34f - 2.5f, cx + hw + 1.5f, cyEye + 2.8f);
                upperLash.AddBezier(cx + hw + 1.5f, cyEye + 2.8f, cx + hw * 0.56f, cyEye - hh * 1.06f + 0.8f, cx - hw * 0.56f, cyEye - hh * 1.10f + 0.8f, cx - hw + 0.8f, cyEye + 5.2f);
                upperLash.CloseFigure();
                using (SolidBrush lb = new SolidBrush(ink))
                {
                    g.FillPath(lb, upperLash);
                }
            }
            // Fine wispy shoujo outer eyelashes curving gracefully outward right & lower-left ticks
            using (Pen wisp = new Pen(ink, 1.05f))
            {
                wisp.StartCap = LineCap.Round; wisp.EndCap = LineCap.Round;
                g.DrawBezier(wisp, cx + 10f, cyEye - hh * 1.08f, cx + 14f, cyEye - hh * 1.25f - 2f, cx + 18f, cyEye - hh * 1.30f - 3f, cx + 22f, cyEye - hh * 1.24f - 3f);
                g.DrawBezier(wisp, cx + 16f, cyEye - hh * 0.86f, cx + 21f, cyEye - hh * 1.02f - 1f, cx + 25f, cyEye - hh * 1.06f - 1f, cx + 29f, cyEye - hh * 0.96f);
                g.DrawBezier(wisp, cx + 22f, cyEye - hh * 0.45f, cx + 26f, cyEye - hh * 0.55f, cx + 29f, cyEye - hh * 0.52f, cx + 31.5f, cyEye - hh * 0.40f);
            }

            // Crisp curved lower lid hugging bottom of iris + 3 delicate tiny lashes on left
            using (Pen low = new Pen(ink, 2.0f))
            using (Pen lowTick = new Pen(ink, 0.95f))
            {
                low.StartCap = LineCap.Round; low.EndCap = LineCap.Round;
                lowTick.StartCap = LineCap.Round; lowTick.EndCap = LineCap.Round;
                g.DrawBezier(low, cx - 18f, cyEye + hh * 0.86f, cx - 6f, cyEye + hh * 1.18f, cx + 10f, cyEye + hh * 1.12f, cx + 20f, cyEye + hh * 0.72f);
                g.DrawLine(lowTick, cx - 13f, cyEye + hh * 0.98f, cx - 15.5f, cyEye + hh * 0.98f + 3.6f);
                g.DrawLine(lowTick, cx - 8f, cyEye + hh * 1.08f, cx - 10f, cyEye + hh * 1.08f + 4.0f);
                g.DrawLine(lowTick, cx - 3f, cyEye + hh * 1.12f, cx - 4.2f, cyEye + hh * 1.12f + 3.4f);
            }
        }

        private static void DrawFloatingAmbientShadow(Graphics g, float cx, float cy, string shape, Color irisColor, bool hovered, float pulse)
        {
            // Multi-pass soft per-pixel shadow so the Eye floats naturally in 3D space over any wallpaper
            Color auraBase = Color.FromArgb(0, 0, 0);
            int baseAlpha = 26;
            if (shape == "horror") { auraBase = Color.FromArgb(38, 4, 8); baseAlpha = 42; }
            else if (shape == "cute") { auraBase = Color.FromArgb(55, 18, 36); baseAlpha = 24; }
            else if (shape == "galaxy" || shape == "diamond" || shape == "cyber" || shape == "phoenix")
            {
                auraBase = ControlPaint.Dark(irisColor, 0.55f);
                baseAlpha = (int)(26 + 14 * pulse);
            }

            for (int layer = 3; layer >= 1; layer--)
            {
                float rx = 34f + layer * 4.2f;
                float ry = 17f + layer * 2.8f;
                int a = Math.Max(4, (baseAlpha / layer) + (hovered ? 6 : 0));
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(Math.Min(90, a), auraBase)))
                {
                    g.FillEllipse(sb, cx - rx, cy - ry + 1.5f, rx * 2f, ry * 2f);
                }
            }
        }

        private static void DrawClosedEyelidWithRestingLashes(Graphics g, string shape, float cx, float cy, float eyeW, Color irisColor)
        {
            Color lidCol = shape == "masonic" ? Color.FromArgb(245, 200, 80)
                : (shape == "falcon" ? Color.FromArgb(228, 178, 52)
                : (shape == "horror" ? Color.FromArgb(145, 28, 34)
                : ((shape == "cyber" || shape == "phoenix" || shape == "galaxy" || shape == "diamond") ? irisColor : Color.FromArgb(58, 46, 48))));

            float hw = eyeW / 2f;
            using (Pen closedShadow = new Pen(Color.FromArgb(85, 15, 10, 14), 3.4f))
            using (Pen closedLid = new Pen(lidCol, 2.2f))
            {
                closedShadow.StartCap = LineCap.Round; closedShadow.EndCap = LineCap.Round;
                closedLid.StartCap = LineCap.Round; closedLid.EndCap = LineCap.Round;
                g.DrawBezier(closedShadow, cx - hw, cy + 1f, cx - hw * 0.45f, cy + 6.5f, cx + hw * 0.45f, cy + 6.5f, cx + hw, cy + 1f);
                g.DrawBezier(closedLid, cx - hw, cy, cx - hw * 0.45f, cy + 5.2f, cx + hw * 0.45f, cy + 5.2f, cx + hw, cy);
            }

            // Downward-resting eyelashes during blink for lifelike realism!
            if (shape == "real_human" || shape == "human" || shape == "cute" || shape == "cat" || shape == "diamond")
            {
                Color lashCol = shape == "diamond" ? Color.FromArgb(220, 225, 240, 255) : Color.FromArgb(215, 20, 16, 22);
                using (Pen restLash = new Pen(lashCol, 1.35f))
                {
                    restLash.EndCap = LineCap.Round;
                    int count = shape == "real_human" ? 11 : 8;
                    for (int i = 0; i < count; i++)
                    {
                        float t = (i + 0.5f) / count;
                        float lx = cx - hw * 0.82f + t * (eyeW * 0.82f);
                        float dip = (float)Math.Sin(t * Math.PI) * 4.2f;
                        float ly = cy + dip;
                        float fan = (t - 0.5f) * 7f;
                        g.DrawBezier(restLash, lx, ly, lx + fan * 0.4f, ly + 3.5f, lx + fan * 0.8f, ly + 5.5f, lx + fan, ly + 6.5f);
                    }
                }
            }
        }

        // -- Species Orbital Surroundings (5 New HD Species + 10 Upgraded Classics) --

        private static void DrawRealHumanOrbitalSkin(Graphics g, float cx, float cy, float lookY)
        {
            // Soft anatomical upper eyelid fold & warm dermal shading
            float creaseLift = -lookY * 1.3f;
            using (GraphicsPath socketGlow = new GraphicsPath())
            {
                socketGlow.AddEllipse(cx - 38f, cy - 21f, 76f, 42f);
                using (PathGradientBrush pgb = new PathGradientBrush(socketGlow))
                {
                    pgb.CenterColor = Color.FromArgb(62, 168, 122, 108);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, 168, 122, 108) };
                    g.FillPath(pgb, socketGlow);
                }
            }

            // Warm dermal upper-eyelid cushion volume so dark eyelashes stand out crisply even on dark backgrounds!
            using (GraphicsPath lidCushion = new GraphicsPath())
            {
                lidCushion.AddEllipse(cx - 34f, cy - 19f + creaseLift * 0.6f, 68f, 26f);
                using (PathGradientBrush lpb = new PathGradientBrush(lidCushion))
                {
                    lpb.CenterColor = Color.FromArgb(92, 206, 158, 140);
                    lpb.SurroundColors = new Color[] { Color.FromArgb(0, 175, 128, 112) };
                    g.FillPath(lpb, lidCushion);
                }
            }

            // Double-eyelid palpebral sulcus crease (shadow + subtle highlight edge)
            using (Pen sulcusShadow = new Pen(Color.FromArgb(115, 74, 46, 42), 2.1f))
            using (Pen sulcusCrisp = new Pen(Color.FromArgb(165, 52, 30, 28), 1.15f))
            using (Pen lidHighlight = new Pen(Color.FromArgb(55, 255, 232, 220), 1.2f))
            {
                sulcusShadow.StartCap = LineCap.Round; sulcusShadow.EndCap = LineCap.Round;
                sulcusCrisp.StartCap = LineCap.Round; sulcusCrisp.EndCap = LineCap.Round;

                g.DrawBezier(sulcusShadow,
                    cx - 33f, cy - 4f,
                    cx - 16f, cy - 22.5f + creaseLift,
                    cx + 15f, cy - 23f + creaseLift,
                    cx + 34f, cy - 5f);
                g.DrawBezier(sulcusCrisp,
                    cx - 32f, cy - 4.2f,
                    cx - 15f, cy - 21.8f + creaseLift,
                    cx + 15f, cy - 22.2f + creaseLift,
                    cx + 33f, cy - 5.2f);
                g.DrawBezier(lidHighlight,
                    cx - 26f, cy - 4f,
                    cx - 12f, cy - 19f + creaseLift,
                    cx + 12f, cy - 19f + creaseLift,
                    cx + 26f, cy - 4.5f);
            }

            // Subtle lower orbital tear-trough / aegyo-sal contour
            using (Pen lowerFold = new Pen(Color.FromArgb(62, 110, 72, 68), 1.2f))
            {
                lowerFold.StartCap = LineCap.Round; lowerFold.EndCap = LineCap.Round;
                g.DrawBezier(lowerFold, cx - 26f, cy + 11f, cx - 10f, cy + 19.5f, cx + 10f, cy + 19.5f, cx + 27f, cy + 10.5f);
            }
        }

        private static void DrawHorrorBruisedSocket(Graphics g, float cx, float cy, float pulse, float phase)
        {
            // Deep necrotic hollow eye-bags & pulsing dark blood aura
            using (GraphicsPath hollow = new GraphicsPath())
            {
                hollow.AddEllipse(cx - 42f, cy - 24f, 84f, 48f);
                using (PathGradientBrush pgb = new PathGradientBrush(hollow))
                {
                    pgb.CenterColor = Color.FromArgb((int)(145 + 35 * pulse), 48, 8, 16);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, 18, 4, 8) };
                    g.FillPath(pgb, hollow);
                }
            }

            // Dark sunken bruised creases & creeping shadow veins outside the lid
            using (Pen darkCrease = new Pen(Color.FromArgb(185, 22, 6, 12), 2.3f))
            using (Pen bloodSeep = new Pen(Color.FromArgb(135, 135, 12, 24), 1.15f))
            {
                darkCrease.StartCap = LineCap.Round; darkCrease.EndCap = LineCap.Round;
                bloodSeep.StartCap = LineCap.Round; bloodSeep.EndCap = LineCap.Round;

                g.DrawBezier(darkCrease, cx - 35f, cy - 6f, cx - 16f, cy - 24f, cx + 16f, cy - 24f, cx + 35f, cy - 6f);
                g.DrawBezier(darkCrease, cx - 32f, cy + 9f, cx - 14f, cy + 23f, cx + 14f, cy + 23f, cx + 32f, cy + 9f);

                // Dripping / creeping dark blood streaks below lower lid
                for (int i = -3; i <= 3; i++)
                {
                    float vx = cx + i * 7.5f;
                    float sway = (float)Math.Sin(phase * 2.0 + i) * 1.4f;
                    float dropLen = (i == 0 || Math.Abs(i) == 2) ? 7.5f : 4.8f;
                    g.DrawBezier(bloodSeep, vx, cy + 15f, vx + sway, cy + 15f + dropLen * 0.5f, vx - sway, cy + 15f + dropLen * 0.8f, vx + sway * 0.5f, cy + 15f + dropLen);
                }
            }
        }

        private static void DrawCuteBlushAndSparkles(Graphics g, float cx, float cy, Color accent, float pulse, float phase)
        {
            // Soft rosy kawaii cheek blush pads below outer corners
            foreach (int dir in new int[] { -1, 1 })
            {
                float bx = cx + dir * 24f;
                float by = cy + 14.5f;
                using (GraphicsPath blushPath = new GraphicsPath())
                {
                    blushPath.AddEllipse(bx - 13f, by - 6.5f, 26f, 13f);
                    using (PathGradientBrush pgb = new PathGradientBrush(blushPath))
                    {
                        pgb.CenterColor = Color.FromArgb(115, 255, 112, 156);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 112, 156) };
                        g.FillPath(pgb, blushPath);
                    }
                }
                // Cute anime diagonal blush ticks
                using (Pen tickPen = new Pen(Color.FromArgb(135, 255, 135, 175), 1.15f))
                {
                    tickPen.StartCap = LineCap.Round; tickPen.EndCap = LineCap.Round;
                    g.DrawLine(tickPen, bx - 3.5f, by + 1.8f, bx - 1.2f, by - 1.8f);
                    g.DrawLine(tickPen, bx + 1.0f, by + 1.8f, bx + 3.3f, by - 1.8f);
                }
            }

            // Soft doll upper lid crease
            using (Pen dollCrease = new Pen(Color.FromArgb(95, 175, 118, 125), 1.35f))
            {
                dollCrease.StartCap = LineCap.Round; dollCrease.EndCap = LineCap.Round;
                g.DrawBezier(dollCrease, cx - 26f, cy - 10f, cx - 12f, cy - 23.5f, cx + 12f, cy - 23.5f, cx + 26f, cy - 10f);
            }

            // Twinkling 4-point starlight sparkles floating outside upper corners
            float s1 = 2.6f + pulse * 1.1f;
            float s2 = 2.2f + (1f - pulse) * 1.0f;
            DrawFourPointStar(g, cx + 35f, cy - 13f, s1, Color.FromArgb(225, 255, 245, 190));
            DrawFourPointStar(g, cx - 34f, cy - 11f, s2, Color.FromArgb(200, ControlPaint.Light(accent, 0.55f)));
        }

        private static void DrawFalconPlumageAndBrow(Graphics g, float cx, float cy)
        {
            // Dense swept-back royal falcon micro-feathers around eye socket
            Color umber = Color.FromArgb(165, 92, 66, 46);
            Color cream = Color.FromArgb(145, 224, 206, 176);
            Color slate = Color.FromArgb(170, 48, 44, 42);

            using (Pen pUmber = new Pen(umber, 1.7f))
            using (Pen pCream = new Pen(cream, 1.25f))
            using (Pen pSlate = new Pen(slate, 1.4f))
            {
                pUmber.EndCap = LineCap.Round; pCream.EndCap = LineCap.Round; pSlate.EndCap = LineCap.Round;
                for (int a = 0; a < 32; a++)
                {
                    double rad = (a * Math.PI * 2.0) / 32.0;
                    float x1 = cx + (float)(Math.Cos(rad) * 26.0);
                    float y1 = cy + (float)(Math.Sin(rad) * 13.5);
                    float x2 = cx + (float)(Math.Cos(rad) * 39.0) + (Math.Cos(rad) >= 0 ? 4.5f : -4.5f);
                    float y2 = cy + (float)(Math.Sin(rad) * 20.5);
                    Pen chosen = (a % 3 == 0) ? pCream : ((a % 2 == 0) ? pUmber : pSlate);
                    g.DrawLine(chosen, x1, y1, x2, y2);
                }
            }

            // Organic curved raptor supraorbital brow ridge with layered feather barbs!
            using (GraphicsPath browPath = new GraphicsPath())
            {
                browPath.AddBezier(cx - 37f, cy - 4.5f, cx - 18f, cy - 21f, cx + 18f, cy - 22f, cx + 40f, cy - 7.5f);
                browPath.AddBezier(cx + 40f, cy - 7.5f, cx + 18f, cy - 14.5f, cx - 16f, cy - 13.5f, cx - 37f, cy - 4.5f);
                browPath.CloseFigure();
                using (LinearGradientBrush browBr = new LinearGradientBrush(
                    new PointF(cx, cy - 23f), new PointF(cx, cy - 4f),
                    Color.FromArgb(225, 108, 82, 56), Color.FromArgb(240, 38, 30, 24)))
                using (Pen browHighlight = new Pen(Color.FromArgb(175, 224, 198, 156), 1.15f))
                {
                    g.FillPath(browBr, browPath);
                    g.DrawBezier(browHighlight, cx - 35f, cy - 5.5f, cx - 16f, cy - 20.2f, cx + 17f, cy - 21.2f, cx + 38f, cy - 8f);
                }
            }
        }

        private static void DrawDiamondFrostCrown(Graphics g, float cx, float cy, Color accent, float pulse, float phase)
        {
            Color crystalLight = Color.FromArgb((int)(140 + 60 * pulse), 230, 245, 255);
            Color crystalTint = Color.FromArgb(110, accent);
            using (Pen shardPen = new Pen(crystalLight, 1.2f))
            using (SolidBrush shardFill = new SolidBrush(crystalTint))
            {
                for (int i = -4; i <= 4; i++)
                {
                    float sx = cx + i * 7.8f;
                    float sy = cy - 16.5f - (4 - Math.Abs(i)) * 1.1f;
                    float h = (i % 2 == 0) ? 6.2f : 4.2f;
                    PointF[] diamond = new PointF[]
                    {
                        new PointF(sx, sy - h),
                        new PointF(sx + 2.4f, sy - h * 0.35f),
                        new PointF(sx, sy + 1.2f),
                        new PointF(sx - 2.4f, sy - h * 0.35f)
                    };
                    g.FillPolygon(shardFill, diamond);
                    g.DrawPolygon(shardPen, diamond);
                }
            }
            DrawFourPointStar(g, cx + (float)Math.Cos(phase) * 34f, cy - 10f, 2.5f, Color.FromArgb(210, 255, 255, 255));
        }

        private static void DrawPhoenixFlames(Graphics g, float cx, float cy, Color accent, float pulse)
        {
            int a1 = (int)(140 + 65 * pulse);
            using (Pen flameOuter = new Pen(Color.FromArgb(a1, accent), 2.1f))
            using (Pen flameGold = new Pen(Color.FromArgb(180, 255, 220, 95), 1.4f))
            {
                flameOuter.EndCap = LineCap.Round;
                flameGold.EndCap = LineCap.Round;

                for (int i = 0; i < 4; i++)
                {
                    float dy = -8f + i * 5.2f;
                    float span = 34f + (3 - i) * 6.0f;
                    g.DrawBezier(flameOuter, cx + 22f, cy + dy * 0.4f, cx + 30f, cy + dy - 5f, cx + span - 5f, cy + dy - 8f, cx + span, cy + dy - 11f);
                    g.DrawBezier(flameOuter, cx - 22f, cy + dy * 0.4f, cx - 30f, cy + dy - 5f, cx - span + 5f, cy + dy - 8f, cx - span, cy + dy - 11f);
                }
                g.DrawBezier(flameGold, cx - 18f, cy - 15f, cx - 6f, cy - 25f, cx + 6f, cy - 25f, cx + 18f, cy - 15f);
            }
        }

        private static void DrawGalaxyHalo(Graphics g, float cx, float cy, Color accent, float phase)
        {
            using (Pen orbit = new Pen(Color.FromArgb(95, accent), 1.3f))
            using (SolidBrush star = new SolidBrush(Color.FromArgb(215, 235, 245, 255)))
            {
                g.DrawEllipse(orbit, cx - 42f, cy - 19f, 84f, 38f);
                for (int i = 0; i < 5; i++)
                {
                    double a = phase * 0.5 + i * (Math.PI * 2.0 / 5.0);
                    float sx = cx + (float)(Math.Cos(a) * 42.0);
                    float sy = cy + (float)(Math.Sin(a) * 19.0);
                    g.FillEllipse(star, sx - 1.8f, sy - 1.8f, 3.6f, 3.6f);
                }
            }
        }

        private static void DrawCatFurAndWhiskers(Graphics g, float cx, float cy)
        {
            Color furBase = Color.FromArgb(115, 155, 142, 130);
            Color furLight = Color.FromArgb(135, 215, 202, 185);
            using (Pen pDark = new Pen(furBase, 1.6f))
            using (Pen pLight = new Pen(furLight, 1.2f))
            {
                pDark.StartCap = LineCap.Round; pDark.EndCap = LineCap.Round;
                pLight.StartCap = LineCap.Round; pLight.EndCap = LineCap.Round;

                for (int i = -8; i <= 8; i++)
                {
                    float x = cx + i * 5.2f;
                    float arcY = cy - 15f - (float)Math.Cos(i * 0.22) * 4.5f;
                    float tilt = i * 1.1f;
                    g.DrawLine((i % 2 == 0) ? pDark : pLight, x, arcY + 5f, x + tilt, arcY - 6f);

                    float lowY = cy + 15f + (float)Math.Cos(i * 0.22) * 3.2f;
                    g.DrawLine(pDark, x, lowY - 3f, x + tilt * 0.7f, lowY + 5.5f);
                }

                using (Pen whisker = new Pen(Color.FromArgb(160, 236, 232, 224), 1.05f))
                {
                    g.DrawBezier(whisker, cx + 25f, cy - 11f, cx + 34f, cy - 17f, cx + 41f, cy - 19f, cx + 46f, cy - 15f);
                    g.DrawBezier(whisker, cx + 27f, cy - 5f, cx + 36f, cy - 9f, cx + 42f, cy - 9f, cx + 47f, cy - 6f);
                    g.DrawBezier(whisker, cx - 25f, cy - 11f, cx - 34f, cy - 17f, cx - 41f, cy - 19f, cx - 46f, cy - 15f);
                }
            }
        }

        private static void DrawWolfFur(Graphics g, float cx, float cy)
        {
            using (Pen fur1 = new Pen(Color.FromArgb(130, 138, 148, 162), 1.8f))
            using (Pen fur2 = new Pen(Color.FromArgb(115, 208, 218, 232), 1.25f))
            {
                fur1.EndCap = LineCap.Round; fur2.EndCap = LineCap.Round;
                for (int i = -9; i <= 9; i++)
                {
                    float x = cx + i * 4.8f;
                    float yTop = cy - 14.5f - (float)Math.Abs(i) * 0.35f;
                    g.DrawLine((i % 2 == 0) ? fur1 : fur2, x, yTop + 4f, x + i * 1.3f, yTop - 7.5f);
                    g.DrawLine(fur1, x, cy + 13.5f, x + i * 0.9f, cy + 20.5f);
                }
            }
        }

        private static void DrawDragonScales(Graphics g, float cx, float cy, Color accent)
        {
            using (Pen scalePen = new Pen(Color.FromArgb(135, accent), 1.25f))
            using (SolidBrush scaleFill = new SolidBrush(Color.FromArgb(55, accent)))
            {
                for (int i = -4; i <= 4; i++)
                {
                    float sx = cx + i * 11.5f - 5.5f;
                    g.FillEllipse(scaleFill, sx, cy - 23f, 11.5f, 8.5f);
                    g.DrawArc(scalePen, sx, cy - 23f, 11.5f, 8.5f, 0, 180);

                    g.FillEllipse(scaleFill, sx + 2f, cy + 14.5f, 11.5f, 8.5f);
                    g.DrawArc(scalePen, sx + 2f, cy + 14.5f, 11.5f, 8.5f, 180, 180);
                }
            }
        }

        private static void DrawOwlFeathers(Graphics g, float cx, float cy)
        {
            using (Pen feather1 = new Pen(Color.FromArgb(135, 186, 154, 114), 1.6f))
            using (Pen feather2 = new Pen(Color.FromArgb(115, 236, 218, 188), 1.15f))
            {
                feather1.EndCap = LineCap.Round; feather2.EndCap = LineCap.Round;
                for (int a = 0; a < 28; a++)
                {
                    double rad = (a * Math.PI * 2.0) / 28.0;
                    float x1 = cx + (float)(Math.Cos(rad) * 20.0);
                    float y1 = cy + (float)(Math.Sin(rad) * 18.0);
                    float x2 = cx + (float)(Math.Cos(rad) * 32.0);
                    float y2 = cy + (float)(Math.Sin(rad) * 24.5);
                    g.DrawLine((a % 2 == 0) ? feather1 : feather2, x1, y1, x2, y2);
                }
            }
        }

        private static void DrawHumanEyelidCrease(Graphics g, float cx, float cy, float lookY)
        {
            float lift = -lookY * 1.1f;
            using (Pen crease = new Pen(Color.FromArgb(110, 185, 155, 145), 1.4f))
            {
                crease.StartCap = LineCap.Round; crease.EndCap = LineCap.Round;
                g.DrawBezier(crease, cx - 30f, cy - 4f, cx - 14f, cy - 21f + lift, cx + 14f, cy - 21f + lift, cx + 30f, cy - 4f);
            }
        }

        private static void DrawMasonicPyramid(Graphics g, float cx, float cy, float pulse)
        {
            int rayAlpha = (int)(65 + 50 * pulse);
            using (Pen rayPen = new Pen(Color.FromArgb(rayAlpha, 245, 200, 80), 1.25f))
            {
                for (int a = 0; a < 18; a++)
                {
                    double rad = (a * Math.PI * 2.0) / 18.0;
                    float x1 = cx + (float)(Math.Cos(rad) * 19.0);
                    float y1 = cy + (float)(Math.Sin(rad) * 13.0);
                    float x2 = cx + (float)(Math.Cos(rad) * 43.0);
                    float y2 = cy + (float)(Math.Sin(rad) * 23.0);
                    g.DrawLine(rayPen, x1, y1, x2, y2);
                }
            }

            PointF[] tri = new PointF[]
            {
                new PointF(cx, cy - 22.5f),
                new PointF(cx - 34f, cy + 21.5f),
                new PointF(cx + 34f, cy + 21.5f)
            };
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(48, 245, 200, 80)))
            using (Pen border = new Pen(Color.FromArgb(240, 245, 200, 80), 1.9f))
            {
                g.FillPolygon(fill, tri);
                g.DrawPolygon(border, tri);
            }
        }

        private static void DrawCyberHousing(Graphics g, float cx, float cy, Color accent, float pulse)
        {
            int alpha = (int)(95 + 65 * pulse);
            using (Pen trace = new Pen(Color.FromArgb(alpha, accent), 1.35f))
            {
                g.DrawLine(trace, cx - 45f, cy, cx - 31f, cy);
                g.DrawLine(trace, cx + 31f, cy, cx + 45f, cy);
                g.DrawLine(trace, cx - 41f, cy - 10f, cx - 28f, cy - 10f);
                g.DrawLine(trace, cx + 28f, cy + 10f, cx + 41f, cy + 10f);
            }
        }

        // -- 3D Spherical Sclera, Lacrimal Caruncle (Tear Duct) & Scleral Capillaries --

        private static void DrawSclera(
            Graphics g, GraphicsPath contour, string shape,
            float cx, float cy, float w, float h, float ix, float iy, float phase)
        {
            Color centerCol = Color.FromArgb(248, 249, 252);
            Color edgeCol = Color.FromArgb(172, 168, 176);

            if (shape == "real_human")
            {
                centerCol = Color.FromArgb(250, 248, 246);
                edgeCol = Color.FromArgb(176, 152, 150);
            }
            else if (shape == "horror")
            {
                centerCol = Color.FromArgb(226, 212, 206);
                edgeCol = Color.FromArgb(108, 18, 26);
            }
            else if (shape == "cute")
            {
                centerCol = Color.FromArgb(253, 252, 255);
                edgeCol = Color.FromArgb(208, 198, 220);
            }
            else if (shape == "falcon")
            {
                centerCol = Color.FromArgb(52, 46, 40);
                edgeCol = Color.FromArgb(18, 15, 13);
            }
            else if (shape == "diamond")
            {
                centerCol = Color.FromArgb(242, 249, 255);
                edgeCol = Color.FromArgb(165, 196, 226);
            }
            else if (shape == "cat")
            {
                centerCol = Color.FromArgb(238, 244, 228);
                edgeCol = Color.FromArgb(145, 158, 132);
            }
            else if (shape == "wolf")
            {
                centerCol = Color.FromArgb(62, 56, 48);
                edgeCol = Color.FromArgb(20, 18, 18);
            }
            else if (shape == "dragon")
            {
                centerCol = Color.FromArgb(78, 26, 16);
                edgeCol = Color.FromArgb(22, 8, 8);
            }
            else if (shape == "cyber")
            {
                centerCol = Color.FromArgb(18, 34, 48);
                edgeCol = Color.FromArgb(8, 12, 18);
            }
            else if (shape == "galaxy")
            {
                centerCol = Color.FromArgb(20, 16, 40);
                edgeCol = Color.FromArgb(7, 6, 16);
            }
            else if (shape == "phoenix")
            {
                centerCol = Color.FromArgb(68, 32, 14);
                edgeCol = Color.FromArgb(24, 10, 6);
            }
            else if (shape == "sharingan")
            {
                centerCol = Color.FromArgb(244, 242, 246);
                edgeCol = Color.FromArgb(154, 148, 158);
            }

            using (PathGradientBrush pgb = new PathGradientBrush(contour))
            {
                // Shift 3D eyeball dome light center subtly toward gaze for realistic 3D rotation
                pgb.CenterPoint = new PointF(cx * 0.65f + ix * 0.35f, cy - h * 0.08f);
                pgb.CenterColor = centerCol;
                pgb.SurroundColors = new Color[] { edgeCol };
                g.FillPath(pgb, contour);
            }

            Region oldClip = g.Clip;
            g.SetClip(contour, CombineMode.Intersect);

            // Scleral Capillaries: ultra-subtle healthy micro-vessels for Real Human, intense jagged blood veins for Horror!
            if (shape == "horror")
            {
                DrawScleralCapillaries(g, cx, cy, w, h, ix, Color.FromArgb(190, 168, 14, 26), Color.FromArgb(135, 96, 6, 14), 1.05f, 7);
            }
            else if (shape == "real_human")
            {
                DrawScleralCapillaries(g, cx, cy, w, h, ix, Color.FromArgb(30, 195, 78, 86), Color.FromArgb(18, 175, 68, 76), 0.55f, 3);
            }

            // Realistic Anatomical Inner Tear Duct (Lacrimal Caruncle + Plica Semilunaris + Wet Glint)
            if (shape == "real_human" || shape == "human" || shape == "horror" || shape == "cute" || shape == "cat" || shape == "sharingan")
            {
                float leftCorner = cx - w / 2f;
                Color plicaCol = shape == "horror" ? Color.FromArgb(165, 140, 28, 36) : Color.FromArgb(115, 212, 132, 136);
                Color caruncleCol = shape == "horror" ? Color.FromArgb(215, 118, 18, 26) : Color.FromArgb(195, 216, 118, 124);

                using (SolidBrush plicaBr = new SolidBrush(plicaCol))
                using (SolidBrush carBr = new SolidBrush(caruncleCol))
                using (SolidBrush wetDot = new SolidBrush(Color.FromArgb(210, 255, 248, 248)))
                {
                    g.FillEllipse(plicaBr, leftCorner + 1.0f, cy - 4.2f, 8.6f, 8.4f);
                    g.FillEllipse(carBr, leftCorner + 0.4f, cy - 3.0f, 6.2f, 6.0f);
                    g.FillEllipse(wetDot, leftCorner + 2.8f, cy - 1.4f, 1.8f, 1.4f);
                }

                // Soft warm fleshy outer canthus corner tint on real human
                if (shape == "real_human")
                {
                    using (SolidBrush outerCanthus = new SolidBrush(Color.FromArgb(95, 196, 124, 126)))
                    {
                        g.FillEllipse(outerCanthus, cx + w / 2f - 5.5f, cy - 2.6f, 5.5f, 5.2f);
                    }
                }
            }

            g.Clip = oldClip;
        }

        private static void DrawScleralCapillaries(
            Graphics g, float cx, float cy, float w, float h, float ix,
            Color mainVein, Color subVein, float width, int branchesPerSide)
        {
            float hw = w / 2f;
            using (Pen mainPen = new Pen(mainVein, width))
            using (Pen subPen = new Pen(subVein, width * 0.68f))
            {
                mainPen.StartCap = LineCap.Round; mainPen.EndCap = LineCap.Round;
                subPen.StartCap = LineCap.Round; subPen.EndCap = LineCap.Round;

                for (int side = -1; side <= 1; side += 2)
                {
                    float startX = cx + side * (hw - 2f);
                    for (int b = 0; b < branchesPerSide; b++)
                    {
                        float norm = (branchesPerSide <= 1) ? 0f : ((b / (float)(branchesPerSide - 1)) - 0.5f) * 2f;
                        float startY = cy + norm * (h * 0.36f);
                        float reach = hw * (0.48f + (b % 3) * 0.08f);
                        float endX = startX - side * reach;
                        float jag1 = ((b % 2 == 0) ? 2.6f : -2.6f);
                        float endY = cy + norm * (h * 0.18f) + jag1 * 0.5f;

                        float mx1 = startX - side * (reach * 0.35f);
                        float my1 = startY + jag1;
                        float mx2 = startX - side * (reach * 0.72f);
                        float my2 = endY - jag1 * 0.7f;

                        g.DrawBezier(mainPen, startX, startY, mx1, my1, mx2, my2, endX, endY);
                        // Forked capillary twig
                        g.DrawLine(subPen, mx2, my2, endX - side * 2.5f, endY + jag1 * 1.35f);
                    }
                }
            }
        }

        // -- Macro Photorealistic & Fantasy Multi-Layered Iris Engine --

        private static void DrawDetailedIris(
            Graphics g, string shape, float ix, float iy, float r, Color irisColor, bool hovered, float phase)
        {
            // 1. Horror Possessed Blood-Fractured Iris
            if (shape == "horror")
            {
                DrawHorrorIris(g, ix, iy, r, irisColor, phase);
                return;
            }

            // 2. Cute Kawaii Jewel Crescent Iris
            if (shape == "cute")
            {
                DrawCuteKawaiiIris(g, ix, iy, r, irisColor, hovered, phase);
                return;
            }

            // 3. Cut-Diamond Prismatic Crystal Iris
            if (shape == "diamond")
            {
                DrawDiamondCrystalIris(g, ix, iy, r, irisColor, hovered, phase);
                return;
            }

            // 4. Sharingan Rotating 3-Tomoe Iris
            if (shape == "sharingan")
            {
                DrawSharinganIris(g, ix, iy, r, irisColor, phase);
                return;
            }

            // 5. Cosmic Galaxy Swirling Nebula Iris
            if (shape == "galaxy")
            {
                DrawGalaxyIris(g, ix, iy, r, irisColor, phase);
                return;
            }

            // 6. Photorealistic Anatomical Stroma Iris (real_human, falcon, cat, human, wolf, dragon, owl, phoenix, cyber, masonic)
            using (GraphicsPath ip = new GraphicsPath())
            {
                ip.AddEllipse(ix - r, iy - r, r * 2f, r * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(ip))
                {
                    pgb.CenterColor = shape == "phoenix"
                        ? Color.FromArgb(255, 255, 240, 140)
                        : ControlPaint.Light(irisColor, 0.32f);
                    pgb.SurroundColors = new Color[]
                    {
                        shape == "phoenix" ? irisColor : ControlPaint.Dark(irisColor, 0.56f)
                    };
                    g.FillPath(pgb, ip);
                }
            }

            // Lower Caustic Light Crescent (bounced light pooled in lower half of real irises!)
            if (shape == "real_human" || shape == "human" || shape == "falcon" || shape == "cat" || shape == "owl")
            {
                using (GraphicsPath causticPath = new GraphicsPath())
                {
                    causticPath.AddEllipse(ix - r * 0.78f, iy - r * 0.15f, r * 1.56f, r * 1.05f);
                    using (PathGradientBrush cBr = new PathGradientBrush(causticPath))
                    {
                        Color bright = ControlPaint.Light(irisColor, 0.62f);
                        cBr.CenterColor = Color.FromArgb(95, bright.R, bright.G, bright.B);
                        cBr.SurroundColors = new Color[] { Color.FromArgb(0, bright.R, bright.G, bright.B) };
                        g.FillPath(cBr, causticPath);
                    }
                }
            }

            // Wavy Organic Bezier Stromal Fibers (72 strands on real_human & falcon!)
            int spokes = (shape == "real_human" || shape == "falcon") ? 72 : (shape == "cyber" ? 16 : 44);
            Color lightStrand = ControlPaint.Light(irisColor, 0.72f);
            Color darkCrypt = ControlPaint.Dark(irisColor, 0.68f);

            using (Pen fiberLight = new Pen(Color.FromArgb(shape == "phoenix" ? 145 : 92, lightStrand.R, lightStrand.G, lightStrand.B), 0.75f))
            using (Pen fiberCream = new Pen(Color.FromArgb(64, 255, 248, 228), 0.62f))
            using (Pen fiberDark = new Pen(Color.FromArgb(98, darkCrypt.R, darkCrypt.G, darkCrypt.B), 0.85f))
            {
                for (int i = 0; i < spokes; i++)
                {
                    double baseAng = (i * Math.PI * 2.0) / spokes + ((shape == "cyber" || shape == "phoenix") ? phase * 0.35 : 0.0);
                    double wave = (shape == "cyber") ? 0.0 : (Math.Sin(i * 2.7) * 0.055);
                    float r1 = r * (0.24f + (float)((i % 3) * 0.03));
                    float r2 = r * 0.94f;
                    float rm1 = r * 0.48f;
                    float rm2 = r * 0.74f;

                    float x1 = ix + (float)(Math.Cos(baseAng) * r1);
                    float y1 = iy + (float)(Math.Sin(baseAng) * r1);
                    float cx1 = ix + (float)(Math.Cos(baseAng + wave) * rm1);
                    float cy1 = iy + (float)(Math.Sin(baseAng + wave) * rm1);
                    float cx2 = ix + (float)(Math.Cos(baseAng - wave) * rm2);
                    float cy2 = iy + (float)(Math.Sin(baseAng - wave) * rm2);
                    float x2 = ix + (float)(Math.Cos(baseAng) * r2);
                    float y2 = iy + (float)(Math.Sin(baseAng) * r2);

                    Pen p = (i % 3 == 0) ? fiberDark : ((i % 2 == 0) ? fiberLight : fiberCream);
                    g.DrawBezier(p, x1, y1, cx1, cy1, cx2, cy2, x2, y2);
                }
            }

            // Fuchs' Iris Crypts & Organic Wavy Central Heterochromia Collarette for Photorealistic Human & Falcon!
            if (shape == "real_human" || shape == "falcon" || shape == "human" || shape == "cat" || shape == "wolf")
            {
                // Central golden-hazel pigment glow around pupil
                using (GraphicsPath heteroPath = new GraphicsPath())
                {
                    float hr = r * 0.56f;
                    heteroPath.AddEllipse(ix - hr, iy - hr, hr * 2f, hr * 2f);
                    using (PathGradientBrush hBr = new PathGradientBrush(heteroPath))
                    {
                        Color warmHazel = shape == "falcon" ? Color.FromArgb(145, 235, 165, 45) : Color.FromArgb(120, 212, 154, 72);
                        hBr.CenterColor = warmHazel;
                        hBr.SurroundColors = new Color[] { Color.FromArgb(0, warmHazel.R, warmHazel.G, warmHazel.B) };
                        g.FillPath(hBr, heteroPath);
                    }
                }

                // Organic zigzag collarette ring
                int zigCount = 28;
                PointF[] colPts = new PointF[zigCount];
                for (int z = 0; z < zigCount; z++)
                {
                    double za = (z * Math.PI * 2.0) / zigCount;
                    float zr = r * ((z % 2 == 0) ? 0.44f : 0.52f);
                    colPts[z] = new PointF(ix + (float)(Math.Cos(za) * zr), iy + (float)(Math.Sin(za) * zr));
                }
                using (Pen colPen = new Pen(Color.FromArgb(95, 255, 224, 152), 0.9f))
                {
                    g.DrawPolygon(colPen, colPts);
                }
            }

            // Multi-Ring Feathered Dark Limbal Ring (authentic soft transition at iris edge!)
            using (Pen lim1 = new Pen(Color.FromArgb(95, 8, 10, 16), 3.0f))
            using (Pen lim2 = new Pen(Color.FromArgb(185, 6, 8, 12), 1.6f))
            {
                g.DrawEllipse(lim1, ix - r + 0.6f, iy - r + 0.6f, (r - 0.6f) * 2f, (r - 0.6f) * 2f);
                g.DrawEllipse(lim2, ix - r, iy - r, r * 2f, r * 2f);
            }

            // Species-Specific Pupil with Dynamic Hover Dilation
            if (shape == "cat" || shape == "dragon" || shape == "phoenix")
            {
                float slitW = shape == "dragon" ? 3.8f : (shape == "phoenix" ? 4.4f : (hovered ? 6.2f : 3.6f));
                float slitH = r * 1.80f;
                using (SolidBrush pBr = new SolidBrush(Color.FromArgb(5, 5, 9)))
                {
                    g.FillEllipse(pBr, ix - slitW / 2f, iy - slitH / 2f, slitW, slitH);
                }
                if (shape == "dragon" || shape == "phoenix")
                {
                    using (Pen emberPen = new Pen(Color.FromArgb(205, 255, 220, 95), 1.1f))
                    {
                        g.DrawEllipse(emberPen, ix - slitW / 2f, iy - slitH / 2f, slitW, slitH);
                    }
                }
            }
            else if (shape == "cyber")
            {
                using (Pen hud = new Pen(Color.FromArgb(220, Color.White), 1.1f))
                {
                    g.DrawEllipse(hud, ix - r * 0.65f, iy - r * 0.65f, r * 1.3f, r * 1.3f);
                    g.DrawLine(hud, ix - r, iy, ix - 4.5f, iy);
                    g.DrawLine(hud, ix + 4.5f, iy, ix + r, iy);
                }
                using (SolidBrush pBr = new SolidBrush(Color.FromArgb(5, 10, 18)))
                {
                    g.FillEllipse(pBr, ix - 4.2f, iy - 4.2f, 8.4f, 8.4f);
                }
            }
            else
            {
                float pr = shape == "owl" ? (r * 0.52f)
                    : (shape == "falcon" ? (r * 0.44f)
                    : (shape == "masonic" ? (r * 0.36f)
                    : (r * (hovered ? 0.41f : 0.35f))));

                // Subtle warm pupil sphincter rim + deep velvet black pupil core
                using (Pen sphincter = new Pen(Color.FromArgb(120, 38, 22, 14), 1.1f))
                using (SolidBrush pBr = new SolidBrush(Color.FromArgb(5, 5, 8)))
                {
                    g.FillEllipse(pBr, ix - pr, iy - pr, pr * 2f, pr * 2f);
                    g.DrawEllipse(sphincter, ix - pr, iy - pr, pr * 2f, pr * 2f);
                }
            }
        }

        private static void DrawHorrorIris(Graphics g, float ix, float iy, float r, Color irisColor, float phase)
        {
            float pulse = (float)(0.5 + 0.5 * Math.Sin(phase * 3.0));
            Color bloodCore = Color.FromArgb(255, Math.Max((int)irisColor.R, 210), Math.Min((int)irisColor.G, 38), Math.Min((int)irisColor.B, 42));

            using (GraphicsPath ip = new GraphicsPath())
            {
                ip.AddEllipse(ix - r, iy - r, r * 2f, r * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(ip))
                {
                    pgb.CenterColor = bloodCore;
                    pgb.SurroundColors = new Color[] { Color.FromArgb(255, 18, 4, 8) };
                    g.FillPath(pgb, ip);
                }
            }

            // Jagged radial nerve cracks & glowing fractured blood ring
            using (Pen crackLight = new Pen(Color.FromArgb(190, 255, 95, 70), 0.9f))
            using (Pen crackDark = new Pen(Color.FromArgb(210, 10, 2, 4), 1.1f))
            {
                for (int i = 0; i < 36; i++)
                {
                    double a = (i * Math.PI * 2.0) / 36.0;
                    double kink = Math.Sin(i * 4.1 + phase * 2.0) * 0.11;
                    float x1 = ix + (float)(Math.Cos(a) * r * 0.22f);
                    float y1 = iy + (float)(Math.Sin(a) * r * 0.22f);
                    float xm = ix + (float)(Math.Cos(a + kink) * r * 0.58f);
                    float ym = iy + (float)(Math.Sin(a + kink) * r * 0.58f);
                    float x2 = ix + (float)(Math.Cos(a) * r * 0.95f);
                    float y2 = iy + (float)(Math.Sin(a) * r * 0.95f);
                    Pen p = (i % 2 == 0) ? crackLight : crackDark;
                    g.DrawLines(p, new PointF[] { new PointF(x1, y1), new PointF(xm, ym), new PointF(x2, y2) });
                }
            }

            float ringR = r * (0.50f + pulse * 0.04f);
            using (Pen eerieRing = new Pen(Color.FromArgb(210, 255, 150, 110), 1.2f))
            using (Pen darkLimbal = new Pen(Color.FromArgb(245, 8, 2, 4), 2.4f))
            {
                g.DrawEllipse(eerieRing, ix - ringR, iy - ringR, ringR * 2f, ringR * 2f);
                g.DrawEllipse(darkLimbal, ix - r, iy - r, r * 2f, r * 2f);
            }

            // Constricted abyssal vertical-slit / void pupil + pinpoint demonic red glint inside!
            float pw = 3.6f;
            float ph = r * 1.48f;
            using (SolidBrush voidPupil = new SolidBrush(Color.FromArgb(3, 2, 4)))
            using (SolidBrush redPin = new SolidBrush(Color.FromArgb(235, 255, 60, 60)))
            {
                g.FillEllipse(voidPupil, ix - pw, iy - pw, pw * 2f, pw * 2f);
                g.FillEllipse(voidPupil, ix - pw * 0.52f, iy - ph / 2f, pw * 1.04f, ph);
                g.FillEllipse(redPin, ix - 0.9f, iy - 0.9f, 1.8f, 1.8f);
            }
        }

        private static void DrawCuteKawaiiIris(Graphics g, float ix, float iy, float r, Color irisColor, bool hovered, float phase)
        {
            // Velvety deep jewel dome top -> luminous glowing pastel crystal crescent bottom
            Color topDeep = ControlPaint.Dark(irisColor, 0.42f);
            Color botGlow = ControlPaint.Light(irisColor, 0.65f);

            using (LinearGradientBrush baseGrad = new LinearGradientBrush(
                new PointF(ix, iy - r - 1f),
                new PointF(ix, iy + r + 1f),
                topDeep,
                botGlow))
            {
                g.FillEllipse(baseGrad, ix - r, iy - r, r * 2f, r * 2f);
            }

            // Luminous lower U-crescent jewel bounce
            using (GraphicsPath crescent = new GraphicsPath())
            {
                crescent.AddEllipse(ix - r * 0.78f, iy - r * 0.05f, r * 1.56f, r * 0.92f);
                using (PathGradientBrush pgb = new PathGradientBrush(crescent))
                {
                    pgb.CenterColor = Color.FromArgb(175, 255, 250, 255);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, botGlow.R, botGlow.G, botGlow.B) };
                    g.FillPath(pgb, crescent);
                }
            }

            // Delicate lacy radial shimmer rays in lower iris
            using (Pen shimmerPen = new Pen(Color.FromArgb(115, 255, 255, 255), 1.0f))
            {
                shimmerPen.StartCap = LineCap.Round; shimmerPen.EndCap = LineCap.Round;
                for (int i = 0; i < 18; i++)
                {
                    double a = (i * Math.PI * 2.0) / 18.0;
                    float x1 = ix + (float)(Math.Cos(a) * r * 0.44f);
                    float y1 = iy + (float)(Math.Sin(a) * r * 0.44f);
                    float x2 = ix + (float)(Math.Cos(a) * r * 0.84f);
                    float y2 = iy + (float)(Math.Sin(a) * r * 0.84f);
                    g.DrawLine(shimmerPen, x1, y1, x2, y2);
                }
            }

            // Large soft velvet kawaii pupil (tinted deep berry-indigo rather than harsh black)
            float pr = r * (hovered ? 0.48f : 0.44f);
            Color velvetPupil = Color.FromArgb(245,
                Math.Max(14, topDeep.R / 3),
                Math.Max(10, topDeep.G / 3),
                Math.Max(26, topDeep.B / 2));
            using (SolidBrush pBr = new SolidBrush(velvetPupil))
            using (Pen rimPen = new Pen(Color.FromArgb(165, 255, 225, 245), 1.15f))
            using (Pen outerLim = new Pen(Color.FromArgb(210, topDeep.R / 2, topDeep.G / 2, topDeep.B / 2), 2.0f))
            {
                g.FillEllipse(pBr, ix - pr, iy - pr, pr * 2f, pr * 2f);
                g.DrawArc(rimPen, ix - pr, iy - pr, pr * 2f, pr * 2f, 15f, 150f);
                g.DrawEllipse(outerLim, ix - r, iy - r, r * 2f, r * 2f);
            }
        }

        private static void DrawDiamondCrystalIris(Graphics g, float ix, float iy, float r, Color irisColor, bool hovered, float phase)
        {
            // Prismatic 16-facet cut gemstone iris
            int facets = 16;
            Color iceWhite = Color.FromArgb(245, 240, 250, 255);
            Color prismCyan = Color.FromArgb(225, 110, 230, 255);
            Color prismViolet = Color.FromArgb(215, 195, 140, 255);

            for (int f = 0; f < facets; f++)
            {
                double a1 = (f * Math.PI * 2.0) / facets + phase * 0.12;
                double a2 = ((f + 1) * Math.PI * 2.0) / facets + phase * 0.12;
                PointF pCenter = new PointF(ix, iy);
                PointF p1 = new PointF(ix + (float)(Math.Cos(a1) * r), iy + (float)(Math.Sin(a1) * r));
                PointF p2 = new PointF(ix + (float)(Math.Cos(a2) * r), iy + (float)(Math.Sin(a2) * r));

                Color fc;
                int mod = f % 4;
                if (mod == 0) fc = ControlPaint.Light(irisColor, 0.45f);
                else if (mod == 1) fc = prismCyan;
                else if (mod == 2) fc = ControlPaint.Dark(irisColor, 0.18f);
                else fc = prismViolet;

                using (SolidBrush fb = new SolidBrush(fc))
                using (Pen edge = new Pen(Color.FromArgb(135, 255, 255, 255), 0.8f))
                {
                    PointF[] tri = new PointF[] { pCenter, p1, p2 };
                    g.FillPolygon(fb, tri);
                    g.DrawPolygon(edge, tri);
                }
            }

            // Inner octagonal table facet & 4-point star-cut diamond pupil
            PointF[] oct = new PointF[8];
            for (int k = 0; k < 8; k++)
            {
                double ak = (k * Math.PI * 2.0) / 8.0 - phase * 0.12;
                oct[k] = new PointF(ix + (float)(Math.Cos(ak) * r * 0.58f), iy + (float)(Math.Sin(ak) * r * 0.58f));
            }
            using (Pen octPen = new Pen(iceWhite, 1.15f))
            using (Pen limbal = new Pen(Color.FromArgb(210, ControlPaint.Dark(irisColor, 0.45f)), 1.9f))
            {
                g.DrawPolygon(octPen, oct);
                g.DrawEllipse(limbal, ix - r, iy - r, r * 2f, r * 2f);
            }

            DrawFourPointStar(g, ix, iy, r * (hovered ? 0.44f : 0.38f), Color.FromArgb(245, 12, 18, 34));
            DrawFourPointStar(g, ix, iy, r * 0.18f, Color.FromArgb(220, 235, 250, 255));
        }

        private static void DrawSharinganIris(Graphics g, float ix, float iy, float r, Color irisColor, float phase)
        {
            using (GraphicsPath ip = new GraphicsPath())
            {
                ip.AddEllipse(ix - r, iy - r, r * 2f, r * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(ip))
                {
                    pgb.CenterColor = ControlPaint.Light(irisColor, 0.22f);
                    pgb.SurroundColors = new Color[] { ControlPaint.Dark(irisColor, 0.55f) };
                    g.FillPath(pgb, ip);
                }
            }

            float orbitR = r * 0.58f;
            using (Pen orbitPen = new Pen(Color.FromArgb(195, 12, 8, 12), 1.15f))
            using (Pen limbalPen = new Pen(Color.FromArgb(235, 8, 6, 10), 2.1f))
            {
                g.DrawEllipse(orbitPen, ix - orbitR, iy - orbitR, orbitR * 2f, orbitR * 2f);
                g.DrawEllipse(limbalPen, ix - r, iy - r, r * 2f, r * 2f);
            }

            using (SolidBrush tomoeBr = new SolidBrush(Color.FromArgb(245, 10, 8, 12)))
            using (Pen tailPen = new Pen(Color.FromArgb(245, 10, 8, 12), 1.75f))
            {
                tailPen.EndCap = LineCap.Round;
                for (int t = 0; t < 3; t++)
                {
                    double a = phase * 0.85 + (t * Math.PI * 2.0 / 3.0);
                    float tx = ix + (float)(Math.Cos(a) * orbitR);
                    float ty = iy + (float)(Math.Sin(a) * orbitR);
                    g.FillEllipse(tomoeBr, tx - 2.3f, ty - 2.3f, 4.6f, 4.6f);

                    float tailX = ix + (float)(Math.Cos(a - 0.44) * (orbitR * 1.15f));
                    float tailY = iy + (float)(Math.Sin(a - 0.44) * (orbitR * 1.15f));
                    g.DrawLine(tailPen, tx, ty, tailX, tailY);
                }
            }

            using (SolidBrush coreBr = new SolidBrush(Color.FromArgb(10, 8, 12)))
            {
                g.FillEllipse(coreBr, ix - 3.2f, iy - 3.2f, 6.4f, 6.4f);
            }
        }

        private static void DrawGalaxyIris(Graphics g, float ix, float iy, float r, Color irisColor, float phase)
        {
            using (GraphicsPath ip = new GraphicsPath())
            {
                ip.AddEllipse(ix - r, iy - r, r * 2f, r * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(ip))
                {
                    pgb.CenterColor = Color.FromArgb(255, Math.Min(255, irisColor.R + 65), Math.Min(255, irisColor.G + 45), 255);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(255, 18, 12, 44) };
                    g.FillPath(pgb, ip);
                }
            }

            using (Pen armPen = new Pen(Color.FromArgb(160, irisColor), 1.6f))
            using (SolidBrush starBr = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            {
                for (int s = 0; s < 4; s++)
                {
                    float startDeg = (float)((phase * 38.0) + s * 90.0);
                    g.DrawArc(armPen, ix - r * 0.72f, iy - r * 0.72f, r * 1.44f, r * 1.44f, startDeg, 60f);

                    double sa = phase * 0.6 + s * 1.57;
                    float sx = ix + (float)(Math.Cos(sa) * r * 0.56f);
                    float sy = iy + (float)(Math.Sin(sa) * r * 0.56f);
                    g.FillEllipse(starBr, sx - 1.3f, sy - 1.3f, 2.6f, 2.6f);
                }
            }

            using (Pen limbal = new Pen(Color.FromArgb(200, irisColor), 1.6f))
            using (SolidBrush blackHole = new SolidBrush(Color.FromArgb(6, 5, 14)))
            {
                g.DrawEllipse(limbal, ix - r, iy - r, r * 2f, r * 2f);
                g.FillEllipse(blackHole, ix - 4.4f, iy - 4.4f, 8.8f, 8.8f);
            }
        }

        // -- Realistic Studio Window-Pane Corneal Catchlights & Kawaii Sparkles --

        private static void DrawCornealCatchlights(
            Graphics g, string shape, float ix, float iy, float irisR,
            float cx, float cy, float eyeW, float curH, float phase)
        {
            if (shape == "cute")
            {
                // Giant glossy kawaii studio catchlight + twinkling star + tiny pastel heart bubble
                using (SolidBrush bigGlint = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
                using (SolidBrush subGlint = new SolidBrush(Color.FromArgb(205, 255, 255, 255)))
                using (SolidBrush pinkHeart = new SolidBrush(Color.FromArgb(220, 255, 185, 218)))
                {
                    g.FillEllipse(bigGlint, ix - irisR * 0.54f, iy - irisR * 0.56f, 6.8f, 5.4f);
                    g.FillEllipse(subGlint, ix + irisR * 0.26f, iy + irisR * 0.24f, 3.5f, 3.1f);
                    // Tiny cute heart glint at bottom-left of iris
                    float hx = ix - irisR * 0.34f;
                    float hy = iy + irisR * 0.32f;
                    g.FillEllipse(pinkHeart, hx - 1.7f, hy - 1.2f, 2.0f, 2.0f);
                    g.FillEllipse(pinkHeart, hx - 0.3f, hy - 1.2f, 2.0f, 2.0f);
                    g.FillPolygon(pinkHeart, new PointF[]
                    {
                        new PointF(hx - 1.7f, hy + 0.1f),
                        new PointF(hx + 1.7f, hy + 0.1f),
                        new PointF(hx, hy + 2.2f)
                    });
                }
                DrawFourPointStar(g, ix + irisR * 0.38f, iy - irisR * 0.36f, 3.2f, Color.FromArgb(245, 255, 255, 255));
                return;
            }

            if (shape == "horror")
            {
                // Cold sharp sliver reflection on bloodshot cornea
                using (SolidBrush coldSliver = new SolidBrush(Color.FromArgb(205, 240, 245, 255)))
                {
                    g.FillEllipse(coldSliver, ix + irisR * 0.24f, iy - irisR * 0.52f, 3.4f, 1.9f);
                }
                return;
            }

            // Photorealistic Curved Studio Window-Pane Catchlight (2x2 split mullion reflection!)
            float wx = ix + irisR * 0.16f;
            float wy = iy - irisR * 0.54f;
            using (SolidBrush pane1 = new SolidBrush(Color.FromArgb(242, 255, 255, 255)))
            using (SolidBrush pane2 = new SolidBrush(Color.FromArgb(195, 245, 250, 255)))
            using (SolidBrush bounce = new SolidBrush(Color.FromArgb(135, 255, 255, 255)))
            {
                g.FillEllipse(pane1, wx, wy, 3.4f, 2.7f);
                g.FillEllipse(pane1, wx + 3.9f, wy + 0.5f, 2.5f, 2.4f);
                g.FillEllipse(pane2, wx + 0.3f, wy + 3.2f, 3.1f, 1.8f);
                g.FillEllipse(pane2, wx + 3.9f, wy + 3.3f, 2.2f, 1.6f);

                // Soft lower-left wet tear-film bounce glint
                g.FillEllipse(bounce, ix - irisR * 0.46f, iy + irisR * 0.30f, 2.7f, 2.1f);
            }
        }

        private static void DrawFourPointStar(Graphics g, float x, float y, float r, Color col)
        {
            float inner = r * 0.26f;
            PointF[] pts = new PointF[]
            {
                new PointF(x, y - r),
                new PointF(x + inner, y - inner),
                new PointF(x + r, y),
                new PointF(x + inner, y + inner),
                new PointF(x, y + r),
                new PointF(x - inner, y + inner),
                new PointF(x - r, y),
                new PointF(x - inner, y - inner)
            };
            using (SolidBrush br = new SolidBrush(col))
            {
                g.FillPolygon(br, pts);
            }
        }

        // -- Eyelid Rim, Wet Waterline Meniscus, Falcon Golden Cere & Tapered 3D Eyelashes --

        private static void DrawEyelidAndLashes(
            Graphics g, GraphicsPath contour, string shape,
            float cx, float cy, float w, float curH, float blink, Color accent)
        {
            // Wet lower waterline tear-meniscus highlight
            using (Pen water = new Pen(Color.FromArgb(shape == "cute" ? 135 : 95, 250, 248, 255), 1.25f))
            {
                g.DrawArc(water, cx - w * 0.43f, cy - curH * 0.46f, w * 0.86f, curH * 0.92f, 15, 150);
            }

            // Authentic Organic Golden-Yellow Avian Eyelid Skin Ring (Cere) for Royal Falcon!
            if (shape == "falcon")
            {
                using (Pen cereShadow = new Pen(Color.FromArgb(225, 44, 32, 18), 4.0f))
                using (Pen cereBase = new Pen(Color.FromArgb(235, 204, 152, 38), 2.4f))
                using (Pen cereBeads = new Pen(Color.FromArgb(220, 248, 208, 86), 1.5f))
                {
                    cereBeads.DashStyle = DashStyle.Dot;
                    cereBeads.DashCap = DashCap.Round;
                    g.DrawPath(cereShadow, contour);
                    g.DrawPath(cereBase, contour);
                    g.DrawPath(cereBeads, contour);
                }
                return;
            }

            Color rimColor = Color.FromArgb(22, 20, 26);
            float rimWidth = 2.2f;

            if (shape == "masonic") { rimColor = Color.FromArgb(245, 200, 80); rimWidth = 1.8f; }
            else if (shape == "cyber" || shape == "galaxy") { rimColor = accent; rimWidth = 1.9f; }
            else if (shape == "diamond") { rimColor = Color.FromArgb(235, 225, 242, 255); rimWidth = 2.0f; }
            else if (shape == "phoenix") { rimColor = Color.FromArgb(245, 190, 75); rimWidth = 2.1f; }
            else if (shape == "horror") { rimColor = Color.FromArgb(240, 32, 8, 14); rimWidth = 2.6f; }
            else if (shape == "cute") { rimColor = Color.FromArgb(240, 38, 22, 36); rimWidth = 2.8f; }
            else if (shape == "real_human") { rimColor = Color.FromArgb(230, 28, 20, 22); rimWidth = 2.3f; }
            else if (shape == "cat") { rimColor = Color.FromArgb(240, 12, 12, 16); rimWidth = 2.6f; }

            // Soft upper lash-line tightline shadow + crisp rim
            using (Pen softRim = new Pen(Color.FromArgb(75, rimColor), rimWidth + 1.8f))
            using (Pen rim = new Pen(rimColor, rimWidth))
            {
                g.DrawPath(softRim, contour);
                g.DrawPath(rim, contour);
            }

            // Tapered 3D Multi-Layered Eyelashes (Thick root -> Razor-fine curved tip!)
            bool hasUpperLashes = (shape == "real_human" || shape == "human" || shape == "cute" || shape == "cat" || shape == "diamond");
            if (hasUpperLashes && blink < 0.78f)
            {
                float hw = w / 2f;
                float hh = curH / 2f;
                int lashCount = shape == "real_human" ? 15 : (shape == "cute" ? 11 : (shape == "diamond" ? 11 : 9));
                Color lashCol = shape == "diamond"
                    ? Color.FromArgb(235, 232, 246, 255)
                    : Color.FromArgb(235, 18, 14, 20);

                using (SolidBrush lashBrush = new SolidBrush(lashCol))
                {
                    for (int i = 0; i < lashCount; i++)
                    {
                        float t = (i + 0.5f) / lashCount; // 0..1 from inner to outer corner
                        float lx = cx - hw * 0.80f + t * (w * 0.84f);
                        float arch = (float)Math.Sin(t * Math.PI);
                        float ly = cy - hh * arch * (shape == "cute" ? 0.96f : 1.02f);

                        // Natural outward sweep + organic pairing clumping
                        float pairNudge = ((i % 2 == 0) ? 0.7f : -0.5f);
                        float fan = (t - 0.36f) * (shape == "cute" ? 13.5f : 12.0f) + pairNudge;
                        float baseLen = shape == "cute" ? 7.2f : (shape == "real_human" ? 6.4f : 5.6f);
                        float len = baseLen + arch * 3.2f + (t > 0.65f ? 1.6f : 0f);
                        float rootHalfW = shape == "cute" ? 1.15f : 0.82f;

                        DrawTaperedLash(g, lashBrush, lx, ly, fan, -len, rootHalfW);
                    }
                }

                // Delicate Realistic Lower Eyelashes for Real Human & Cute Kawaii!
                if (shape == "real_human" || shape == "cute" || shape == "diamond")
                {
                    int lowCount = shape == "real_human" ? 10 : 7;
                    Color lowCol = shape == "diamond"
                        ? Color.FromArgb(175, 225, 242, 255)
                        : Color.FromArgb(155, 28, 20, 24);
                    using (SolidBrush lowBrush = new SolidBrush(lowCol))
                    {
                        for (int i = 0; i < lowCount; i++)
                        {
                            float t = 0.16f + (i / (float)Math.Max(1, lowCount - 1)) * 0.74f;
                            float lx = cx - hw * 0.82f + t * (w * 0.84f);
                            float arch = (float)Math.Sin(t * Math.PI);
                            float ly = cy + hh * arch * 0.98f;
                            float fan = (t - 0.45f) * 7.5f;
                            float len = 2.8f + arch * 1.6f;
                            DrawTaperedLash(g, lowBrush, lx, ly, fan, len, 0.48f);
                        }
                    }
                }

                // Winged eyeliner flick on Cat & Cute eyes
                if (shape == "cat" || shape == "cute")
                {
                    using (Pen wing = new Pen(rimColor, 2.3f))
                    {
                        wing.EndCap = LineCap.Round;
                        g.DrawBezier(wing, cx + hw - 2f, cy, cx + hw + 4f, cy - 2.5f, cx + hw + 7f, cy - 6.5f, cx + hw + 9.5f, cy - 9.0f);
                    }
                }
            }
        }

        private static void DrawTaperedLash(Graphics g, Brush brush, float rx, float ry, float dx, float dy, float rootHalfW)
        {
            float tipX = rx + dx;
            float tipY = ry + dy;
            float c1x = rx + dx * 0.35f;
            float c1y = ry + dy * 0.58f;
            float c2x = rx + dx * 0.78f;
            float c2y = ry + dy * 0.92f;

            using (GraphicsPath lp = new GraphicsPath())
            {
                lp.AddBezier(rx - rootHalfW, ry, c1x - rootHalfW * 0.45f, c1y, c2x - rootHalfW * 0.15f, c2y, tipX, tipY);
                lp.AddBezier(tipX, tipY, c2x + rootHalfW * 0.15f, c2y, c1x + rootHalfW * 0.45f, c1y, rx + rootHalfW, ry);
                lp.CloseFigure();
                g.FillPath(brush, lp);
            }
        }

        private static GraphicsPath CreateEyeContour(string shape, float cx, float cy, float w, float h)
        {
            GraphicsPath path = new GraphicsPath();
            float hw = w / 2f;
            float hh = h / 2f;

            if (shape == "owl")
            {
                path.AddEllipse(cx - hw, cy - hh, w, h);
                return path;
            }

            if (shape == "cute")
            {
                // Rounded expressive anime/doe eye contour with high arch
                path.AddBezier(
                    cx - hw, cy + 2.2f,
                    cx - hw * 0.62f, cy - hh * 1.44f,
                    cx + hw * 0.62f, cy - hh * 1.44f,
                    cx + hw, cy + 0.5f);
                path.AddBezier(
                    cx + hw, cy + 0.5f,
                    cx + hw * 0.55f, cy + hh * 1.28f,
                    cx - hw * 0.55f, cy + hh * 1.28f,
                    cx - hw, cy + 2.2f);
                path.CloseFigure();
                return path;
            }

            if (shape == "real_human")
            {
                // Authentic asymmetric human almond contour (medial peak slightly nasal, gentle lateral tilt)
                float innerY = cy + 1.6f;
                float outerY = cy - 0.9f;
                path.AddBezier(
                    cx - hw, innerY,
                    cx - hw * 0.48f, cy - hh * 1.42f,
                    cx + hw * 0.42f, cy - hh * 1.36f,
                    cx + hw, outerY);
                path.AddBezier(
                    cx + hw, outerY,
                    cx + hw * 0.46f, cy + hh * 1.34f,
                    cx - hw * 0.42f, cy + hh * 1.28f,
                    cx - hw, innerY);
                path.CloseFigure();
                return path;
            }

            float leftY = (shape == "wolf" || shape == "phoenix" || shape == "falcon") ? cy + 2.4f : (shape == "cat" ? cy + 1.8f : cy);
            float rightY = (shape == "wolf" || shape == "phoenix" || shape == "falcon") ? cy - 2.6f : (shape == "cat" ? cy - 2.0f : cy);
            float ctrlX = (shape == "cat" || shape == "dragon" || shape == "phoenix") ? hw * 0.44f : hw * 0.54f;

            path.AddBezier(
                cx - hw, leftY,
                cx - ctrlX, cy - hh * 1.38f,
                cx + ctrlX, cy - hh * 1.38f,
                cx + hw, rightY);
            path.AddBezier(
                cx + hw, rightY,
                cx + ctrlX, cy + hh * 1.34f,
                cx - ctrlX, cy + hh * 1.34f,
                cx - hw, leftY);
            path.CloseFigure();
            return path;
        }
    }

    // -----------------------------------------------------------------------
    // Single-Worker LIFO STA Windows Shell Thumbnail Provider (Zero Thread-Storm!)
    // -----------------------------------------------------------------------

    public static class ThumbnailProvider
    {
        private class ThumbJob
        {
            public string Path;
            public string Category;
            public Action OnReady;
        }

        private const int ThumbSize = 44;
        private const int MaxCache = 800;
        private static readonly object CacheLock = new object();
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static readonly Queue<string> CacheOrder = new Queue<string>();
        private static readonly Dictionary<string, Bitmap> FallbackCache = new Dictionary<string, Bitmap>();
        private static readonly Dictionary<string, Bitmap> ColorSwatchCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        private static readonly object QueueLock = new object();
        private static readonly Stack<ThumbJob> JobStack = new Stack<ThumbJob>();
        private static readonly HashSet<string> PendingPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly AutoResetEvent WakeSignal = new AutoResetEvent(false);
        private static bool _workerStarted;
        public static Func<string, Bitmap> VaultThumbResolver;

        public static void ClearVaultCache()
        {
            lock (CacheLock)
            {
                List<string> toRemove = new List<string>();
                foreach (KeyValuePair<string, Bitmap> kv in Cache)
                {
                    if (kv.Key.StartsWith("vault://", StringComparison.OrdinalIgnoreCase))
                        toRemove.Add(kv.Key);
                }
                for (int i = 0; i < toRemove.Count; i++)
                {
                    Bitmap old;
                    if (Cache.TryGetValue(toRemove[i], out old))
                    {
                        Cache.Remove(toRemove[i]);
                        try { if (old != null) old.Dispose(); } catch { }
                    }
                }
            }
        }

        public static void RemovePathFromCache(string path, bool isDir)
        {
            if (string.IsNullOrEmpty(path)) return;
            string prefix = path.TrimEnd('\\', '/') + "\\";
            lock (CacheLock)
            {
                List<string> toRemove = new List<string>();
                foreach (KeyValuePair<string, Bitmap> kv in Cache)
                {
                    if (string.Equals(kv.Key, path, StringComparison.OrdinalIgnoreCase) ||
                        (isDir && kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    {
                        toRemove.Add(kv.Key);
                    }
                }
                for (int i = 0; i < toRemove.Count; i++)
                {
                    Bitmap old;
                    if (Cache.TryGetValue(toRemove[i], out old))
                    {
                        Cache.Remove(toRemove[i]);
                        try { if (old != null) old.Dispose(); } catch { }
                    }
                }
            }
        }

        public static Bitmap ExtractLargePreview(string path, int targetSize)
        {
            if (string.IsNullOrEmpty(path)) return null;
            bool isShellApp = path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase);
            if (!isShellApp && !File.Exists(path) && !Directory.Exists(path)) return null;

            NativeMethods.IShellItemImageFactory factory = null;
            Guid guid = ImageFactoryGuid;
            try
            {
                int hr = NativeMethods.SHCreateItemFromParsingName(path, IntPtr.Zero, ref guid, out factory);
                if (hr != 0 || factory == null) return null;
                IntPtr hBitmap = IntPtr.Zero;
                try
                {
                    hr = factory.GetImage(
                        new NativeMethods.SIZE(targetSize, targetSize),
                        NativeMethods.SIIGBF.SIIGBF_BIGGERSIZEOK | NativeMethods.SIIGBF.SIIGBF_RESIZETOFIT,
                        out hBitmap);
                    if (hr != 0 || hBitmap == IntPtr.Zero) return null;
                    using (Bitmap fromHbm = Image.FromHbitmap(hBitmap))
                    {
                        return new Bitmap(fromHbm);
                    }
                }
                finally
                {
                    if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                }
            }
            catch { return null; }
            finally
            {
                if (factory != null) Marshal.ReleaseComObject(factory);
            }
        }

        private static readonly Guid ImageFactoryGuid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");

        private static void EnsureWorkerStarted()
        {
            if (_workerStarted) return;
            lock (QueueLock)
            {
                if (_workerStarted) return;
                _workerStarted = true;
                Thread worker = new Thread(WorkerLoop);
                worker.IsBackground = true;
                worker.Priority = ThreadPriority.BelowNormal;
                worker.SetApartmentState(ApartmentState.STA);
                worker.Start();
            }
        }

        private static void WorkerLoop()
        {
            while (true)
            {
                ThumbJob job = null;
                lock (QueueLock)
                {
                    if (JobStack.Count > 0)
                    {
                        job = JobStack.Pop();
                    }
                }

                if (job == null)
                {
                    WakeSignal.WaitOne();
                    continue;
                }

                try
                {
                    GetOrExtract(job.Path, job.Category);
                }
                catch { }
                finally
                {
                    lock (QueueLock)
                    {
                        PendingPaths.Remove(job.Path);
                    }
                }

                if (job.OnReady != null)
                {
                    try { job.OnReady(); } catch { }
                }
            }
        }

        public static void EnqueueRequest(string path, string category, Action onReady)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (TryGetCached(path) != null) return;

            EnsureWorkerStarted();
            lock (QueueLock)
            {
                if (PendingPaths.Contains(path)) return;
                PendingPaths.Add(path);
                ThumbJob j = new ThumbJob();
                j.Path = path;
                j.Category = category;
                j.OnReady = onReady;
                JobStack.Push(j);
            }
            WakeSignal.Set();
        }

        public static void ClearQueue()
        {
            lock (QueueLock)
            {
                JobStack.Clear();
                PendingPaths.Clear();
            }
        }

        public static Bitmap TryGetCached(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            lock (CacheLock)
            {
                Bitmap bmp;
                if (Cache.TryGetValue(path, out bmp)) return bmp;
            }
            return null;
        }

        public static Bitmap GetColorSwatchBadge(string hexText)
        {
            lock (CacheLock)
            {
                Bitmap existing;
                if (ColorSwatchCache.TryGetValue(hexText, out existing)) return existing;

                Color col;
                if (!GraphicsHelper.TryParseHexColor(hexText, out col))
                    return GetFallbackBadge("clipboard");

                Bitmap bmp = new Bitmap(ThumbSize, ThumbSize);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    GraphicsHelper.FillAndStrokeRounded(g, 1f, 1f, ThumbSize - 3f, ThumbSize - 3f, 10f, col, Color.FromArgb(180, 255, 255, 255), 1.4f);
                }
                if (ColorSwatchCache.Count < 120) ColorSwatchCache[hexText] = bmp;
                return bmp;
            }
        }

        public static Bitmap GetFallbackBadge(string category)
        {
            lock (CacheLock)
            {
                Bitmap existing;
                if (FallbackCache.TryGetValue(category, out existing)) return existing;
                Bitmap created = CreateFallbackBadge(category, ThumbSize);
                FallbackCache[category] = created;
                return created;
            }
        }

        public static Bitmap GetOrExtract(string path, string category)
        {
            Bitmap cached = TryGetCached(path);
            if (cached != null) return cached;

            if (!string.IsNullOrEmpty(path) && path.StartsWith("vault://", StringComparison.OrdinalIgnoreCase))
            {
                Bitmap vBmp = null;
                try
                {
                    if (VaultThumbResolver != null) vBmp = VaultThumbResolver(path);
                }
                catch { }
                if (vBmp != null)
                {
                    lock (CacheLock)
                    {
                        if (!Cache.ContainsKey(path))
                        {
                            Cache[path] = vBmp;
                            CacheOrder.Enqueue(path);
                        }
                    }
                    return vBmp;
                }
                return CreateFallbackBadge("vault", ThumbSize);
            }

            Bitmap raw = null;
            try { raw = ExtractViaShell(path, category == "apps" || category == "docs" || category == "shelf"); } catch { }

            if (raw == null && (category == "apps" || category == "shelf"))
            {
                try
                {
                    if (File.Exists(path))
                    {
                        using (Icon ico = Icon.ExtractAssociatedIcon(path))
                        {
                            if (ico != null) raw = ico.ToBitmap();
                        }
                    }
                }
                catch { }
            }

            if (raw == null && category == "images")
            {
                try
                {
                    using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (Image img = Image.FromStream(fs, false, false))
                    {
                        raw = new Bitmap(ThumbSize, ThumbSize);
                        using (Graphics g = Graphics.FromImage(raw))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(img, 0, 0, ThumbSize, ThumbSize);
                        }
                    }
                }
                catch { }
            }

            Bitmap styled = raw != null
                ? CreateRoundedThumbnail(raw, ThumbSize, 10, category == "images" || category == "video")
                : CreateFallbackBadge(category, ThumbSize);

            if (raw != null) raw.Dispose();

            lock (CacheLock)
            {
                if (!Cache.ContainsKey(path))
                {
                    if (CacheOrder.Count >= MaxCache)
                    {
                        string oldest = CacheOrder.Dequeue();
                        Cache.Remove(oldest);
                    }
                    Cache[path] = styled;
                    CacheOrder.Enqueue(path);
                }
            }
            return styled;
        }

        private static Bitmap ExtractViaShell(string path, bool preferIcon)
        {
            bool isShellApp = path != null && path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase);
            if (!isShellApp && !File.Exists(path) && !Directory.Exists(path)) return null;

            NativeMethods.IShellItemImageFactory factory = null;
            Guid guid = ImageFactoryGuid;
            int hr = NativeMethods.SHCreateItemFromParsingName(path, IntPtr.Zero, ref guid, out factory);
            if (hr != 0 || factory == null) return null;

            IntPtr hBitmap = IntPtr.Zero;
            try
            {
                NativeMethods.SIIGBF flags = preferIcon
                    ? NativeMethods.SIIGBF.SIIGBF_BIGGERSIZEOK
                    : (NativeMethods.SIIGBF.SIIGBF_BIGGERSIZEOK | NativeMethods.SIIGBF.SIIGBF_RESIZETOFIT);

                hr = factory.GetImage(new NativeMethods.SIZE(ThumbSize * 2, ThumbSize * 2), flags, out hBitmap);
                if (hr != 0 || hBitmap == IntPtr.Zero) return null;

                using (Bitmap fromHbm = Image.FromHbitmap(hBitmap))
                {
                    return new Bitmap(fromHbm);
                }
            }
            finally
            {
                if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                if (factory != null) Marshal.ReleaseComObject(factory);
            }
        }

        private static Bitmap CreateRoundedThumbnail(Bitmap src, int size, int radius, bool coverCrop)
        {
            Bitmap dst = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                using (GraphicsPath clip = GraphicsHelper.CreateRoundedRect(0, 0, size - 1, size - 1, radius))
                {
                    g.SetClip(clip);
                    if (coverCrop && src.Width > 0 && src.Height > 0)
                    {
                        float scale = Math.Max((float)size / src.Width, (float)size / src.Height);
                        float dw = src.Width * scale;
                        float dh = src.Height * scale;
                        g.DrawImage(src, (size - dw) / 2f, (size - dh) / 2f, dw, dh);
                    }
                    else
                    {
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(40, 40, 48)))
                        {
                            g.FillRectangle(bg, 0, 0, size, size);
                        }
                        int pad = 5;
                        g.DrawImage(src, pad, pad, size - pad * 2, size - pad * 2);
                    }
                    g.ResetClip();
                    using (Pen border = new Pen(Color.FromArgb(55, 255, 255, 255), 1f))
                    {
                        g.DrawPath(border, clip);
                    }
                }
            }
            return dst;
        }

        private static Bitmap CreateFallbackBadge(string category, int size)
        {
            CategoryMeta meta = FileIndexStore.GetCategoryMeta(category);
            Bitmap dst = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                GraphicsHelper.FillAndStrokeRounded(g, 0.5f, 0.5f, size - 1.5f, size - 1.5f, 10, meta.GlowBg, Color.FromArgb(110, meta.Accent), 1f);

                using (Font f = new Font("Segoe UI Emoji", 13.5f, FontStyle.Regular))
                using (SolidBrush br = new SolidBrush(meta.Accent))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(meta.Icon, f, br, new RectangleF(0, 0, size, size), sf);
                }
            }
            return dst;
        }
    }

    // -----------------------------------------------------------------------
    // Virtualized 60fps Inertial-Scrolling Card List + Drag-Out + Keyboard Nav
    // -----------------------------------------------------------------------

    internal class VirtualCardList : Control
    {
        public const int ItemStride = 62;
        public const int CardHeight = 56;

        private static readonly Color ColBg = Color.FromArgb(15, 16, 22);
        private static readonly Color ColText = Color.FromArgb(248, 248, 252);
        private static readonly Color ColMuted = Color.FromArgb(148, 148, 164);

        private List<IndexedItem> _items = new List<IndexedItem>();
        private HashSet<string> _pinnedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _emptyMessage = L10n.T("لا توجد عناصر مطابقة", "No matching items");
        private float _scrollY;
        private float _targetScrollY;
        private float _scrollbarAlpha;
        private int _hoveredIndex = -1;
        private int _selectedIndex = -1;
        private bool _hoveringPreviewBtn;

        private Point _mouseDownPt;
        private int _mouseDownIdx = -1;
        private bool _dragInitiated;
        private bool _downOnPreviewBtn;

        private readonly Font _nameFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private readonly Font _metaFont = new Font("Segoe UI", 7.8f, FontStyle.Regular);
        private readonly Font _badgeFont = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        private readonly Font _emptyFont = new Font("Segoe UI", 9.8f, FontStyle.Regular);

        public event Action<IndexedItem> ItemLeftClicked;
        public event Action<IndexedItem, Point> ItemRightClicked;
        public event Action<IndexedItem> ItemPreviewRequested;
        public event Action<bool> DragOutStateChanged;

        public VirtualCardList()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = ColBg;
            Cursor = Cursors.Hand;
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
        }

        public IndexedItem GetSelectedOrFirstItem()
        {
            if (_items == null || _items.Count == 0) return null;
            if (_selectedIndex >= 0 && _selectedIndex < _items.Count) return _items[_selectedIndex];
            if (_hoveredIndex >= 0 && _hoveredIndex < _items.Count) return _items[_hoveredIndex];
            return _items[0];
        }

        public void SelectRelative(int delta)
        {
            if (_items == null || _items.Count == 0) return;
            int next = _selectedIndex < 0 ? 0 : (_selectedIndex + delta);
            if (next < 0) next = 0;
            if (next >= _items.Count) next = _items.Count - 1;
            _selectedIndex = next;
            EnsureVisible(_selectedIndex);
            Invalidate();
        }

        private void EnsureVisible(int idx)
        {
            if (idx < 0 || idx >= _items.Count) return;
            float top = idx * ItemStride;
            float bot = top + CardHeight;
            if (top < _targetScrollY)
            {
                _targetScrollY = Math.Max(0f, top - 4f);
            }
            else if (bot > _targetScrollY + Height)
            {
                _targetScrollY = Math.Min(MaxScroll(), bot - Height + 6f);
            }
            _scrollbarAlpha = 210f;
        }

        public void SetData(List<IndexedItem> items, HashSet<string> pinned, string emptyMessage, bool autoSelectFirst)
        {
            _items = items ?? new List<IndexedItem>();
            _pinnedSet = pinned ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _emptyMessage = emptyMessage;
            _scrollY = 0f;
            _targetScrollY = 0f;
            _hoveredIndex = -1;
            _selectedIndex = (autoSelectFirst && _items.Count > 0) ? 0 : -1;
            ThumbnailProvider.ClearQueue();
            Invalidate();
        }

        private float MaxScroll()
        {
            int contentH = _items.Count * ItemStride;
            return Math.Max(0f, contentH - Height + 4f);
        }

        public bool IsAnimating()
        {
            return Math.Abs(_targetScrollY - _scrollY) > 0.4f || _scrollbarAlpha > 0f;
        }

        public void StepAnimation()
        {
            bool dirty = false;
            float diff = _targetScrollY - _scrollY;
            if (Math.Abs(diff) > 0.4f)
            {
                _scrollY += diff * 0.28f;
                _scrollbarAlpha = 210f;
                dirty = true;
            }
            else if (_scrollY != _targetScrollY)
            {
                _scrollY = _targetScrollY;
                dirty = true;
            }

            if (_scrollbarAlpha > 0f && Math.Abs(diff) <= 0.4f)
            {
                _scrollbarAlpha = Math.Max(0f, _scrollbarAlpha - 8f);
                dirty = true;
            }

            if (dirty) Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            float max = MaxScroll();
            if (max <= 0f) return;
            float step = (e.Delta / 120f) * ItemStride * 1.35f;
            _targetScrollY = Math.Max(0f, Math.Min(max, _targetScrollY - step));
            _scrollbarAlpha = 220f;
            Invalidate();
        }

        private Rectangle GetPreviewBtnRect(float cardY)
        {
            int cardW = Width - 10;
            return L10n.IsEn
                ? new Rectangle(cardW - 81, (int)cardY + 8, 25, 20)
                : new Rectangle(56, (int)cardY + 8, 25, 20);
        }

        private bool IsPreviewHit(int mx, int my, int idx)
        {
            if (idx < 0 || idx >= _items.Count) return false;
            IndexedItem it = _items[idx];
            if (it.ActionKind == CardActionKind.CalcResult ||
                it.ActionKind == CardActionKind.SystemCommand ||
                it.ActionKind == CardActionKind.WebUrl) return false;

            float y = idx * ItemStride - _scrollY;
            return GetPreviewBtnRect(y).Contains(mx, my);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _mouseDownPt = e.Location;
                _mouseDownIdx = HitTest(e.Y);
                _dragInitiated = false;
                _downOnPreviewBtn = IsPreviewHit(e.X, e.Y, _mouseDownIdx);
                if (_mouseDownIdx >= 0)
                {
                    _selectedIndex = _mouseDownIdx;
                    Invalidate();
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            // Native OLE File Drag-Out into any external app (WhatsApp, Chrome, Explorer, Discord!)
            if ((e.Button & MouseButtons.Left) != 0 && _mouseDownIdx >= 0 && _mouseDownIdx < _items.Count && !_dragInitiated && !_downOnPreviewBtn)
            {
                if (Math.Abs(e.X - _mouseDownPt.X) > 7 || Math.Abs(e.Y - _mouseDownPt.Y) > 7)
                {
                    IndexedItem dragItem = _items[_mouseDownIdx];
                    if (dragItem.ActionKind == CardActionKind.NormalFile &&
                        !string.IsNullOrEmpty(dragItem.Path) &&
                        !dragItem.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase) &&
                        (File.Exists(dragItem.Path) || Directory.Exists(dragItem.Path)))
                    {
                        _dragInitiated = true;
                        if (DragOutStateChanged != null) DragOutStateChanged(true);
                        try
                        {
                            DataObject dobj = new DataObject(DataFormats.FileDrop, new string[] { dragItem.Path });
                            DoDragDrop(dobj, DragDropEffects.Copy | DragDropEffects.Link);
                        }
                        catch { }
                        finally
                        {
                            if (DragOutStateChanged != null) DragOutStateChanged(false);
                            _mouseDownIdx = -1;
                        }
                        return;
                    }
                }
            }

            int idx = HitTest(e.Y);
            bool prevHit = IsPreviewHit(e.X, e.Y, idx);
            if (idx != _hoveredIndex || prevHit != _hoveringPreviewBtn)
            {
                _hoveredIndex = idx;
                _hoveringPreviewBtn = prevHit;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!_dragInitiated)
            {
                int idx = HitTest(e.Y);
                if (idx >= 0 && idx < _items.Count)
                {
                    IndexedItem it = _items[idx];
                    if (e.Button == MouseButtons.Left)
                    {
                        if (IsPreviewHit(e.X, e.Y, idx))
                        {
                            if (ItemPreviewRequested != null) ItemPreviewRequested(it);
                        }
                        else if (ItemLeftClicked != null)
                        {
                            ItemLeftClicked(it);
                        }
                    }
                    else if (e.Button == MouseButtons.Right)
                    {
                        _selectedIndex = idx;
                        Invalidate();
                        if (ItemRightClicked != null) ItemRightClicked(it, PointToScreen(e.Location));
                    }
                }
            }
            _mouseDownIdx = -1;
            _dragInitiated = false;
            _downOnPreviewBtn = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoveredIndex != -1 || _hoveringPreviewBtn)
            {
                _hoveredIndex = -1;
                _hoveringPreviewBtn = false;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        private int HitTest(int mouseY)
        {
            if (_items.Count == 0) return -1;
            int idx = (int)((mouseY + _scrollY) / ItemStride);
            if (idx < 0 || idx >= _items.Count) return -1;
            float localY = (mouseY + _scrollY) - idx * ItemStride;
            return localY <= CardHeight ? idx : -1;
        }

        private void RequestThumbnailAsync(IndexedItem item)
        {
            ThumbnailProvider.EnqueueRequest(item.Path, item.Category, delegate
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed) Invalidate();
                    });
                }
                catch { }
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(ColBg);

            if (_items.Count == 0)
            {
                TextRenderer.DrawText(g, _emptyMessage, _emptyFont,
                    new Rectangle(12, 0, Width - 24, Height), ColMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.WordBreak);
                return;
            }

            int firstIdx = Math.Max(0, (int)(_scrollY / ItemStride) - 1);
            int lastIdx = Math.Min(_items.Count - 1, firstIdx + (Height / ItemStride) + 3);
            int cardW = Width - 10;

            for (int i = firstIdx; i <= lastIdx; i++)
            {
                IndexedItem item = _items[i];
                float y = i * ItemStride - _scrollY;
                if (y + CardHeight < 0 || y > Height) continue;

                CategoryMeta meta = FileIndexStore.GetCategoryMeta(item.Category);
                bool hovered = (i == _hoveredIndex);
                bool selected = (i == _selectedIndex);
                bool activeHighlight = hovered || selected;
                bool pinned = !string.IsNullOrEmpty(item.Path) && _pinnedSet.Contains(item.Path);

                Color topFill = activeHighlight ? Color.FromArgb(46, 49, 64) : Color.FromArgb(30, 32, 42);
                Color botFill = activeHighlight ? Color.FromArgb(34, 36, 49) : Color.FromArgb(22, 23, 30);
                Color border = activeHighlight
                    ? Color.FromArgb(215, meta.Accent)
                    : (pinned ? Color.FromArgb(135, 245, 158, 11) : Color.FromArgb(48, 50, 64));

                using (GraphicsPath cardPath = GraphicsHelper.CreateRoundedRect(1f, y, cardW, CardHeight, 14f))
                using (LinearGradientBrush cardBg = new LinearGradientBrush(new PointF(0, y), new PointF(0, y + CardHeight), topFill, botFill))
                using (Pen cardPen = new Pen(border, activeHighlight ? 1.4f : 1f))
                {
                    g.FillPath(cardBg, cardPath);
                    g.DrawPath(cardPen, cardPath);
                }

                if (activeHighlight)
                {
                    float stripX = L10n.IsEn ? 1.5f : (cardW - 3.5f);
                    using (GraphicsPath strip = GraphicsHelper.CreateRoundedRect(stripX, y + 12f, 3f, CardHeight - 24f, 1.5f))
                    using (SolidBrush sBr = new SolidBrush(meta.Accent))
                    {
                        g.FillPath(sBr, strip);
                    }
                }

                // Thumbnail resolution (Smart cards vs Disk files)
                Bitmap thumb;
                if (item.ActionKind == CardActionKind.ClipboardColor && !string.IsNullOrEmpty(item.ExtraPayload))
                {
                    thumb = ThumbnailProvider.GetColorSwatchBadge(item.ExtraPayload);
                }
                else if (item.ActionKind == CardActionKind.CalcResult ||
                         item.ActionKind == CardActionKind.SystemCommand ||
                         item.ActionKind == CardActionKind.WebUrl ||
                         item.ActionKind == CardActionKind.ClipboardText ||
                         item.ActionKind == CardActionKind.ClipboardLink ||
                         item.ActionKind == CardActionKind.NoteItem)
                {
                    thumb = ThumbnailProvider.GetFallbackBadge(item.Category);
                }
                else if (item.ActionKind == CardActionKind.VaultItem)
                {
                    thumb = ThumbnailProvider.TryGetCached(item.Path);
                    if (thumb == null)
                    {
                        thumb = ThumbnailProvider.GetFallbackBadge("vault");
                        RequestThumbnailAsync(item);
                    }
                }
                else
                {
                    thumb = ThumbnailProvider.TryGetCached(item.Path);
                    if (thumb == null)
                    {
                        thumb = ThumbnailProvider.GetFallbackBadge(item.Category);
                        RequestThumbnailAsync(item);
                    }
                }
                bool en = L10n.IsEn;
                float thumbX = en ? 8f : (cardW - 52f);
                g.DrawImage(thumb, thumbX, y + 6f, 44f, 44f);

                // Rank / Pin / Usage badge
                string badgeText = pinned
                    ? "📌"
                    : (item.ActionKind == CardActionKind.CalcResult ? "🧮"
                    : (item.ActionKind == CardActionKind.SystemCommand ? "⚡"
                    : (item.ActionKind == CardActionKind.WebUrl ? "🌐"
                    : (item.ActionKind == CardActionKind.NoteItem ? "📝"
                    : (item.ActionKind == CardActionKind.VaultItem ? "🔐"
                    : (item.Usage > 0 ? string.Format("★ {0}", item.Usage) : string.Format("#{0}", i + 1)))))));
                Color badgeColor = pinned
                    ? Color.FromArgb(245, 158, 11)
                    : (item.Usage > 0 || item.ActionKind != CardActionKind.NormalFile ? meta.Accent : ColMuted);
                Color badgeBg = pinned
                    ? Color.FromArgb(48, 245, 158, 11)
                    : Color.FromArgb(36, 38, 48);

                int badgeX = en ? (cardW - 53) : 9;
                GraphicsHelper.FillAndStrokeRounded(g, badgeX, y + 8f, 44f, 20f, 8f, badgeBg, Color.FromArgb(75, badgeColor), 0.8f);
                TextRenderer.DrawText(g, badgeText, _badgeFont,
                    new Rectangle(badgeX, (int)y + 8, 44, 20), badgeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                // Quick-Look Eye button when hovered/selected
                bool canPreview = item.ActionKind != CardActionKind.CalcResult &&
                                  item.ActionKind != CardActionKind.SystemCommand &&
                                  item.ActionKind != CardActionKind.WebUrl;
                int leftContentStart = en ? 60 : 60;
                int textW = cardW - 120;
                if (activeHighlight && canPreview)
                {
                    Rectangle pvRect = GetPreviewBtnRect(y);
                    bool pvHot = hovered && _hoveringPreviewBtn;
                    Color pvBg = pvHot ? Color.FromArgb(75, meta.Accent.R, meta.Accent.G, meta.Accent.B) : Color.FromArgb(40, 42, 54);
                    GraphicsHelper.FillAndStrokeRounded(g, pvRect.X, pvRect.Y, pvRect.Width, pvRect.Height, 7f, pvBg, Color.FromArgb(120, meta.Accent), 0.9f);
                    TextRenderer.DrawText(g, "👁", _metaFont, pvRect, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    if (!en) leftContentStart = 86;
                    textW = cardW - 146;
                }

                // Extension / Kind tag pill
                string extTag = !string.IsNullOrEmpty(item.CustomExtBadge)
                    ? item.CustomExtBadge
                    : ((item.Path != null && item.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
                        ? "APP"
                        : (Directory.Exists(item.Path ?? "") ? "DIR" : (Path.GetExtension(item.Path ?? "") ?? "").TrimStart('.').ToUpperInvariant()));
                if (extTag.Length > 0 && extTag.Length <= 6)
                {
                    GraphicsHelper.FillAndStrokeRounded(g, badgeX, y + 32f, 44f, 16f, 6f, Color.FromArgb(28, meta.Accent.R, meta.Accent.G, meta.Accent.B), Color.FromArgb(55, meta.Accent), 0.7f);
                    TextRenderer.DrawText(g, extTag, _metaFont,
                        new Rectangle(badgeX, (int)y + 32, 44, 16), meta.Accent,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                TextFormatFlags alignFlag = en ? TextFormatFlags.Left : TextFormatFlags.Right;
                TextRenderer.DrawText(g, item.Name ?? "", _nameFont,
                    new Rectangle(leftContentStart, (int)y + 7, textW, 22), ColText,
                    alignFlag | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

                string sub;
                if (!string.IsNullOrEmpty(item.CustomSubtitle))
                {
                    sub = item.CustomSubtitle;
                }
                else if (item.Path != null && item.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
                {
                    sub = L10n.T("تطبيق متجر ويندوز  •  تشغيل مباشر", "Windows Store App  •  Direct Launch");
                }
                else
                {
                    string dir = Path.GetDirectoryName(item.Path ?? "") ?? "";
                    if (dir.Length > 42) dir = "..." + dir.Substring(dir.Length - 39);
                    string sizeLabel = Directory.Exists(item.Path ?? "") ? L10n.T("مجلد", "Folder") : FileIndexStore.FormatSize(item.Size);
                    sub = string.Format("{0}  •  {1}", dir, sizeLabel);
                }

                TextRenderer.DrawText(g, sub, _metaFont,
                    new Rectangle(60, (int)y + 30, cardW - 120, 18), ColMuted,
                    alignFlag | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }

            float maxScroll = MaxScroll();
            if (maxScroll > 0f && _scrollbarAlpha > 1f)
            {
                float ratio = (float)Height / (_items.Count * ItemStride);
                float barH = Math.Max(26f, Height * ratio);
                float barY = (_scrollY / maxScroll) * (Height - barH - 6f) + 3f;
                int alpha = Math.Min(180, (int)_scrollbarAlpha);
                using (GraphicsPath sbPath = GraphicsHelper.CreateRoundedRect(Width - 6f, barY, 4f, barH, 2f))
                using (SolidBrush sbBrush = new SolidBrush(Color.FromArgb(alpha, 180, 185, 200)))
                {
                    g.FillPath(sbBrush, sbPath);
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    // System Monitor: Game Mode + Configurable CPU Auto-Pause Guard + RAM Telemetry
    // -----------------------------------------------------------------------

    public class SystemMonitor
    {
        public double PauseThreshold { get; set; }
        public bool CpuGuardEnabled { get; set; }
        public double ResumeThreshold
        {
            get { return Math.Max(5.0, PauseThreshold - 5.0); }
        }
        public bool LastPauseWasGame { get; private set; }
        public bool LastPauseWasCpu { get; private set; }

        private static readonly string[] GamePathMarkers = new string[]
        {
            "steamapps\\common", "epic games", "riot games", "rockstar games",
            "ubisoft game launcher\\games", "ea games", "origin games",
            "xboxgames", "gog games", "battle.net"
        };

        private static readonly string[] GameExeKeywords = new string[]
        {
            "gta5", "gtav", "rdr2", "valorant", "cs2", "csgo", "fortnite",
            "minecraft", "eldenring", "cyberpunk", "pubg", "tslgame",
            "overwatch", "apex", "r5apex", "dota2", "league of legends",
            "rocketleague", "fc24", "fc25", "fc26", "fifa", "cod", "warzone",
            "genshinimpact", "robloxplayer", "forzahorizon"
        };

        private static readonly HashSet<string> NonGameFullscreenExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer.exe", "chrome.exe", "msedge.exe", "firefox.exe", "brave.exe",
            "opera.exe", "vlc.exe", "mpv.exe", "wmplayer.exe", "video.ui.exe",
            "photos.exe", "code.exe", "windowsterminal.exe", "cmd.exe",
            "powershell.exe", "mstsc.exe", "eyedock.exe"
        };

        private bool _hasPrevCpu;
        private ulong _prevIdle;
        private ulong _prevKernel;
        private ulong _prevUser;
        private int _coolStreak;
        private readonly uint _selfPid;

        public bool IsPaused { get; private set; }
        public double LastCpuPercent { get; private set; }
        public int LastRamPercent { get; private set; }

        public SystemMonitor()
        {
            _selfPid = (uint)Process.GetCurrentProcess().Id;
            PauseThreshold = 30.0;
            CpuGuardEnabled = true;
            ReadRamPercent();
        }

        public int ReadRamPercent()
        {
            try
            {
                NativeMethods.MEMORYSTATUSEX mem = new NativeMethods.MEMORYSTATUSEX();
                if (NativeMethods.GlobalMemoryStatusEx(mem))
                {
                    LastRamPercent = (int)mem.dwMemoryLoad;
                    return LastRamPercent;
                }
            }
            catch { }
            return LastRamPercent;
        }

        public double ReadCpuPercent()
        {
            NativeMethods.FILETIME idleFt, kernelFt, userFt;
            if (!NativeMethods.GetSystemTimes(out idleFt, out kernelFt, out userFt)) return 0.0;

            ulong idle = idleFt.ToUInt64();
            ulong kernel = kernelFt.ToUInt64();
            ulong user = userFt.ToUInt64();

            if (!_hasPrevCpu)
            {
                _prevIdle = idle; _prevKernel = kernel; _prevUser = user;
                _hasPrevCpu = true;
                return 0.0;
            }

            ulong idleDelta = idle >= _prevIdle ? (idle - _prevIdle) : 0;
            ulong kernelDelta = kernel >= _prevKernel ? (kernel - _prevKernel) : 0;
            ulong userDelta = user >= _prevUser ? (user - _prevUser) : 0;

            _prevIdle = idle; _prevKernel = kernel; _prevUser = user;

            ulong total = kernelDelta + userDelta;
            if (total == 0) return 0.0;

            ulong busy = total > idleDelta ? (total - idleDelta) : 0;
            double pct = Math.Min(100.0, (busy * 100.0) / total);
            LastCpuPercent = pct;
            return pct;
        }

        private bool IsGameProcessPath(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) return false;
            string low = exePath.ToLowerInvariant().Replace('/', '\\');
            string exeName = Path.GetFileName(low);
            if (NonGameFullscreenExes.Contains(exeName)) return false;

            for (int i = 0; i < GamePathMarkers.Length; i++)
            {
                if (low.IndexOf(GamePathMarkers[i], StringComparison.Ordinal) >= 0) return true;
            }

            string stem = Path.GetFileNameWithoutExtension(exeName);
            for (int i = 0; i < GameExeKeywords.Length; i++)
            {
                if (stem.IndexOf(GameExeKeywords[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private string GetForegroundExePath(out IntPtr hwnd)
        {
            hwnd = NativeMethods.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return "";

            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0 || pid == _selfPid) return "";

            IntPtr handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (handle == IntPtr.Zero) return "";

            try
            {
                uint size = 1024;
                StringBuilder sb = new StringBuilder((int)size);
                return NativeMethods.QueryFullProcessImageName(handle, 0, sb, ref size) ? sb.ToString() : "";
            }
            finally
            {
                NativeMethods.CloseHandle(handle);
            }
        }

        private bool IsWindowFullscreen(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            StringBuilder cls = new StringBuilder(64);
            NativeMethods.GetClassName(hwnd, cls, cls.Capacity);
            string clsName = cls.ToString();
            if (clsName == "Progman" || clsName == "WorkerW" ||
                clsName == "Shell_TrayWnd" || clsName == "Shell_SecondaryTrayWnd") return false;

            NativeMethods.RECT rect;
            if (!NativeMethods.GetWindowRect(hwnd, out rect)) return false;

            IntPtr mon = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (mon == IntPtr.Zero) return false;

            NativeMethods.MONITORINFO mi = new NativeMethods.MONITORINFO();
            mi.cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
            if (!NativeMethods.GetMonitorInfo(mon, ref mi)) return false;

            NativeMethods.RECT mr = mi.rcMonitor;
            return rect.Left <= mr.Left + 2 && rect.Top <= mr.Top + 2 &&
                   rect.Right >= mr.Right - 2 && rect.Bottom >= mr.Bottom - 2;
        }

        public bool IsGameRunning()
        {
            try
            {
                int state;
                if (NativeMethods.SHQueryUserNotificationState(out state) == 0 &&
                    state == NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN) return true;
            }
            catch { }

            try
            {
                IntPtr hwnd;
                string exePath = GetForegroundExePath(out hwnd);
                if (string.IsNullOrEmpty(exePath)) return false;
                if (IsGameProcessPath(exePath)) return true;

                string exeName = Path.GetFileName(exePath);
                if (!NonGameFullscreenExes.Contains(exeName) && IsWindowFullscreen(hwnd)) return true;
            }
            catch { }

            return false;
        }

        public bool Evaluate()
        {
            double cpu = ReadCpuPercent();
            ReadRamPercent();
            return EvaluateWithCpu(cpu, false);
        }

        public bool ReevaluateImmediate()
        {
            return EvaluateWithCpu(LastCpuPercent, true);
        }

        private bool EvaluateWithCpu(double cpu, bool immediateResume)
        {
            bool game = IsGameRunning();
            bool cpuOver = CpuGuardEnabled && cpu >= PauseThreshold;
            LastPauseWasGame = game;
            LastPauseWasCpu = cpuOver;

            if (game || cpuOver)
            {
                IsPaused = true;
                _coolStreak = 0;
                return true;
            }

            if (IsPaused)
            {
                if (immediateResume || !CpuGuardEnabled || cpu < ResumeThreshold)
                {
                    if (immediateResume || !CpuGuardEnabled)
                    {
                        IsPaused = false;
                        _coolStreak = 0;
                    }
                    else
                    {
                        _coolStreak++;
                        if (_coolStreak >= 2)
                        {
                            IsPaused = false;
                            _coolStreak = 0;
                        }
                    }
                }
                else
                {
                    _coolStreak = 0;
                }
            }

            return IsPaused;
        }
    }

    // -----------------------------------------------------------------------
    // Smart High-Accuracy Drive Scanner + Live FileSystemWatcher + Shelf + Clipboard Vault
    // -----------------------------------------------------------------------

    public class FileIndexStore
    {
        private const long MinImageBytesDeepScan = 35 * 1024;
        private const long MinImageBytesLive = 3 * 1024;
        private const int MaxItemsPerCategory = 1500;
        private const int MaxClipboardEntries = 65;

        public static readonly CategoryMeta[] Categories = new CategoryMeta[]
        {
            new CategoryMeta("apps", "التطبيقات", "Apps", "⚡", Color.FromArgb(10, 132, 255), Color.FromArgb(20, 38, 66)),
            new CategoryMeta("images", "صور", "Images", "🖼", Color.FromArgb(191, 90, 242), Color.FromArgb(50, 24, 66)),
            new CategoryMeta("video", "فيديو", "Video", "🎬", Color.FromArgb(255, 55, 95), Color.FromArgb(64, 22, 36)),
            new CategoryMeta("audio", "صوت", "Audio", "🎵", Color.FromArgb(48, 209, 88), Color.FromArgb(18, 52, 32)),
            new CategoryMeta("docs", "ملفات", "Files", "📄", Color.FromArgb(255, 159, 10), Color.FromArgb(62, 40, 14)),
            new CategoryMeta("shelf", "الرف", "Shelf", "🧲", Color.FromArgb(6, 182, 212), Color.FromArgb(14, 48, 58)),
            new CategoryMeta("clipboard", "الحافظة", "Clipboard", "📋", Color.FromArgb(244, 63, 94), Color.FromArgb(58, 20, 32)),
            new CategoryMeta("notes", "ملاحظات", "Notes", "📝", Color.FromArgb(234, 179, 8), Color.FromArgb(56, 44, 14)),
            new CategoryMeta("vault", "خزنة", "Vault", "🔐", Color.FromArgb(16, 185, 129), Color.FromArgb(14, 52, 42))
        };

        private static readonly HashSet<string> AppExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".lnk", ".exe" };

        private static readonly HashSet<string> ImageExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".heic", ".tiff" };

        private static readonly HashSet<string> VideoExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".flv", ".m4v" };

        private static readonly HashSet<string> AudioExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".m4a", ".wma", ".opus" };

        private static readonly HashSet<string> DocExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt", ".md", ".json", ".rtf", ".csv", ".odt", ".ods", ".odp", ".epub",
            ".zip", ".rar", ".7z", ".tar", ".gz"
        };

        public static readonly HashSet<string> PreviewableTextExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".txt", ".md", ".json", ".csv", ".log", ".ini", ".xml", ".html", ".css",
            ".js", ".ts", ".py", ".cs", ".bat", ".ps1", ".sql", ".yaml", ".yml"
        };

        private static readonly HashSet<string> IgnoredDocStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "license", "licence", "readme", "notice", "third_party", "third-party",
            "changelog", "changes", "copying", "authors", "eula", "credits", "install"
        };

        private static readonly HashSet<string> SkipDirsAll = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "$recycle.bin", "system volume information", "windows", "winsxs",
            "recovery", "perflogs", "msocache", "node_modules", ".git", ".svn",
            "__pycache__", ".venv", "venv", "site-packages", "package cache",
            "temp", "tmp", "cache", "caches", "code cache", "gpucache"
        };

        private static readonly string[] SkipDirsMedia = new string[]
        {
            "program files", "program files (x86)", "programdata", "appdata", "windowsapps",
            "intel", "amd", "nvidia", "sqldeveloper", "oracle", "jdk", "jre", "java",
            "android", "gradle", "maven", "nuget", "npm", "steamapps", "epic games",
            "riot games", "ubisoft", "origin games", "ea games", "xboxgames",
            "\\ide\\", "\\themes\\", "\\welcomeimages\\", "\\resources\\", "\\locales\\",
            "\\plugins\\", "\\extensions\\", "\\packages\\", "\\bin\\", "\\lib\\", "\\sdk\\",
            "\\icons\\", "\\thumbnails\\", "\\thumbs\\", "\\emojis\\", "\\stickers\\"
        };

        private static readonly string[] IgnoredExeTokens = new string[]
        {
            "unins", "uninstall", "setup", "install", "updater", "update",
            "crashpad", "crashreport", "helper", "elevat", "redist",
            "vcredist", "dxsetup", "launcher_helper", "notification_helper",
            "backgroundtask", "service", "daemon", "worker"
        };

        private readonly object _sync = new object();
        private readonly ManualResetEventSlim _runGate = new ManualResetEventSlim(true);
        private Dictionary<string, List<IndexedItem>> _items = new Dictionary<string, List<IndexedItem>>();
        private Dictionary<string, int> _usage = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> _pinned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private List<IndexedItem> _shelfItems = new List<IndexedItem>();
        private List<ClipboardEntry> _clipboardEntries = new List<ClipboardEntry>();
        private List<NoteEntry> _notes = new List<NoteEntry>();
        private List<CustomFaceProfile> _customFaces = new List<CustomFaceProfile>();

        private readonly List<FileSystemWatcher> _watchers = new List<FileSystemWatcher>();
        private readonly object _watchQueueLock = new object();
        private readonly HashSet<string> _pendingLiveUpserts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _pendingLiveDeletes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private System.Threading.Timer _watchFlushTimer;
        private Action _onRealtimeMutated;

        public string DataDir { get; private set; }
        public string IndexPath { get; private set; }
        public string SettingsPath { get; private set; }
        public string ShelfPath { get; private set; }
        public string ClipboardPath { get; private set; }
        public string NotesPath { get; private set; }
        public string CustomFacesPath { get; private set; }
        public string CustomFacesDir { get; private set; }
        public const int CurrentIndexVersion = 3;
        public int IndexVersion { get; private set; }
        public long LastScanUtcTicks { get; private set; }
        public volatile bool IsScanning;

        public FileIndexStore()
        {
            DataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EyeDock");
            IndexPath = Path.Combine(DataDir, "index.json");
            SettingsPath = Path.Combine(DataDir, "settings.json");
            ShelfPath = Path.Combine(DataDir, "shelf.json");
            ClipboardPath = Path.Combine(DataDir, "clipboard.json");
            NotesPath = Path.Combine(DataDir, "notes.json");
            CustomFacesPath = Path.Combine(DataDir, "custom_faces.json");
            CustomFacesDir = Path.Combine(DataDir, "faces");

            for (int i = 0; i < 5; i++)
            {
                _items[Categories[i].Key] = new List<IndexedItem>();
            }
            Load();
            LoadShelf();
            LoadClipboard();
            LoadNotes();
            LoadCustomFaces();
        }

        public static CategoryMeta GetCategoryMeta(string key)
        {
            for (int i = 0; i < Categories.Length; i++)
            {
                if (Categories[i].Key == key) return Categories[i];
            }
            return Categories[0];
        }

        public EyeSettings LoadSettings()
        {
            if (!File.Exists(SettingsPath)) return new EyeSettings();
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(EyeSettings));
                using (FileStream fs = File.OpenRead(SettingsPath))
                {
                    EyeSettings s = ser.ReadObject(fs) as EyeSettings;
                    if (s != null)
                    {
                        s.Normalize();
                        return s;
                    }
                }
            }
            catch { }
            return new EyeSettings();
        }

        public void SaveSettings(EyeSettings settings)
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(EyeSettings));
                using (FileStream fs = File.Create(SettingsPath))
                {
                    ser.WriteObject(fs, settings);
                }
            }
            catch { }
        }

        // -- Shelf Management (Magnetic Drag & Drop Floating Shelf) --

        private void LoadShelf()
        {
            if (!File.Exists(ShelfPath)) return;
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ShelfPayload));
                using (FileStream fs = File.OpenRead(ShelfPath))
                {
                    ShelfPayload p = ser.ReadObject(fs) as ShelfPayload;
                    if (p != null && p.Items != null)
                    {
                        lock (_sync)
                        {
                            _shelfItems.Clear();
                            for (int i = 0; i < p.Items.Count; i++)
                            {
                                IndexedItem it = p.Items[i];
                                if (it == null || string.IsNullOrEmpty(it.Path)) continue;
                                if (File.Exists(it.Path) || Directory.Exists(it.Path))
                                {
                                    it.Category = "shelf";
                                    it.ActionKind = CardActionKind.NormalFile;
                                    _shelfItems.Add(it);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public void SaveShelf()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                ShelfPayload p = new ShelfPayload();
                lock (_sync)
                {
                    p.Items = new List<IndexedItem>(_shelfItems);
                }
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ShelfPayload));
                string tmp = ShelfPath + ".tmp";
                using (FileStream fs = File.Create(tmp))
                {
                    ser.WriteObject(fs, p);
                }
                if (File.Exists(ShelfPath)) File.Delete(ShelfPath);
                File.Move(tmp, ShelfPath);
            }
            catch { }
        }

        public int AddPathsToShelf(string[] paths)
        {
            if (paths == null || paths.Length == 0) return 0;
            int added = 0;
            long now = DateTime.UtcNow.Ticks;
            lock (_sync)
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    string p = paths[i];
                    if (string.IsNullOrEmpty(p)) continue;
                    bool isFile = File.Exists(p);
                    bool isDir = !isFile && Directory.Exists(p);
                    if (!isFile && !isDir) continue;

                    _shelfItems.RemoveAll(delegate(IndexedItem x)
                    {
                        return string.Equals(x.Path, p, StringComparison.OrdinalIgnoreCase);
                    });

                    IndexedItem item = new IndexedItem();
                    item.Name = Path.GetFileName(p.TrimEnd('\\', '/'));
                    if (string.IsNullOrEmpty(item.Name)) item.Name = p;
                    item.Path = p;
                    item.Category = "shelf";
                    item.Size = isFile ? SafeFileLength(p) : 0;
                    item.LastWriteUtcTicks = now + i;
                    item.Usage = 1;
                    item.ActionKind = CardActionKind.NormalFile;
                    _shelfItems.Insert(0, item);
                    added++;
                }
            }
            if (added > 0) ThreadPool.QueueUserWorkItem(delegate { SaveShelf(); });
            return added;
        }

        public void RemoveFromShelf(string path)
        {
            lock (_sync)
            {
                _shelfItems.RemoveAll(delegate(IndexedItem x)
                {
                    return string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase);
                });
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveShelf(); });
        }

        public void ClearShelf()
        {
            lock (_sync)
            {
                _shelfItems.Clear();
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveShelf(); });
        }

        // -- Smart Clipboard Vault Management --

        private void LoadClipboard()
        {
            if (!File.Exists(ClipboardPath)) return;
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ClipboardPayload));
                using (FileStream fs = File.OpenRead(ClipboardPath))
                {
                    ClipboardPayload p = ser.ReadObject(fs) as ClipboardPayload;
                    if (p != null && p.Entries != null)
                    {
                        lock (_sync)
                        {
                            _clipboardEntries = p.Entries;
                        }
                    }
                }
            }
            catch { }
        }

        public void SaveClipboard()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                ClipboardPayload p = new ClipboardPayload();
                lock (_sync)
                {
                    p.Entries = new List<ClipboardEntry>(_clipboardEntries);
                }
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ClipboardPayload));
                string tmp = ClipboardPath + ".tmp";
                using (FileStream fs = File.Create(tmp))
                {
                    ser.WriteObject(fs, p);
                }
                if (File.Exists(ClipboardPath)) File.Delete(ClipboardPath);
                File.Move(tmp, ClipboardPath);
            }
            catch { }
        }

        public bool CaptureClipboardText(string rawText)
        {
            if (string.IsNullOrEmpty(rawText)) return false;
            string trimmed = rawText.Trim();
            if (trimmed.Length == 0) return false;
            if (rawText.Length > 32768) rawText = rawText.Substring(0, 32768);

            string singleLine = trimmed.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
            while (singleLine.IndexOf("  ", StringComparison.Ordinal) >= 0)
                singleLine = singleLine.Replace("  ", " ");
            if (singleLine.Length > 84) singleLine = singleLine.Substring(0, 81) + "...";

            string kind = ClassifyTextSnippet(trimmed);

            lock (_sync)
            {
                for (int i = 0; i < _clipboardEntries.Count; i++)
                {
                    ClipboardEntry existing = _clipboardEntries[i];
                    if (existing.Kind != "FILE" && string.Equals(existing.Content, rawText, StringComparison.Ordinal))
                    {
                        existing.TimestampUtcTicks = DateTime.UtcNow.Ticks;
                        existing.Usage++;
                        _clipboardEntries.RemoveAt(i);
                        _clipboardEntries.Insert(0, existing);
                        ThreadPool.QueueUserWorkItem(delegate { SaveClipboard(); });
                        return true;
                    }
                }

                ClipboardEntry entry = new ClipboardEntry();
                entry.Id = "clip://" + Guid.NewGuid().ToString("N");
                entry.Title = singleLine;
                entry.Content = rawText;
                entry.Kind = kind;
                entry.TimestampUtcTicks = DateTime.UtcNow.Ticks;
                entry.Usage = 1;

                _clipboardEntries.Insert(0, entry);
                TrimClipboardLocked();
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveClipboard(); });
            return true;
        }

        public bool CaptureClipboardFiles(StringCollection files)
        {
            if (files == null || files.Count == 0) return false;
            bool any = false;
            lock (_sync)
            {
                for (int f = 0; f < Math.Min(files.Count, 8); f++)
                {
                    string path = files[f];
                    if (string.IsNullOrEmpty(path) || (!File.Exists(path) && !Directory.Exists(path))) continue;

                    for (int i = _clipboardEntries.Count - 1; i >= 0; i--)
                    {
                        if (_clipboardEntries[i].Kind == "FILE" &&
                            string.Equals(_clipboardEntries[i].Content, path, StringComparison.OrdinalIgnoreCase))
                        {
                            _clipboardEntries.RemoveAt(i);
                        }
                    }

                    ClipboardEntry entry = new ClipboardEntry();
                    entry.Id = "clipfile://" + path;
                    entry.Title = Path.GetFileName(path.TrimEnd('\\', '/'));
                    if (string.IsNullOrEmpty(entry.Title)) entry.Title = path;
                    entry.Content = path;
                    entry.Kind = "FILE";
                    entry.TimestampUtcTicks = DateTime.UtcNow.Ticks + f;
                    entry.Usage = 1;
                    _clipboardEntries.Insert(0, entry);
                    any = true;
                }
                if (any) TrimClipboardLocked();
            }
            if (any) ThreadPool.QueueUserWorkItem(delegate { SaveClipboard(); });
            return any;
        }

        private void TrimClipboardLocked()
        {
            if (_clipboardEntries.Count <= MaxClipboardEntries) return;
            for (int i = _clipboardEntries.Count - 1; i >= 0 && _clipboardEntries.Count > MaxClipboardEntries; i--)
            {
                if (!_pinned.Contains(_clipboardEntries[i].Id))
                {
                    _clipboardEntries.RemoveAt(i);
                }
            }
        }

        public void RemoveClipboardById(string clipId)
        {
            lock (_sync)
            {
                _clipboardEntries.RemoveAll(delegate(ClipboardEntry e)
                {
                    return string.Equals(e.Id, clipId, StringComparison.OrdinalIgnoreCase);
                });
                _pinned.Remove(clipId);
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveClipboard(); Save(); });
        }

        public void ClearUnpinnedClipboard()
        {
            lock (_sync)
            {
                _clipboardEntries.RemoveAll(delegate(ClipboardEntry e)
                {
                    return !_pinned.Contains(e.Id);
                });
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveClipboard(); });
        }

        // -- Simple Quick Notes Management --

        private void LoadNotes()
        {
            if (!File.Exists(NotesPath)) return;
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(NotesPayload));
                using (FileStream fs = File.OpenRead(NotesPath))
                {
                    NotesPayload p = ser.ReadObject(fs) as NotesPayload;
                    if (p != null && p.Entries != null)
                    {
                        lock (_sync)
                        {
                            _notes = p.Entries;
                        }
                    }
                }
            }
            catch { }
        }

        public void SaveNotes()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                NotesPayload p = new NotesPayload();
                lock (_sync)
                {
                    p.Entries = new List<NoteEntry>(_notes);
                }
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(NotesPayload));
                string tmp = NotesPath + ".tmp";
                using (FileStream fs = File.Create(tmp))
                {
                    ser.WriteObject(fs, p);
                }
                if (File.Exists(NotesPath)) File.Delete(NotesPath);
                File.Move(tmp, NotesPath);
            }
            catch { }
        }

        public NoteEntry AddNote(string title, string content)
        {
            string body = (content ?? "").Trim();
            string cleanTitle = (title ?? "").Trim();
            if (cleanTitle.Length == 0 && body.Length > 0)
            {
                string firstLine = body.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                cleanTitle = firstLine.Length > 60 ? (firstLine.Substring(0, 57) + "...") : firstLine;
            }
            if (cleanTitle.Length == 0) cleanTitle = L10n.T("ملاحظة جديدة", "Untitled Note");

            NoteEntry entry = new NoteEntry();
            entry.Id = "note://" + Guid.NewGuid().ToString("N");
            entry.Title = cleanTitle;
            entry.Content = body;
            entry.TimestampUtcTicks = DateTime.UtcNow.Ticks;
            entry.Usage = 0;

            lock (_sync)
            {
                _notes.Insert(0, entry);
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveNotes(); });
            return entry;
        }

        public bool UpdateNote(string id, string title, string content)
        {
            if (string.IsNullOrEmpty(id)) return false;
            string body = (content ?? "").Trim();
            string cleanTitle = (title ?? "").Trim();
            if (cleanTitle.Length == 0 && body.Length > 0)
            {
                string firstLine = body.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                cleanTitle = firstLine.Length > 60 ? (firstLine.Substring(0, 57) + "...") : firstLine;
            }
            if (cleanTitle.Length == 0) cleanTitle = L10n.T("ملاحظة جديدة", "Untitled Note");

            bool found = false;
            lock (_sync)
            {
                for (int i = 0; i < _notes.Count; i++)
                {
                    if (string.Equals(_notes[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        _notes[i].Title = cleanTitle;
                        _notes[i].Content = body;
                        _notes[i].TimestampUtcTicks = DateTime.UtcNow.Ticks;
                        NoteEntry moved = _notes[i];
                        _notes.RemoveAt(i);
                        _notes.Insert(0, moved);
                        found = true;
                        break;
                    }
                }
            }
            if (found) ThreadPool.QueueUserWorkItem(delegate { SaveNotes(); });
            return found;
        }

        public NoteEntry GetNoteById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (_sync)
            {
                for (int i = 0; i < _notes.Count; i++)
                {
                    if (string.Equals(_notes[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        NoteEntry n = _notes[i];
                        NoteEntry copy = new NoteEntry();
                        copy.Id = n.Id;
                        copy.Title = n.Title;
                        copy.Content = n.Content;
                        copy.TimestampUtcTicks = n.TimestampUtcTicks;
                        copy.Usage = n.Usage;
                        return copy;
                    }
                }
            }
            return null;
        }

        public void RemoveNoteById(string noteId)
        {
            lock (_sync)
            {
                _notes.RemoveAll(delegate(NoteEntry e)
                {
                    return string.Equals(e.Id, noteId, StringComparison.OrdinalIgnoreCase);
                });
                _pinned.Remove(noteId);
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveNotes(); Save(); });
        }

        public void ClearUnpinnedNotes()
        {
            lock (_sync)
            {
                _notes.RemoveAll(delegate(NoteEntry e)
                {
                    return !_pinned.Contains(e.Id);
                });
            }
            ThreadPool.QueueUserWorkItem(delegate { SaveNotes(); });
        }

        // -- Custom Human Face Profiles Management --

        private static string StripCustomPrefix(string keyOrId)
        {
            if (string.IsNullOrEmpty(keyOrId)) return "";
            if (keyOrId.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
                return keyOrId.Substring(7);
            return keyOrId;
        }

        private void LoadCustomFaces()
        {
            if (!File.Exists(CustomFacesPath)) return;
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(CustomFacesPayload));
                using (FileStream fs = File.OpenRead(CustomFacesPath))
                {
                    CustomFacesPayload p = ser.ReadObject(fs) as CustomFacesPayload;
                    if (p != null && p.Faces != null)
                    {
                        lock (_sync)
                        {
                            _customFaces.Clear();
                            for (int i = 0; i < p.Faces.Count; i++)
                            {
                                CustomFaceProfile cf = p.Faces[i];
                                if (cf == null || string.IsNullOrEmpty(cf.Id) || string.IsNullOrEmpty(cf.FileName)) continue;
                                string imgP = Path.Combine(CustomFacesDir, cf.FileName);
                                if (File.Exists(imgP)) _customFaces.Add(cf);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public void SaveCustomFaces()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                CustomFacesPayload p = new CustomFacesPayload();
                lock (_sync)
                {
                    p.Faces = new List<CustomFaceProfile>(_customFaces);
                }
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(CustomFacesPayload));
                string tmp = CustomFacesPath + ".tmp";
                using (FileStream fs = File.Create(tmp))
                {
                    ser.WriteObject(fs, p);
                }
                if (File.Exists(CustomFacesPath)) File.Delete(CustomFacesPath);
                File.Move(tmp, CustomFacesPath);
            }
            catch { }
        }

        public List<CustomFaceProfile> GetCustomFaces()
        {
            lock (_sync)
            {
                List<CustomFaceProfile> list = new List<CustomFaceProfile>(_customFaces.Count);
                for (int i = 0; i < _customFaces.Count; i++) list.Add(_customFaces[i].Clone());
                return list;
            }
        }

        public CustomFaceProfile GetCustomFaceById(string keyOrId)
        {
            string id = StripCustomPrefix(keyOrId);
            if (id.Length == 0) return null;
            lock (_sync)
            {
                for (int i = 0; i < _customFaces.Count; i++)
                {
                    if (string.Equals(_customFaces[i].Id, id, StringComparison.OrdinalIgnoreCase))
                        return _customFaces[i].Clone();
                }
            }
            return null;
        }

        public string GetCustomFaceImagePath(string keyOrId)
        {
            CustomFaceProfile cp = GetCustomFaceById(keyOrId);
            if (cp == null || string.IsNullOrEmpty(cp.FileName)) return null;
            return Path.Combine(CustomFacesDir, cp.FileName);
        }

        public CustomFaceProfile UpsertCustomFace(CustomFaceProfile profile, Bitmap processedImage)
        {
            if (profile == null) return null;
            if (string.IsNullOrEmpty(profile.Id)) profile.Id = "face_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            if (string.IsNullOrEmpty(profile.FileName)) profile.FileName = profile.Id + ".png";
            if (!Directory.Exists(CustomFacesDir)) Directory.CreateDirectory(CustomFacesDir);

            string destPath = Path.Combine(CustomFacesDir, profile.FileName);
            if (processedImage != null)
            {
                string tmpImg = destPath + ".tmp";
                processedImage.Save(tmpImg, ImageFormat.Png);
                if (File.Exists(destPath)) File.Delete(destPath);
                File.Move(tmpImg, destPath);
            }

            CustomFaceProfile saved = profile.Clone();
            lock (_sync)
            {
                int idx = -1;
                for (int i = 0; i < _customFaces.Count; i++)
                {
                    if (string.Equals(_customFaces[i].Id, saved.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx >= 0) _customFaces[idx] = saved;
                else _customFaces.Insert(0, saved);
            }
            SaveCustomFaces();
            HeadRenderer.InvalidateCustomSprite("custom:" + saved.Id);
            return saved.Clone();
        }

        public bool DeleteCustomFace(string keyOrId)
        {
            string id = StripCustomPrefix(keyOrId);
            if (id.Length == 0) return false;
            string fileToRemove = null;
            bool removed = false;
            lock (_sync)
            {
                for (int i = 0; i < _customFaces.Count; i++)
                {
                    if (string.Equals(_customFaces[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        fileToRemove = _customFaces[i].FileName;
                        _customFaces.RemoveAt(i);
                        removed = true;
                        break;
                    }
                }
            }
            if (removed)
            {
                SaveCustomFaces();
                HeadRenderer.InvalidateCustomSprite("custom:" + id);
                if (!string.IsNullOrEmpty(fileToRemove))
                {
                    try
                    {
                        string p = Path.Combine(CustomFacesDir, fileToRemove);
                        if (File.Exists(p)) File.Delete(p);
                    }
                    catch { }
                }
            }
            return removed;
        }

        private static string ClassifyTextSnippet(string s)
        {
            Color dummy;
            if (GraphicsHelper.TryParseHexColor(s, out dummy)) return "COLOR";
            if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                if (s.IndexOf(' ') < 0 && s.IndexOf('\n') < 0) return "LINK";
            }
            if (s.IndexOf("{", StringComparison.Ordinal) >= 0 && s.IndexOf("}", StringComparison.Ordinal) >= 0 ||
                s.IndexOf("function ", StringComparison.Ordinal) >= 0 ||
                s.IndexOf("public ", StringComparison.Ordinal) >= 0 ||
                s.IndexOf("import ", StringComparison.Ordinal) >= 0 ||
                s.IndexOf("SELECT ", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "CODE";
            }
            return "TEXT";
        }

        // -- Real-Time FileSystemWatcher Live Indexer --

        public void StartRealtimeWatchers(Action onMutated)
        {
            _onRealtimeMutated = onMutated;
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] watchDirs = new string[]
            {
                Path.Combine(userProfile, "Downloads"),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)
            };

            HashSet<string> unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < watchDirs.Length; i++)
            {
                string dir = watchDirs[i];
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || !unique.Add(dir)) continue;
                try
                {
                    FileSystemWatcher fsw = new FileSystemWatcher(dir);
                    fsw.IncludeSubdirectories = true;
                    fsw.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
                    fsw.Created += delegate(object s, FileSystemEventArgs e) { QueueLiveUpsert(e.FullPath); };
                    fsw.Changed += delegate(object s, FileSystemEventArgs e) { QueueLiveUpsert(e.FullPath); };
                    fsw.Deleted += delegate(object s, FileSystemEventArgs e) { QueueLiveDelete(e.FullPath); };
                    fsw.Renamed += delegate(object s, RenamedEventArgs e)
                    {
                        QueueLiveDelete(e.OldFullPath);
                        QueueLiveUpsert(e.FullPath);
                    };
                    fsw.EnableRaisingEvents = true;
                    _watchers.Add(fsw);
                }
                catch { }
            }

            _watchFlushTimer = new System.Threading.Timer(FlushLiveWatchQueue, null, Timeout.Infinite, Timeout.Infinite);
        }

        public void StopRealtimeWatchers()
        {
            for (int i = 0; i < _watchers.Count; i++)
            {
                try { _watchers[i].EnableRaisingEvents = false; _watchers[i].Dispose(); } catch { }
            }
            _watchers.Clear();
            if (_watchFlushTimer != null)
            {
                try { _watchFlushTimer.Dispose(); } catch { }
                _watchFlushTimer = null;
            }
        }

        private void QueueLiveUpsert(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return;
            string ext = Path.GetExtension(fullPath);
            if (string.IsNullOrEmpty(ext)) return;
            if (ext.Equals(".tmp", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".crdownload", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".part", StringComparison.OrdinalIgnoreCase)) return;

            lock (_watchQueueLock)
            {
                _pendingLiveDeletes.Remove(fullPath);
                _pendingLiveUpserts.Add(fullPath);
                if (_watchFlushTimer != null) _watchFlushTimer.Change(650, Timeout.Infinite);
            }
        }

        private void QueueLiveDelete(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return;
            lock (_watchQueueLock)
            {
                _pendingLiveUpserts.Remove(fullPath);
                _pendingLiveDeletes.Add(fullPath);
                if (_watchFlushTimer != null) _watchFlushTimer.Change(650, Timeout.Infinite);
            }
        }

        private void FlushLiveWatchQueue(object state)
        {
            List<string> upserts = null;
            List<string> deletes = null;
            lock (_watchQueueLock)
            {
                if (_pendingLiveUpserts.Count > 0)
                {
                    upserts = new List<string>(_pendingLiveUpserts);
                    _pendingLiveUpserts.Clear();
                }
                if (_pendingLiveDeletes.Count > 0)
                {
                    deletes = new List<string>(_pendingLiveDeletes);
                    _pendingLiveDeletes.Clear();
                }
            }

            bool mutated = false;
            if (deletes != null)
            {
                lock (_sync)
                {
                    for (int d = 0; d < deletes.Count; d++)
                    {
                        string dp = deletes[d];
                        foreach (List<IndexedItem> list in _items.Values)
                        {
                            int removed = list.RemoveAll(delegate(IndexedItem x)
                            {
                                return string.Equals(x.Path, dp, StringComparison.OrdinalIgnoreCase);
                            });
                            if (removed > 0) mutated = true;
                        }
                    }
                }
            }

            if (upserts != null)
            {
                for (int u = 0; u < upserts.Count; u++)
                {
                    if (TryLiveUpsertSingleFile(upserts[u])) mutated = true;
                }
            }

            if (mutated && _onRealtimeMutated != null)
            {
                try { _onRealtimeMutated(); } catch { }
            }
        }

        private bool TryLiveUpsertSingleFile(string fullPath)
        {
            try
            {
                if (!File.Exists(fullPath)) return false;
                string lowerDir = (Path.GetDirectoryName(fullPath) ?? "").ToLowerInvariant();
                if (IsInMediaExcluded(lowerDir)) return false;

                string[] parts = lowerDir.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
                for (int p = 0; p < parts.Length; p++)
                {
                    if (parts[p].StartsWith(".", StringComparison.Ordinal) || SkipDirsAll.Contains(parts[p]))
                        return false;
                }

                string ext = Path.GetExtension(fullPath);
                if (string.IsNullOrEmpty(ext)) return false;
                string fileName = Path.GetFileName(fullPath);
                if (IsGuidOrCacheFilename(fileName)) return false;

                string catKey = null;
                if (AppExts.Contains(ext))
                {
                    if (ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) && IsIgnoredExe(fileName.ToLowerInvariant()))
                        return false;
                    catKey = "apps";
                }
                else if (ImageExts.Contains(ext)) catKey = "images";
                else if (VideoExts.Contains(ext)) catKey = "video";
                else if (AudioExts.Contains(ext)) catKey = "audio";
                else if (DocExts.Contains(ext))
                {
                    if (!IgnoredDocStems.Contains(Path.GetFileNameWithoutExtension(fileName)))
                        catKey = "docs";
                }
                if (catKey == null) return false;

                FileInfo fi = new FileInfo(fullPath);
                if (catKey == "images" && fi.Length < MinImageBytesLive) return false;

                lock (_sync)
                {
                    List<IndexedItem> list;
                    if (!_items.TryGetValue(catKey, out list)) return false;

                    for (int i = 0; i < list.Count; i++)
                    {
                        if (string.Equals(list[i].Path, fullPath, StringComparison.OrdinalIgnoreCase))
                        {
                            list[i].Size = fi.Length;
                            list[i].LastWriteUtcTicks = fi.LastWriteTimeUtc.Ticks;
                            return true;
                        }
                    }

                    int usageVal;
                    _usage.TryGetValue(fullPath, out usageVal);

                    IndexedItem item = new IndexedItem();
                    item.Name = catKey == "apps" ? Path.GetFileNameWithoutExtension(fileName) : fileName;
                    item.Path = fullPath;
                    item.Category = catKey;
                    item.Size = fi.Length;
                    item.LastWriteUtcTicks = fi.LastWriteTimeUtc.Ticks;
                    item.Usage = usageVal;
                    list.Insert(0, item);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static long SafeFileLength(string path)
        {
            try { return new FileInfo(path).Length; } catch { return 0; }
        }

        public void SetPaused(bool paused)
        {
            if (paused) _runGate.Reset();
            else _runGate.Set();
        }

        public void Load()
        {
            if (!File.Exists(IndexPath)) return;
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(IndexPayload));
                using (FileStream fs = File.OpenRead(IndexPath))
                {
                    IndexPayload payload = ser.ReadObject(fs) as IndexPayload;
                    if (payload == null) return;
                    lock (_sync)
                    {
                        IndexVersion = payload.IndexVersion;
                        LastScanUtcTicks = payload.LastScanUtcTicks;
                        _usage = payload.Usage != null
                            ? new Dictionary<string, int>(payload.Usage, StringComparer.OrdinalIgnoreCase)
                            : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        _pinned = payload.Pinned != null
                            ? new HashSet<string>(payload.Pinned, StringComparer.OrdinalIgnoreCase)
                            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        for (int i = 0; i < 5; i++)
                        {
                            string key = Categories[i].Key;
                            List<IndexedItem> list;
                            if (payload.Items != null && payload.Items.TryGetValue(key, out list) && list != null)
                            {
                                for (int j = 0; j < list.Count; j++)
                                {
                                    if (string.IsNullOrEmpty(list[j].Category)) list[j].Category = key;
                                }
                                _items[key] = list;
                            }
                            else
                            {
                                _items[key] = new List<IndexedItem>();
                            }
                        }
                        SortAllLocked();
                    }
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);

                IndexPayload payload = new IndexPayload();
                lock (_sync)
                {
                    payload.IndexVersion = CurrentIndexVersion;
                    payload.LastScanUtcTicks = LastScanUtcTicks;
                    payload.Usage = new Dictionary<string, int>(_usage);
                    payload.Pinned = new List<string>(_pinned);
                    payload.Items = new Dictionary<string, List<IndexedItem>>();
                    foreach (KeyValuePair<string, List<IndexedItem>> kv in _items)
                    {
                        payload.Items[kv.Key] = new List<IndexedItem>(kv.Value);
                    }
                }

                string tmp = IndexPath + ".tmp";
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(IndexPayload));
                using (FileStream fs = File.Create(tmp))
                {
                    ser.WriteObject(fs, payload);
                }
                if (File.Exists(IndexPath)) File.Delete(IndexPath);
                File.Move(tmp, IndexPath);
            }
            catch { }
        }

        public bool TogglePin(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            bool nowPinned;
            lock (_sync)
            {
                if (_pinned.Contains(path))
                {
                    _pinned.Remove(path);
                    nowPinned = false;
                }
                else
                {
                    _pinned.Add(path);
                    nowPinned = true;
                }
            }
            ThreadPool.QueueUserWorkItem(delegate { Save(); });
            return nowPinned;
        }

        public HashSet<string> GetPinnedSnapshot()
        {
            lock (_sync)
            {
                return new HashSet<string>(_pinned, StringComparer.OrdinalIgnoreCase);
            }
        }

        public void RecordUsage(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            lock (_sync)
            {
                int current;
                _usage.TryGetValue(path, out current);
                int next = current + 1;
                _usage[path] = next;

                long nowTicks = DateTime.UtcNow.Ticks;
                foreach (List<IndexedItem> list in _items.Values)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (string.Equals(list[i].Path, path, StringComparison.OrdinalIgnoreCase))
                        {
                            list[i].Usage = next;
                            list[i].LastWriteUtcTicks = nowTicks;
                        }
                    }
                }
                for (int s = 0; s < _shelfItems.Count; s++)
                {
                    if (string.Equals(_shelfItems[s].Path, path, StringComparison.OrdinalIgnoreCase))
                    {
                        _shelfItems[s].Usage++;
                    }
                }
                SortAllLocked();
            }
            ThreadPool.QueueUserWorkItem(delegate { Save(); });
        }

        public void RemoveMissing(string path)
        {
            PurgePathCompletely(path, false);
        }

        public void PurgePathCompletely(string path, bool isDir)
        {
            if (string.IsNullOrEmpty(path)) return;
            string norm = path.TrimEnd('\\', '/');
            string prefix = norm + "\\";
            bool changedIndex = false;
            bool changedShelf = false;
            bool changedClip = false;

            Func<string, bool> matchPath = delegate(string candidate)
            {
                if (string.IsNullOrEmpty(candidate)) return false;
                string cNorm = candidate.TrimEnd('\\', '/');
                if (string.Equals(cNorm, norm, StringComparison.OrdinalIgnoreCase)) return true;
                if (isDir && cNorm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            };

            lock (_sync)
            {
                foreach (List<IndexedItem> list in _items.Values)
                {
                    int rem = list.RemoveAll(delegate(IndexedItem it) { return matchPath(it.Path); });
                    if (rem > 0) changedIndex = true;
                }
                int remShelf = _shelfItems.RemoveAll(delegate(IndexedItem it) { return matchPath(it.Path); });
                if (remShelf > 0) changedShelf = true;

                int remClip = _clipboardEntries.RemoveAll(delegate(ClipboardEntry ce)
                {
                    return string.Equals(ce.Kind, "FILE", StringComparison.OrdinalIgnoreCase) && matchPath(ce.Content);
                });
                if (remClip > 0) changedClip = true;

                List<string> rmKeys = new List<string>();
                foreach (string k in _pinned) { if (matchPath(k)) rmKeys.Add(k); }
                for (int i = 0; i < rmKeys.Count; i++) { _pinned.Remove(rmKeys[i]); changedIndex = true; }

                List<string> rmUsage = new List<string>();
                foreach (string k in _usage.Keys) { if (matchPath(k)) rmUsage.Add(k); }
                for (int i = 0; i < rmUsage.Count; i++) { _usage.Remove(rmUsage[i]); changedIndex = true; }
            }

            ThumbnailProvider.RemovePathFromCache(norm, isDir);
            if (changedIndex || changedShelf || changedClip)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    if (changedIndex) Save();
                    if (changedShelf) SaveShelf();
                    if (changedClip) SaveClipboard();
                });
            }
        }

        public List<string> GetIndexedDrives()
        {
            HashSet<string> drives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            lock (_sync)
            {
                foreach (List<IndexedItem> list in _items.Values)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        string p = list[i].Path;
                        if (!string.IsNullOrEmpty(p) && p.Length >= 2 && p[1] == ':')
                        {
                            drives.Add(p.Substring(0, 2).ToUpperInvariant());
                        }
                    }
                }
            }
            List<string> sorted = new List<string>(drives);
            sorted.Sort(StringComparer.OrdinalIgnoreCase);
            return sorted;
        }

        public List<string> GetDocExtensions()
        {
            Dictionary<string, int> freq = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            lock (_sync)
            {
                List<IndexedItem> docs;
                if (_items.TryGetValue("docs", out docs))
                {
                    for (int i = 0; i < docs.Count; i++)
                    {
                        string ext = (Path.GetExtension(docs[i].Path) ?? "").ToLowerInvariant();
                        if (ext.Length < 2) continue;
                        int c;
                        freq.TryGetValue(ext, out c);
                        freq[ext] = c + 1;
                    }
                }
            }
            List<KeyValuePair<string, int>> pairs = new List<KeyValuePair<string, int>>(freq);
            pairs.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return b.Value.CompareTo(a.Value); });
            List<string> result = new List<string>();
            for (int i = 0; i < Math.Min(pairs.Count, 8); i++) result.Add(pairs[i].Key);
            return result;
        }

        private List<IndexedItem> ProjectClipboardItemsLocked()
        {
            List<IndexedItem> projected = new List<IndexedItem>(_clipboardEntries.Count);
            for (int i = 0; i < _clipboardEntries.Count; i++)
            {
                ClipboardEntry ce = _clipboardEntries[i];
                IndexedItem item = new IndexedItem();
                item.Name = ce.Title;
                item.Category = "clipboard";
                item.LastWriteUtcTicks = ce.TimestampUtcTicks;
                item.Usage = ce.Usage;
                item.ExtraPayload = ce.Content;

                DateTime localDt = new DateTime(ce.TimestampUtcTicks, DateTimeKind.Utc).ToLocalTime();
                string timeTag = localDt.ToString("hh:mm tt");

                if (ce.Kind == "FILE")
                {
                    item.Path = ce.Content;
                    item.ActionKind = CardActionKind.ClipboardFile;
                    item.Size = File.Exists(ce.Content) ? SafeFileLength(ce.Content) : 0;
                    item.CustomExtBadge = "FILE";
                    item.CustomSubtitle = string.Format(L10n.T("ملف منسوخ  •  {0}  •  نقرة لنسخه مجدداً", "Copied file  •  {0}  •  Click to copy again"), timeTag);
                    // Preserve pin capability via Path or Id
                    if (_pinned.Contains(ce.Id) && !_pinned.Contains(ce.Content)) _pinned.Add(ce.Content);
                }
                else
                {
                    item.Path = ce.Id;
                    item.Size = ce.Content != null ? ce.Content.Length : 0;
                    item.CustomExtBadge = ce.Kind;
                    if (ce.Kind == "COLOR")
                    {
                        item.ActionKind = CardActionKind.ClipboardColor;
                        item.CustomSubtitle = string.Format(L10n.T("🎨 لون {0}  •  {1}  •  نقرة لنسخ الكود", "🎨 Color {0}  •  {1}  •  Click to copy hex"), ce.Content.Trim(), timeTag);
                    }
                    else if (ce.Kind == "LINK")
                    {
                        item.ActionKind = CardActionKind.ClipboardLink;
                        item.CustomSubtitle = string.Format(L10n.T("🌐 رابط محفوظ  •  {0}  •  يمين لفتحه بالمتصفح", "🌐 Saved link  •  {0}  •  Right-click to open"), timeTag);
                    }
                    else
                    {
                        item.ActionKind = CardActionKind.ClipboardText;
                        int chars = ce.Content != null ? ce.Content.Length : 0;
                        item.CustomSubtitle = string.Format(L10n.T("{0} حرف  •  {1}  •  نقرة أو Enter للنسخ", "{0} chars  •  {1}  •  Click or Enter to copy"), chars, timeTag);
                    }
                }
                projected.Add(item);
            }
            return projected;
        }

        private List<IndexedItem> ProjectNotesItemsLocked()
        {
            List<IndexedItem> projected = new List<IndexedItem>(_notes.Count);
            for (int i = 0; i < _notes.Count; i++)
            {
                NoteEntry ne = _notes[i];
                IndexedItem item = new IndexedItem();
                item.Name = ne.Title;
                item.Path = ne.Id;
                item.Category = "notes";
                item.LastWriteUtcTicks = ne.TimestampUtcTicks;
                item.Usage = ne.Usage;
                item.ActionKind = CardActionKind.NoteItem;
                item.ExtraPayload = ne.Content ?? "";
                item.Size = item.ExtraPayload.Length;
                item.CustomExtBadge = "NOTE";

                DateTime localDt = new DateTime(ne.TimestampUtcTicks, DateTimeKind.Utc).ToLocalTime();
                string timeTag = localDt.ToString("MMM dd HH:mm", CultureInfo.InvariantCulture);
                string preview = item.ExtraPayload.Replace('\r', ' ').Replace('\n', ' ').Trim();
                if (preview.Length > 42) preview = preview.Substring(0, 39) + "...";
                item.CustomSubtitle = preview.Length > 0
                    ? string.Format(L10n.T("{0}  •  {1}", "{0}  •  {1}"), preview, timeTag)
                    : string.Format(L10n.T("ملاحظة فارغة  •  {0}  •  نقرة للتعديل", "Empty note  •  {0}  •  Click to edit"), timeTag);

                projected.Add(item);
            }
            return projected;
        }

        public List<IndexedItem> QueryItems(
            string categoryKey,
            bool searchAllCategories,
            string query,
            string driveFilter,
            string extFilter,
            SortMode sortMode)
        {
            string rawTrim = string.IsNullOrEmpty(query) ? "" : query.Trim();
            string q = rawTrim.ToLowerInvariant();
            string[] tokens = q.Length > 0 ? q.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : new string[0];

            List<IndexedItem> pool = new List<IndexedItem>();
            HashSet<string> pinnedSnap;
            lock (_sync)
            {
                pinnedSnap = new HashSet<string>(_pinned, StringComparer.OrdinalIgnoreCase);
                if (searchAllCategories)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        List<IndexedItem> src;
                        if (_items.TryGetValue(Categories[i].Key, out src)) pool.AddRange(src);
                    }
                    pool.AddRange(_shelfItems);
                    pool.AddRange(ProjectClipboardItemsLocked());
                    pool.AddRange(ProjectNotesItemsLocked());
                }
                else if (categoryKey == "shelf")
                {
                    pool.AddRange(_shelfItems);
                }
                else if (categoryKey == "clipboard")
                {
                    pool.AddRange(ProjectClipboardItemsLocked());
                }
                else if (categoryKey == "notes")
                {
                    pool.AddRange(ProjectNotesItemsLocked());
                }
                else
                {
                    List<IndexedItem> src;
                    if (_items.TryGetValue(categoryKey, out src)) pool.AddRange(src);
                }
            }

            List<IndexedItem> result = new List<IndexedItem>();
            bool hasDrive = !string.IsNullOrEmpty(driveFilter) && driveFilter != "ALL" && categoryKey != "clipboard" && categoryKey != "notes";
            bool hasExt = !string.IsNullOrEmpty(extFilter) && extFilter != "ALL" && categoryKey == "docs" && !searchAllCategories;

            for (int i = 0; i < pool.Count; i++)
            {
                IndexedItem it = pool[i];
                if (hasDrive)
                {
                    bool isShellApp = !string.IsNullOrEmpty(it.Path) && it.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase);
                    bool isVirtual = !string.IsNullOrEmpty(it.Path) &&
                                     (it.Path.StartsWith("clip://", StringComparison.OrdinalIgnoreCase) ||
                                      it.Path.StartsWith("note://", StringComparison.OrdinalIgnoreCase));
                    if (isVirtual) continue;
                    if (isShellApp)
                    {
                        if (!string.Equals(driveFilter, "C:", StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    else if (string.IsNullOrEmpty(it.Path) || !it.Path.StartsWith(driveFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                if (hasExt)
                {
                    string itExt = (Path.GetExtension(it.Path) ?? "").ToLowerInvariant();
                    if (!string.Equals(itExt, extFilter, StringComparison.OrdinalIgnoreCase)) continue;
                }

                if (tokens.Length > 0)
                {
                    string hayName = (it.Name ?? "").ToLowerInvariant();
                    string hayPath = (it.Path ?? "").ToLowerInvariant();
                    string hayExtra = (it.ExtraPayload ?? "").ToLowerInvariant();
                    bool matchAll = true;
                    for (int t = 0; t < tokens.Length; t++)
                    {
                        string tok = tokens[t];
                        if (hayName.IndexOf(tok, StringComparison.Ordinal) < 0 &&
                            hayPath.IndexOf(tok, StringComparison.Ordinal) < 0 &&
                            hayExtra.IndexOf(tok, StringComparison.Ordinal) < 0)
                        {
                            matchAll = false;
                            break;
                        }
                    }
                    if (!matchAll) continue;
                }

                result.Add(it);
            }

            result.Sort(delegate(IndexedItem a, IndexedItem b)
            {
                bool pa = !string.IsNullOrEmpty(a.Path) && pinnedSnap.Contains(a.Path);
                bool pb = !string.IsNullOrEmpty(b.Path) && pinnedSnap.Contains(b.Path);
                if (pa != pb) return pb.CompareTo(pa);

                if ((categoryKey == "clipboard" || categoryKey == "shelf" || categoryKey == "notes") && !searchAllCategories && sortMode == SortMode.MostUsed)
                {
                    return b.LastWriteUtcTicks.CompareTo(a.LastWriteUtcTicks);
                }

                if (sortMode == SortMode.Newest) return b.LastWriteUtcTicks.CompareTo(a.LastWriteUtcTicks);
                if (sortMode == SortMode.Largest) return b.Size.CompareTo(a.Size);
                if (sortMode == SortMode.Name) return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                return CompareMostUsed(a, b);
            });

            // Prepend / Append Smart Spotlight Cards when user is typing a query!
            if (rawTrim.Length > 0)
            {
                List<IndexedItem> topSmart = BuildTopSmartCards(rawTrim, q);
                if (topSmart.Count > 0)
                {
                    result.InsertRange(0, topSmart);
                }

                List<IndexedItem> bottomWeb = BuildWebFallbackCards(rawTrim, q, result.Count);
                if (bottomWeb.Count > 0)
                {
                    result.AddRange(bottomWeb);
                }
            }

            return result;
        }

        private static List<IndexedItem> BuildTopSmartCards(string rawTrim, string q)
        {
            List<IndexedItem> cards = new List<IndexedItem>();

            // 1. Instant Calculator
            double calcVal;
            if (MathEvaluator.TryEvaluate(rawTrim, out calcVal))
            {
                string formatted = calcVal.ToString("#,0.########", CultureInfo.InvariantCulture);
                string rawPlain = calcVal.ToString("0.########", CultureInfo.InvariantCulture);
                IndexedItem calc = new IndexedItem();
                calc.Name = "= " + formatted;
                calc.Path = "calc://" + rawPlain;
                calc.Category = "apps";
                calc.ActionKind = CardActionKind.CalcResult;
                calc.ExtraPayload = rawPlain;
                calc.CustomExtBadge = "CALC";
                calc.CustomSubtitle = string.Format(L10n.T("🧮 حاسبة فورية ({0})  •  اضغط Enter لنسخ النتيجة", "🧮 Instant Calculator ({0})  •  Press Enter to copy"), rawTrim);
                cards.Add(calc);
            }

            // 2. Direct URL opener
            if (rawTrim.IndexOf(' ') < 0 &&
                (q.StartsWith("http://", StringComparison.Ordinal) ||
                 q.StartsWith("https://", StringComparison.Ordinal) ||
                 (q.IndexOf('.') > 1 && !q.StartsWith(".", StringComparison.Ordinal) &&
                  (q.EndsWith(".com") || q.EndsWith(".net") || q.EndsWith(".org") || q.EndsWith(".io") || q.EndsWith(".ai") || q.EndsWith(".dev") || q.Contains(".com/")))))
            {
                string url = (q.StartsWith("http://") || q.StartsWith("https://")) ? rawTrim : ("https://" + rawTrim);
                IndexedItem web = new IndexedItem();
                web.Name = L10n.T("فتح الرابط: ", "Open URL: ") + rawTrim;
                web.Path = url;
                web.Category = "apps";
                web.ActionKind = CardActionKind.WebUrl;
                web.ExtraPayload = url;
                web.CustomExtBadge = "URL";
                web.CustomSubtitle = L10n.T("🌐 فتح الموقع مباشرة في متصفحك الافتراضي", "🌐 Open directly in your default browser");
                cards.Add(web);
            }

            // 3. Built-in Quick System Commands
            AddMatchingCommand(cards, q, "cmd:snip", L10n.T("✂️ التقاط لقطة شاشة فورية (Snipping)", "✂️ Instant Screenshot (Snipping Tool)"), L10n.T("أداة قص الشاشة في ويندوز 11", "Windows 11 screen capture tool"),
                new string[] { "لقطة", "شاشة", "قص", "snip", "screenshot", "capture", ">" });
            AddMatchingCommand(cards, q, "cmd:lock", L10n.T("🔒 قفل شاشة الكمبيوتر فوراً (Lock PC)", "🔒 Lock PC Screen Instantly"), L10n.T("تأمين الجهاز بضغطة واحدة", "Secure your computer in one click"),
                new string[] { "قفل", "تأمين", "lock", ">" });
            AddMatchingCommand(cards, q, "cmd:recycle", L10n.T("🗑️ إفراغ سلة المحذوفات", "🗑️ Empty Recycle Bin"), L10n.T("تنظيف الملفات المحذوفة وتوفير المساحة", "Clear deleted files and free up space"),
                new string[] { "سلة", "محذوفات", "تنظيف", "recycle", "trash", ">" });
            AddMatchingCommand(cards, q, "cmd:taskmgr", L10n.T("📊 فتح مدير المهام (Task Manager)", "📊 Open Task Manager"), L10n.T("مراقبة المعالج والذاكرة والعمليات", "Monitor CPU, memory, and processes"),
                new string[] { "مدير", "مهام", "task", "taskmgr", ">" });
            AddMatchingCommand(cards, q, "cmd:settings", L10n.T("⚙️ فتح إعدادات ويندوز 11", "⚙️ Open Windows Settings"), L10n.T("الوصول السريع لإعدادات النظام", "Quick access to system settings"),
                new string[] { "اعدادات", "إعدادات", "settings", ">" });
            AddMatchingCommand(cards, q, "cmd:eyecare", L10n.T("👁️ تفعيل راحة العين الآن (20 ثانية)", "👁️ Start Eye Care Break Now (20s)"), L10n.T("تشغيل مؤقت راحة البصر 20-20-20 فوراً", "Start the 20-20-20 eye rest timer right away"),
                new string[] { "راحة", "عين", "eyecare", "break", ">" });

            return cards;
        }

        private static void AddMatchingCommand(List<IndexedItem> list, string q, string cmdCode, string title, string sub, string[] triggers)
        {
            if (q.Length < 1) return;
            string cleanQ = q.StartsWith(">") ? q.Substring(1).Trim() : q;
            bool match = false;
            if (q == ">")
            {
                match = true;
            }
            else if (cleanQ.Length >= 2)
            {
                for (int i = 0; i < triggers.Length; i++)
                {
                    if (triggers[i] != ">" && (triggers[i].IndexOf(cleanQ, StringComparison.Ordinal) >= 0 || cleanQ.IndexOf(triggers[i], StringComparison.Ordinal) >= 0))
                    {
                        match = true;
                        break;
                    }
                }
            }
            if (!match) return;

            IndexedItem item = new IndexedItem();
            item.Name = title;
            item.Path = cmdCode;
            item.Category = "apps";
            item.ActionKind = CardActionKind.SystemCommand;
            item.ExtraPayload = cmdCode;
            item.CustomExtBadge = "CMD";
            item.CustomSubtitle = sub;
            list.Add(item);
        }

        private static List<IndexedItem> BuildWebFallbackCards(string rawTrim, string q, int currentCount)
        {
            List<IndexedItem> cards = new List<IndexedItem>();
            bool explicitGoogle = q.StartsWith("g ") || q.StartsWith("جوجل ");
            bool explicitYoutube = q.StartsWith("yt ") || q.StartsWith("يوتيوب ");

            if (!explicitGoogle && !explicitYoutube && (rawTrim.Length < 2 || currentCount >= 5))
                return cards;

            string searchTerm = rawTrim;
            if (explicitGoogle) searchTerm = rawTrim.Substring(rawTrim.IndexOf(' ') + 1).Trim();
            else if (explicitYoutube) searchTerm = rawTrim.Substring(rawTrim.IndexOf(' ') + 1).Trim();
            if (searchTerm.Length == 0) return cards;

            string escaped = Uri.EscapeDataString(searchTerm);

            if (!explicitYoutube)
            {
                IndexedItem gCard = new IndexedItem();
                gCard.Name = string.Format(L10n.T("البحث في Google عن: \"{0}\"", "Search Google for: \"{0}\""), searchTerm);
                gCard.Path = "https://www.google.com/search?q=" + escaped;
                gCard.Category = "apps";
                gCard.ActionKind = CardActionKind.WebUrl;
                gCard.ExtraPayload = gCard.Path;
                gCard.CustomExtBadge = "WEB";
                gCard.CustomSubtitle = L10n.T("🌐 فتح نتائج بحث Google مباشرة في المتصفح", "🌐 Open Google search results in your browser");
                cards.Add(gCard);
            }

            if (!explicitGoogle)
            {
                IndexedItem ytCard = new IndexedItem();
                ytCard.Name = string.Format(L10n.T("البحث في YouTube عن: \"{0}\"", "Search YouTube for: \"{0}\""), searchTerm);
                ytCard.Path = "https://www.youtube.com/results?search_query=" + escaped;
                ytCard.Category = "video";
                ytCard.ActionKind = CardActionKind.WebUrl;
                ytCard.ExtraPayload = ytCard.Path;
                ytCard.CustomExtBadge = "YT";
                ytCard.CustomSubtitle = L10n.T("▶️ فتح نتائج بحث YouTube مباشرة في المتصفح", "▶️ Open YouTube search results in your browser");
                cards.Add(ytCard);
            }

            return cards;
        }

        public Dictionary<string, int> GetCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            lock (_sync)
            {
                foreach (KeyValuePair<string, List<IndexedItem>> kv in _items)
                {
                    counts[kv.Key] = kv.Value.Count;
                }
                counts["shelf"] = _shelfItems.Count;
                counts["clipboard"] = _clipboardEntries.Count;
                counts["notes"] = _notes.Count;
            }
            return counts;
        }

        public bool HasAnyItems()
        {
            lock (_sync)
            {
                foreach (List<IndexedItem> list in _items.Values)
                {
                    if (list.Count > 0) return true;
                }
            }
            return false;
        }

        private void SortAllLocked()
        {
            foreach (List<IndexedItem> list in _items.Values)
            {
                list.Sort(CompareMostUsed);
            }
        }

        private static int CompareMostUsed(IndexedItem a, IndexedItem b)
        {
            int c = b.Usage.CompareTo(a.Usage);
            if (c != 0) return c;
            return b.LastWriteUtcTicks.CompareTo(a.LastWriteUtcTicks);
        }

        public void StartScan(Action<string> onProgress, Action onComplete)
        {
            if (IsScanning) return;
            IsScanning = true;

            Thread worker = new Thread(delegate()
            {
                Dictionary<string, List<IndexedItem>> collected = new Dictionary<string, List<IndexedItem>>();
                for (int i = 0; i < 5; i++)
                {
                    collected[Categories[i].Key] = new List<IndexedItem>();
                }

                HashSet<string> seenAppNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                try
                {
                    if (onProgress != null) onProgress(L10n.T("جاري فحص تطبيقات ويندوز والمتجر...", "Scanning Windows & Store apps..."));
                    ScanWindowsStartApps(collected, seenAppNames, seenPaths);
                    string[] shortcutRoots = new string[]
                    {
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
                    };
                    for (int i = 0; i < shortcutRoots.Length; i++)
                    {
                        _runGate.Wait();
                        string sr = shortcutRoots[i];
                        if (!string.IsNullOrEmpty(sr) && Directory.Exists(sr))
                            ScanTree(sr, collected, seenAppNames, seenPaths, true, 5, false);
                    }

                    if (onProgress != null) onProgress(L10n.T("جاري فحص مجلداتك الشخصية...", "Scanning personal folders..."));
                    string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    string[] userRoots = new string[]
                    {
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                        Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                        Path.Combine(userProfile, "Downloads"),
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                    };
                    for (int i = 0; i < userRoots.Length; i++)
                    {
                        _runGate.Wait();
                        string ur = userRoots[i];
                        if (!string.IsNullOrEmpty(ur) && Directory.Exists(ur))
                            ScanTree(ur, collected, seenAppNames, seenPaths, false, 8, true);
                    }

                    DriveInfo[] drives = DriveInfo.GetDrives();
                    for (int i = 0; i < drives.Length; i++)
                    {
                        DriveInfo d = drives[i];
                        if (!d.IsReady) continue;
                        if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;

                        _runGate.Wait();
                        string root = d.RootDirectory.FullName;
                        if (onProgress != null) onProgress(string.Format(L10n.T("جاري فحص القرص {0}", "Scanning drive {0}"), root));
                        ScanTree(root, collected, seenAppNames, seenPaths, false, 9, false);
                    }

                    lock (_sync)
                    {
                        foreach (KeyValuePair<string, List<IndexedItem>> kv in collected)
                        {
                            List<IndexedItem> lst = kv.Value;
                            for (int i = 0; i < lst.Count; i++)
                            {
                                int u;
                                if (_usage.TryGetValue(lst[i].Path, out u)) lst[i].Usage = u;
                            }
                            lst.Sort(CompareMostUsed);
                            if (lst.Count > MaxItemsPerCategory) lst = lst.GetRange(0, MaxItemsPerCategory);
                            _items[kv.Key] = lst;
                        }
                        IndexVersion = CurrentIndexVersion;
                        LastScanUtcTicks = DateTime.UtcNow.Ticks;
                    }

                    Save();
                }
                finally
                {
                    IsScanning = false;
                    if (onComplete != null) onComplete();
                }
            });

            worker.IsBackground = true;
            worker.Priority = ThreadPriority.BelowNormal;
            worker.Start();
        }

        private void ScanWindowsStartApps(
            Dictionary<string, List<IndexedItem>> collected,
            HashSet<string> seenAppNames,
            HashSet<string> seenPaths)
        {
            List<KeyValuePair<string, string>> found = new List<KeyValuePair<string, string>>();

            Thread sta = new Thread(delegate()
            {
                try
                {
                    Type shellType = Type.GetTypeFromProgID("Shell.Application");
                    if (shellType == null) return;
                    object shell = Activator.CreateInstance(shellType);
                    if (shell == null) return;
                    object folder = shellType.InvokeMember(
                        "NameSpace", BindingFlags.InvokeMethod, null, shell, new object[] { "shell:AppsFolder" });
                    if (folder == null) return;
                    object itemsObj = folder.GetType().InvokeMember(
                        "Items", BindingFlags.InvokeMethod, null, folder, null);
                    IEnumerable items = itemsObj as IEnumerable;
                    if (items == null) return;

                    foreach (object item in items)
                    {
                        if (item == null) continue;
                        try
                        {
                            object nameObj = item.GetType().InvokeMember("Name", BindingFlags.GetProperty, null, item, null);
                            object pathObj = item.GetType().InvokeMember("Path", BindingFlags.GetProperty, null, item, null);
                            string name = nameObj != null ? nameObj.ToString().Trim() : "";
                            string appId = pathObj != null ? pathObj.ToString().Trim() : "";
                            if (name.Length > 0 && appId.Length > 0)
                            {
                                found.Add(new KeyValuePair<string, string>(name, appId));
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            });
            sta.IsBackground = true;
            sta.SetApartmentState(ApartmentState.STA);
            sta.Start();
            sta.Join(5000);

            if (found.Count == 0)
            {
                try
                {
                    string psScript = "[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; Get-StartApps | ForEach-Object { $_.Name + [char]9 + $_.AppID }";
                    string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));

                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = "powershell.exe";
                    psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded;
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.CreateNoWindow = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;

                    using (Process proc = Process.Start(psi))
                    {
                        if (proc != null)
                        {
                            string output = proc.StandardOutput.ReadToEnd();
                            proc.WaitForExit(8000);
                            if (!string.IsNullOrEmpty(output))
                            {
                                string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                for (int i = 0; i < lines.Length; i++)
                                {
                                    int tab = lines[i].IndexOf('\t');
                                    if (tab <= 0) continue;
                                    string n = lines[i].Substring(0, tab).Trim();
                                    string id = lines[i].Substring(tab + 1).Trim();
                                    if (n.Length > 0 && id.Length > 0)
                                    {
                                        found.Add(new KeyValuePair<string, string>(n, id));
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            long nowTicks = DateTime.UtcNow.Ticks;
            for (int i = 0; i < found.Count; i++)
            {
                string appName = found[i].Key;
                string appId = found[i].Value;
                if (IsIgnoredExe(appName.ToLowerInvariant())) continue;
                if (seenAppNames.Contains(appName)) continue;

                string launchPath = "shell:AppsFolder\\" + appId;
                if (seenPaths.Contains(launchPath)) continue;

                seenPaths.Add(launchPath);
                seenAppNames.Add(appName);

                IndexedItem item = new IndexedItem();
                item.Name = appName;
                item.Path = launchPath;
                item.Category = "apps";
                item.Size = 0;
                item.LastWriteUtcTicks = nowTicks - i;
                item.Usage = 0;
                collected["apps"].Add(item);
            }
        }

        private static bool IsIgnoredExe(string fileNameLower)
        {
            string stem = Path.GetFileNameWithoutExtension(fileNameLower);
            for (int i = 0; i < IgnoredExeTokens.Length; i++)
            {
                if (stem.IndexOf(IgnoredExeTokens[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private static bool IsGuidOrCacheFilename(string fileName)
        {
            if (fileName.StartsWith("{", StringComparison.Ordinal) && fileName.IndexOf('}') > 8) return true;
            string stem = Path.GetFileNameWithoutExtension(fileName);
            if (stem.Length >= 32)
            {
                int hexCount = 0;
                for (int i = 0; i < stem.Length; i++)
                {
                    char c = stem[i];
                    if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F') || c == '-' || c == '_')
                        hexCount++;
                }
                if (hexCount == stem.Length) return true;
            }
            return false;
        }

        private static bool IsInMediaExcluded(string lowerPath)
        {
            string padded = lowerPath + "\\";
            for (int i = 0; i < SkipDirsMedia.Length; i++)
            {
                string ex = SkipDirsMedia[i];
                if (padded.IndexOf(ex, StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private void ScanTree(
            string rootDir,
            Dictionary<string, List<IndexedItem>> collected,
            HashSet<string> seenAppNames,
            HashSet<string> seenPaths,
            bool appsOnly,
            int maxDepth,
            bool isPersonalFolder)
        {
            long minImg = isPersonalFolder ? MinImageBytesLive : MinImageBytesDeepScan;
            Stack<KeyValuePair<string, int>> stack = new Stack<KeyValuePair<string, int>>();
            stack.Push(new KeyValuePair<string, int>(rootDir, 0));

            while (stack.Count > 0)
            {
                _runGate.Wait();
                KeyValuePair<string, int> cur = stack.Pop();
                string dir = cur.Key;
                int depth = cur.Value;

                string lowerDir = dir.ToLowerInvariant();
                bool mediaExcluded = IsInMediaExcluded(lowerDir);

                string[] files = null;
                try { files = Directory.GetFiles(dir); } catch { }

                if (files != null)
                {
                    bool looksLikeAppBinFolder = false;
                    if (!appsOnly && !mediaExcluded)
                    {
                        for (int k = 0; k < files.Length; k++)
                        {
                            string exk = Path.GetExtension(files[k]);
                            if (string.Equals(exk, ".dll", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(exk, ".jar", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(exk, ".pak", StringComparison.OrdinalIgnoreCase))
                            {
                                looksLikeAppBinFolder = true;
                                break;
                            }
                        }
                    }

                    for (int i = 0; i < files.Length; i++)
                    {
                        if (!_runGate.IsSet) _runGate.Wait();

                        string fullPath = files[i];
                        if (seenPaths.Contains(fullPath)) continue;

                        string ext = Path.GetExtension(fullPath);
                        if (string.IsNullOrEmpty(ext)) continue;

                        string fileName = Path.GetFileName(fullPath);
                        string catKey = null;

                        if (AppExts.Contains(ext))
                        {
                            if (string.Equals(ext, ".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                if (IsIgnoredExe(fileName.ToLowerInvariant())) continue;
                                if (mediaExcluded && depth > 4) continue;
                            }
                            string norm = Path.GetFileNameWithoutExtension(fileName).Trim();
                            if (norm.Length == 0 || seenAppNames.Contains(norm)) continue;
                            catKey = "apps";
                        }
                        else if (!appsOnly && !mediaExcluded && !looksLikeAppBinFolder)
                        {
                            if (IsGuidOrCacheFilename(fileName)) continue;

                            if (ImageExts.Contains(ext)) catKey = "images";
                            else if (VideoExts.Contains(ext)) catKey = "video";
                            else if (AudioExts.Contains(ext)) catKey = "audio";
                            else if (DocExts.Contains(ext))
                            {
                                string docStem = Path.GetFileNameWithoutExtension(fileName);
                                if (!IgnoredDocStems.Contains(docStem)) catKey = "docs";
                            }
                        }

                        if (catKey == null) continue;

                        try
                        {
                            FileInfo fi = new FileInfo(fullPath);
                            if (catKey == "images" && fi.Length < minImg) continue;

                            seenPaths.Add(fullPath);
                            if (catKey == "apps") seenAppNames.Add(Path.GetFileNameWithoutExtension(fileName).Trim());

                            IndexedItem item = new IndexedItem();
                            item.Name = catKey == "apps" ? Path.GetFileNameWithoutExtension(fileName) : fileName;
                            item.Path = fullPath;
                            item.Category = catKey;
                            item.Size = fi.Length;
                            item.LastWriteUtcTicks = fi.LastWriteTimeUtc.Ticks;
                            item.Usage = 0;
                            collected[catKey].Add(item);
                        }
                        catch { }
                    }
                }

                if (depth >= maxDepth) continue;

                string[] subDirs = null;
                try { subDirs = Directory.GetDirectories(dir); } catch { }

                if (subDirs != null)
                {
                    for (int i = 0; i < subDirs.Length; i++)
                    {
                        string sub = subDirs[i];
                        string name = Path.GetFileName(sub);
                        if (string.IsNullOrEmpty(name)) continue;
                        if (name.StartsWith(".") || SkipDirsAll.Contains(name)) continue;

                        try
                        {
                            FileAttributes attrs = File.GetAttributes(sub);
                            if ((attrs & FileAttributes.ReparsePoint) != 0) continue;
                        }
                        catch { continue; }

                        stack.Push(new KeyValuePair<string, int>(sub, depth + 1));
                    }
                }
            }
        }

        public static string FormatSize(long bytes)
        {
            double size = bytes;
            string[] units = new string[] { "B", "KB", "MB", "GB", "TB" };
            int idx = 0;
            while (size >= 1024.0 && idx < units.Length - 1)
            {
                size /= 1024.0;
                idx++;
            }
            if (idx == 0) return string.Format("{0} B", (long)size);
            return string.Format("{0:0.0} {1}", size, units[idx]);
        }
    }

    // -----------------------------------------------------------------------
    // Encrypted Personal Vault (AES-256-CBC + HMAC-SHA256 + Windows DPAPI Recovery)
    // -----------------------------------------------------------------------

    public class VaultStore
    {
        private const int SaltLen = 16;
        private const int KeyLen = 32;
        private const int MasterLen = 64; // 32-byte AES key + 32-byte HMAC key
        private const int Pbkdf2Iter = 100000;
        private static readonly byte[] BlobMagic = new byte[] { (byte)'E', (byte)'V', (byte)'L', (byte)'T' };
        private static readonly byte[] DpapiEntropy = Encoding.UTF8.GetBytes("EyeDock.Vault.WinRecovery.v1");

        private static readonly HashSet<string> ImgExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".heic", ".tiff" };

        private readonly object _sync = new object();
        private VaultEnvelope _envelope;
        private byte[] _masterKey; // null when locked!
        private List<VaultEntry> _entries = new List<VaultEntry>();

        public string DataDir { get; private set; }
        public string EnvelopePath { get; private set; }
        public string BlobsDir { get; private set; }
        public string TempDir { get; private set; }
        public bool MoveOriginalOnAdd { get; set; }
        public DateTime LastActivityUtc { get; private set; }

        public bool IsConfigured
        {
            get { lock (_sync) { return _envelope != null && !string.IsNullOrEmpty(_envelope.PwdWrappedKeyB64); } }
        }

        public bool IsUnlocked
        {
            get { lock (_sync) { return _masterKey != null && _masterKey.Length == MasterLen; } }
        }

        public int ItemCount
        {
            get { lock (_sync) { return _entries.Count; } }
        }

        public VaultStore(string dataDir)
        {
            DataDir = dataDir;
            EnvelopePath = Path.Combine(dataDir, "vault.json");
            BlobsDir = Path.Combine(dataDir, "vault_blobs");
            TempDir = Path.Combine(dataDir, "vault_temp");
            MoveOriginalOnAdd = true;
            LastActivityUtc = DateTime.UtcNow;
            WipeTempDecryptedFiles();
            LoadEnvelope();
        }

        public void TouchActivity()
        {
            LastActivityUtc = DateTime.UtcNow;
        }

        private void LoadEnvelope()
        {
            if (!File.Exists(EnvelopePath)) return;
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(VaultEnvelope));
                using (FileStream fs = File.OpenRead(EnvelopePath))
                {
                    VaultEnvelope env = ser.ReadObject(fs) as VaultEnvelope;
                    if (env != null && !string.IsNullOrEmpty(env.PwdWrappedKeyB64))
                    {
                        lock (_sync) { _envelope = env; }
                    }
                }
            }
            catch { }
        }

        private static void MarkHiddenNoIndex(string path, bool isDir)
        {
            try
            {
                if (isDir)
                {
                    if (!Directory.Exists(path)) return;
                    FileAttributes a = File.GetAttributes(path);
                    File.SetAttributes(path, a | FileAttributes.Hidden | FileAttributes.System | FileAttributes.NotContentIndexed);
                }
                else
                {
                    if (!File.Exists(path)) return;
                    FileAttributes a = File.GetAttributes(path);
                    File.SetAttributes(path, a | FileAttributes.Hidden | FileAttributes.System | FileAttributes.NotContentIndexed);
                }
            }
            catch { }
        }

        public static void ScrubWindowsRecentForNames(IEnumerable<string> itemNames, string tempDirSubstring)
        {
            try
            {
                string recentDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Windows", "Recent");
                if (!Directory.Exists(recentDir)) return;

                HashSet<string> matchStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (itemNames != null)
                {
                    foreach (string nm in itemNames)
                    {
                        if (string.IsNullOrEmpty(nm)) continue;
                        string clean = nm.Trim();
                        if (clean.Length >= 2)
                        {
                            matchStems.Add(clean);
                            string stem = Path.GetFileNameWithoutExtension(clean);
                            if (!string.IsNullOrEmpty(stem) && stem.Length >= 2) matchStems.Add(stem);
                        }
                    }
                }

                string subLower = string.IsNullOrEmpty(tempDirSubstring) ? null : tempDirSubstring.ToLowerInvariant();
                string[] lnks = Directory.GetFiles(recentDir, "*.lnk");
                for (int i = 0; i < lnks.Length; i++)
                {
                    string lnkPath = lnks[i];
                    try
                    {
                        string lnkNameNoExt = Path.GetFileNameWithoutExtension(lnkPath) ?? "";
                        bool shouldDelete = matchStems.Contains(lnkNameNoExt);

                        if (!shouldDelete && subLower != null)
                        {
                            byte[] raw = File.ReadAllBytes(lnkPath);
                            if (raw.Length < 65536)
                            {
                                string uni = Encoding.Unicode.GetString(raw).ToLowerInvariant();
                                string asc = Encoding.ASCII.GetString(raw).ToLowerInvariant();
                                if (uni.IndexOf(subLower, StringComparison.Ordinal) >= 0 ||
                                    asc.IndexOf(subLower, StringComparison.Ordinal) >= 0)
                                {
                                    shouldDelete = true;
                                }
                            }
                        }

                        if (shouldDelete)
                        {
                            File.SetAttributes(lnkPath, FileAttributes.Normal);
                            File.Delete(lnkPath);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void SaveEnvelopeLocked()
        {
            if (_envelope == null) return;
            if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(VaultEnvelope));
            string tmp = EnvelopePath + ".tmp";
            using (FileStream fs = File.Create(tmp))
            {
                ser.WriteObject(fs, _envelope);
            }
            if (File.Exists(EnvelopePath))
            {
                try { File.SetAttributes(EnvelopePath, FileAttributes.Normal); } catch { }
                File.Delete(EnvelopePath);
            }
            File.Move(tmp, EnvelopePath);
            MarkHiddenNoIndex(EnvelopePath, false);
        }

        private static byte[] RandomBytes(int count)
        {
            byte[] buf = new byte[count];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buf);
            }
            return buf;
        }

        private static byte[] DeriveKeys(string password, byte[] salt, int iterations)
        {
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password ?? "", salt, iterations))
            {
                return kdf.GetBytes(MasterLen);
            }
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= (a[i] ^ b[i]);
            return diff == 0;
        }

        private static byte[] EncryptBytes(byte[] plain, byte[] key64)
        {
            byte[] encKey = new byte[KeyLen];
            byte[] macKey = new byte[KeyLen];
            Buffer.BlockCopy(key64, 0, encKey, 0, KeyLen);
            Buffer.BlockCopy(key64, KeyLen, macKey, 0, KeyLen);

            byte[] iv = RandomBytes(16);
            byte[] cipher;
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = iv;
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(plain, 0, plain.Length);
                        cs.FlushFinalBlock();
                    }
                    cipher = ms.ToArray();
                }
            }

            byte[] mac;
            using (HMACSHA256 hmac = new HMACSHA256(macKey))
            {
                hmac.TransformBlock(BlobMagic, 0, BlobMagic.Length, null, 0);
                hmac.TransformBlock(iv, 0, iv.Length, null, 0);
                hmac.TransformFinalBlock(cipher, 0, cipher.Length);
                mac = hmac.Hash;
            }

            byte[] outBuf = new byte[BlobMagic.Length + iv.Length + mac.Length + cipher.Length];
            int pos = 0;
            Buffer.BlockCopy(BlobMagic, 0, outBuf, pos, BlobMagic.Length); pos += BlobMagic.Length;
            Buffer.BlockCopy(iv, 0, outBuf, pos, iv.Length); pos += iv.Length;
            Buffer.BlockCopy(mac, 0, outBuf, pos, mac.Length); pos += mac.Length;
            Buffer.BlockCopy(cipher, 0, outBuf, pos, cipher.Length);

            Array.Clear(encKey, 0, encKey.Length);
            Array.Clear(macKey, 0, macKey.Length);
            return outBuf;
        }

        private static byte[] DecryptBytes(byte[] packet, byte[] key64)
        {
            int hdr = BlobMagic.Length + 16 + 32;
            if (packet == null || packet.Length <= hdr) throw new CryptographicException("Invalid vault packet");
            for (int i = 0; i < BlobMagic.Length; i++)
            {
                if (packet[i] != BlobMagic[i]) throw new CryptographicException("Bad magic header");
            }

            byte[] encKey = new byte[KeyLen];
            byte[] macKey = new byte[KeyLen];
            Buffer.BlockCopy(key64, 0, encKey, 0, KeyLen);
            Buffer.BlockCopy(key64, KeyLen, macKey, 0, KeyLen);

            byte[] iv = new byte[16];
            byte[] macStored = new byte[32];
            int cipherLen = packet.Length - hdr;
            Buffer.BlockCopy(packet, BlobMagic.Length, iv, 0, 16);
            Buffer.BlockCopy(packet, BlobMagic.Length + 16, macStored, 0, 32);

            byte[] macActual;
            using (HMACSHA256 hmac = new HMACSHA256(macKey))
            {
                hmac.TransformBlock(BlobMagic, 0, BlobMagic.Length, null, 0);
                hmac.TransformBlock(iv, 0, iv.Length, null, 0);
                hmac.TransformFinalBlock(packet, hdr, cipherLen);
                macActual = hmac.Hash;
            }
            if (!ConstantTimeEquals(macStored, macActual))
            {
                Array.Clear(encKey, 0, encKey.Length);
                Array.Clear(macKey, 0, macKey.Length);
                throw new CryptographicException("Authentication failed");
            }

            try
            {
                using (Aes aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = encKey;
                    aes.IV = iv;
                    using (MemoryStream ms = new MemoryStream())
                    {
                        using (CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                        {
                            cs.Write(packet, hdr, cipherLen);
                            cs.FlushFinalBlock();
                        }
                        return ms.ToArray();
                    }
                }
            }
            finally
            {
                Array.Clear(encKey, 0, encKey.Length);
                Array.Clear(macKey, 0, macKey.Length);
            }
        }

        private static void EncryptFileStream(string srcPath, string dstPath, byte[] key64)
        {
            byte[] encKey = new byte[KeyLen];
            byte[] macKey = new byte[KeyLen];
            Buffer.BlockCopy(key64, 0, encKey, 0, KeyLen);
            Buffer.BlockCopy(key64, KeyLen, macKey, 0, KeyLen);
            byte[] iv = RandomBytes(16);

            try
            {
                using (FileStream outFs = new FileStream(dstPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    // Reserve header: magic(4) + iv(16) + mac(32)
                    outFs.Write(BlobMagic, 0, BlobMagic.Length);
                    outFs.Write(iv, 0, 16);
                    outFs.Write(new byte[32], 0, 32);

                    using (Aes aes = Aes.Create())
                    {
                        aes.KeySize = 256;
                        aes.Mode = CipherMode.CBC;
                        aes.Padding = PaddingMode.PKCS7;
                        aes.Key = encKey;
                        aes.IV = iv;
                        using (CryptoStream cs = new CryptoStream(outFs, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        using (FileStream inFs = new FileStream(srcPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            inFs.CopyTo(cs, 65536);
                            cs.FlushFinalBlock();
                        }
                    }

                    // Rewind and compute Encrypt-then-MAC HMAC over magic || iv || ciphertext
                    // Reopen safely since CryptoStream closes outFs
                }

                byte[] mac;
                using (FileStream readFs = new FileStream(dstPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                using (HMACSHA256 hmac = new HMACSHA256(macKey))
                {
                    hmac.TransformBlock(BlobMagic, 0, BlobMagic.Length, null, 0);
                    hmac.TransformBlock(iv, 0, 16, null, 0);
                    readFs.Position = 52;
                    byte[] buf = new byte[65536];
                    int read;
                    while ((read = readFs.Read(buf, 0, buf.Length)) > 0)
                    {
                        hmac.TransformBlock(buf, 0, read, null, 0);
                    }
                    hmac.TransformFinalBlock(new byte[0], 0, 0);
                    mac = hmac.Hash;

                    readFs.Position = 20;
                    readFs.Write(mac, 0, 32);
                    readFs.Flush();
                }
            }
            finally
            {
                Array.Clear(encKey, 0, encKey.Length);
                Array.Clear(macKey, 0, macKey.Length);
            }
        }

        private static void DecryptFileStream(string blobPath, Stream outStream, byte[] key64)
        {
            byte[] encKey = new byte[KeyLen];
            byte[] macKey = new byte[KeyLen];
            Buffer.BlockCopy(key64, 0, encKey, 0, KeyLen);
            Buffer.BlockCopy(key64, KeyLen, macKey, 0, KeyLen);

            try
            {
                using (FileStream inFs = new FileStream(blobPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (inFs.Length < 53) throw new CryptographicException("Truncated vault blob");
                    byte[] magic = new byte[4];
                    byte[] iv = new byte[16];
                    byte[] macStored = new byte[32];
                    inFs.Read(magic, 0, 4);
                    inFs.Read(iv, 0, 16);
                    inFs.Read(macStored, 0, 32);
                    if (!ConstantTimeEquals(magic, BlobMagic)) throw new CryptographicException("Invalid blob header");

                    byte[] macActual;
                    using (HMACSHA256 hmac = new HMACSHA256(macKey))
                    {
                        hmac.TransformBlock(magic, 0, 4, null, 0);
                        hmac.TransformBlock(iv, 0, 16, null, 0);
                        byte[] buf = new byte[65536];
                        int read;
                        while ((read = inFs.Read(buf, 0, buf.Length)) > 0)
                        {
                            hmac.TransformBlock(buf, 0, read, null, 0);
                        }
                        hmac.TransformFinalBlock(new byte[0], 0, 0);
                        macActual = hmac.Hash;
                    }
                    if (!ConstantTimeEquals(macStored, macActual)) throw new CryptographicException("Integrity check failed");

                    inFs.Position = 52;
                    using (Aes aes = Aes.Create())
                    {
                        aes.KeySize = 256;
                        aes.Mode = CipherMode.CBC;
                        aes.Padding = PaddingMode.PKCS7;
                        aes.Key = encKey;
                        aes.IV = iv;
                        using (CryptoStream cs = new CryptoStream(inFs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        {
                            cs.CopyTo(outStream, 65536);
                        }
                    }
                }
            }
            finally
            {
                Array.Clear(encKey, 0, encKey.Length);
                Array.Clear(macKey, 0, macKey.Length);
            }
        }

        private void SaveManifestLocked()
        {
            if (_envelope == null || _masterKey == null) return;
            VaultManifest m = new VaultManifest();
            m.Entries = new List<VaultEntry>(_entries);
            byte[] jsonBytes;
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(VaultManifest));
            using (MemoryStream ms = new MemoryStream())
            {
                ser.WriteObject(ms, m);
                jsonBytes = ms.ToArray();
            }
            byte[] enc = EncryptBytes(jsonBytes, _masterKey);
            Array.Clear(jsonBytes, 0, jsonBytes.Length);
            _envelope.EncryptedManifestB64 = Convert.ToBase64String(enc);
            SaveEnvelopeLocked();
        }

        private void LoadManifestLocked()
        {
            _entries.Clear();
            if (_envelope == null || _masterKey == null || string.IsNullOrEmpty(_envelope.EncryptedManifestB64)) return;
            byte[] enc = Convert.FromBase64String(_envelope.EncryptedManifestB64);
            byte[] jsonBytes = DecryptBytes(enc, _masterKey);
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(VaultManifest));
                using (MemoryStream ms = new MemoryStream(jsonBytes))
                {
                    VaultManifest m = ser.ReadObject(ms) as VaultManifest;
                    if (m != null && m.Entries != null) _entries = m.Entries;
                }
            }
            finally
            {
                Array.Clear(jsonBytes, 0, jsonBytes.Length);
            }
        }

        public bool SetupNewVault(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 4) return false;
            lock (_sync)
            {
                byte[] master = RandomBytes(MasterLen);
                byte[] salt = RandomBytes(SaltLen);
                byte[] kek = DeriveKeys(password, salt, Pbkdf2Iter);
                byte[] pwdWrap = EncryptBytes(master, kek);
                byte[] dpapiWrap = ProtectedData.Protect(master, DpapiEntropy, DataProtectionScope.CurrentUser);
                Array.Clear(kek, 0, kek.Length);

                _envelope = new VaultEnvelope();
                _envelope.Version = 1;
                _envelope.PasswordSaltB64 = Convert.ToBase64String(salt);
                _envelope.Pbkdf2Iterations = Pbkdf2Iter;
                _envelope.PwdWrappedKeyB64 = Convert.ToBase64String(pwdWrap);
                _envelope.WinDpapiWrappedKeyB64 = Convert.ToBase64String(dpapiWrap);
                _masterKey = master;
                _entries = new List<VaultEntry>();
                if (!Directory.Exists(BlobsDir)) Directory.CreateDirectory(BlobsDir);
                MarkHiddenNoIndex(BlobsDir, true);
                SaveManifestLocked();
                TouchActivity();
                return true;
            }
        }

        public bool UnlockWithPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return false;
            lock (_sync)
            {
                if (_envelope == null) return false;
                try
                {
                    byte[] salt = Convert.FromBase64String(_envelope.PasswordSaltB64);
                    int iter = _envelope.Pbkdf2Iterations > 1000 ? _envelope.Pbkdf2Iterations : Pbkdf2Iter;
                    byte[] kek = DeriveKeys(password, salt, iter);
                    byte[] wrapped = Convert.FromBase64String(_envelope.PwdWrappedKeyB64);
                    byte[] master = DecryptBytes(wrapped, kek);
                    Array.Clear(kek, 0, kek.Length);

                    _masterKey = master;
                    LoadManifestLocked();
                    TouchActivity();
                    return true;
                }
                catch
                {
                    LockVault();
                    return false;
                }
            }
        }

        private static string TryVerifyViaWindowsHello(string message, out bool available)
        {
            available = false;
            try
            {
                string safeMsg = (message ?? "Verify your identity to unlock EyeDock Vault").Replace("'", "''");
                string ps =
                    "Add-Type -AssemblyName System.Runtime.WindowsRuntime; " +
                    "$m = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]; " +
                    "function Aw($op, $t) { $nt = $m.MakeGenericMethod($t).Invoke($null, @($op)); $nt.Wait(-1) | Out-Null; $nt.Result }; " +
                    "$ucv = [Windows.Security.Credentials.UI.UserConsentVerifier,Windows.Security.Credentials.UI,ContentType=WindowsRuntime]; " +
                    "$av = Aw ($ucv::CheckAvailabilityAsync()) ([Windows.Security.Credentials.UI.UserConsentVerifierAvailability]); " +
                    "if ($av.ToString() -ne 'Available') { Write-Output ('UNAVAIL:' + $av.ToString()); exit 0 }; " +
                    "$res = Aw ($ucv::RequestVerificationAsync('" + safeMsg + "')) ([Windows.Security.Credentials.UI.UserConsentVerificationResult]); " +
                    "Write-Output ('RES:' + $res.ToString())";

                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(ps));
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.CreateNoWindow = true;
                psi.StandardOutputEncoding = Encoding.UTF8;

                using (Process proc = Process.Start(psi))
                {
                    if (proc == null) return "";
                    string output = (proc.StandardOutput.ReadToEnd() ?? "").Trim();
                    proc.WaitForExit(120000);
                    string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = lines.Length - 1; i >= 0; i--)
                    {
                        string ln = lines[i].Trim();
                        if (ln.StartsWith("UNAVAIL:", StringComparison.OrdinalIgnoreCase))
                        {
                            available = false;
                            return ln.Substring(8);
                        }
                        if (ln.StartsWith("RES:", StringComparison.OrdinalIgnoreCase))
                        {
                            available = true;
                            return ln.Substring(4);
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        public bool VerifyCurrentWindowsPasswordAndUnlock(IntPtr parentHwnd, out string errorMsg)
        {
            errorMsg = "";
            if (!IsConfigured)
            {
                errorMsg = L10n.T("الخزنة غير مُعدّة بعد.", "Vault is not set up yet.");
                return false;
            }

            // 1. Official Windows 10/11 UserConsentVerifier (supports Password, Windows Hello PIN, Fingerprint & Face!)
            bool helloAvail;
            string helloRes = TryVerifyViaWindowsHello(
                L10n.T("تحقّق من هويتك لفتح خزنة EyeDock", "Verify your identity to unlock EyeDock Vault"),
                out helloAvail);

            if (helloAvail)
            {
                if (string.Equals(helloRes, "Verified", StringComparison.OrdinalIgnoreCase))
                {
                    lock (_sync)
                    {
                        if (_envelope == null || string.IsNullOrEmpty(_envelope.WinDpapiWrappedKeyB64))
                        {
                            errorMsg = L10n.T("مفتاح الاستعادة غير متوفر.", "Recovery key unavailable.");
                            return false;
                        }
                        byte[] dpapiWrap = Convert.FromBase64String(_envelope.WinDpapiWrappedKeyB64);
                        byte[] master = ProtectedData.Unprotect(dpapiWrap, DpapiEntropy, DataProtectionScope.CurrentUser);
                        _masterKey = master;
                        LoadManifestLocked();
                        TouchActivity();
                        return true;
                    }
                }
                if (string.Equals(helloRes, "Canceled", StringComparison.OrdinalIgnoreCase))
                {
                    errorMsg = L10n.T("تم إلغاء التحقق من ويندوز.", "Windows verification cancelled.");
                    return false;
                }
                if (string.Equals(helloRes, "RetriesExhausted", StringComparison.OrdinalIgnoreCase))
                {
                    errorMsg = L10n.T("❌ تم استنفاد المحاولات — حاول لاحقاً.", "❌ Too many attempts — please try again later.");
                    return false;
                }
                errorMsg = L10n.T("❌ لم يتم التحقق من حساب ويندوز.", "❌ Windows verification failed.");
                return false;
            }

            // 2. Classic Win32 Credential Prompt fallback (CREDUIWIN_GENERIC avoids unreadable CloudAP/Hello protected buffers!)
            NativeMethods.CREDUI_INFO ui = new NativeMethods.CREDUI_INFO();
            ui.cbSize = Marshal.SizeOf(ui);
            ui.hwndParent = parentHwnd;
            ui.pszCaptionText = L10n.T("استعادة خزنة EyeDock", "EyeDock Vault Recovery");
            ui.pszMessageText = L10n.T(
                "أدخل اسم المستخدم وكلمة مرور حساب ويندوز الحالي لفتح الخزنة:",
                "Enter your current Windows account username and password to unlock the Vault:");

            uint authPkg = 0;
            IntPtr outBuf = IntPtr.Zero;
            uint outSize = 0;
            bool save = false;

            uint ret = NativeMethods.CredUIPromptForWindowsCredentialsW(
                ref ui,
                0,
                ref authPkg,
                IntPtr.Zero,
                0,
                out outBuf,
                out outSize,
                ref save,
                NativeMethods.CREDUIWIN_GENERIC);

            if (ret == 1223) // ERROR_CANCELLED
            {
                errorMsg = L10n.T("تم إلغاء التحقق.", "Verification cancelled.");
                return false;
            }
            if (ret != 0 || outBuf == IntPtr.Zero)
            {
                errorMsg = L10n.T("تعذّر فتح نافذة التحقق من ويندوز.", "Could not open Windows verification prompt.");
                return false;
            }

            StringBuilder userSb = new StringBuilder(512);
            StringBuilder domainSb = new StringBuilder(512);
            StringBuilder passSb = new StringBuilder(512);
            IntPtr token = IntPtr.Zero;
            try
            {
                int uLen = userSb.Capacity;
                int dLen = domainSb.Capacity;
                int pLen = passSb.Capacity;
                bool unpacked = NativeMethods.CredUnPackAuthenticationBufferW(
                    0, outBuf, outSize, userSb, ref uLen, domainSb, ref dLen, passSb, ref pLen);
                if (!unpacked)
                {
                    userSb.Clear(); domainSb.Clear(); passSb.Clear();
                    uLen = userSb.Capacity; dLen = domainSb.Capacity; pLen = passSb.Capacity;
                    unpacked = NativeMethods.CredUnPackAuthenticationBufferW(
                        1 /* CRED_PACK_PROTECTED_CREDENTIALS */, outBuf, outSize, userSb, ref uLen, domainSb, ref dLen, passSb, ref pLen);
                }
                if (!unpacked)
                {
                    int upErr = Marshal.GetLastWin32Error();
                    errorMsg = string.Format(
                        L10n.T("تعذّرت قراءة بيانات التحقق (رمز: {0}).", "Could not read credential buffer (code: {0})."),
                        upErr);
                    return false;
                }

                string rawUser = userSb.ToString();
                string domain = domainSb.ToString();
                string password = passSb.ToString();

                if (string.IsNullOrEmpty(domain) && rawUser.IndexOf('\\') > 0)
                {
                    int idx = rawUser.IndexOf('\\');
                    domain = rawUser.Substring(0, idx);
                    rawUser = rawUser.Substring(idx + 1);
                }
                if (string.IsNullOrEmpty(domain)) domain = ".";

                bool ok = NativeMethods.LogonUserW(
                    rawUser, domain, password,
                    NativeMethods.LOGON32_LOGON_INTERACTIVE,
                    NativeMethods.LOGON32_PROVIDER_DEFAULT,
                    out token);

                if (!ok)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 1326) // ERROR_LOGON_FAILURE
                    {
                        errorMsg = L10n.T("❌ كلمة مرور ويندوز غير صحيحة!", "❌ Incorrect Windows password!");
                        return false;
                    }
                    ok = NativeMethods.LogonUserW(
                        rawUser, domain, password,
                        NativeMethods.LOGON32_LOGON_NETWORK,
                        NativeMethods.LOGON32_PROVIDER_DEFAULT,
                        out token);
                    if (!ok)
                    {
                        int err2 = Marshal.GetLastWin32Error();
                        if (err2 == 1326)
                            errorMsg = L10n.T("❌ كلمة مرور ويندوز غير صحيحة!", "❌ Incorrect Windows password!");
                        else
                            errorMsg = string.Format(L10n.T("تعذّر التحقق من كلمة المرور (رمز: {0}).", "Windows password verification failed (code: {0})."), err2);
                        return false;
                    }
                }

                // Ensure the verified Windows account matches the CURRENT logged-in Windows user SID!
                using (WindowsIdentity currentId = WindowsIdentity.GetCurrent())
                using (WindowsIdentity logonId = new WindowsIdentity(token))
                {
                    if (currentId.User == null || logonId.User == null || !currentId.User.Equals(logonId.User))
                    {
                        errorMsg = L10n.T("❌ يجب إدخال كلمة مرور نفس حساب ويندوز الحالي.", "❌ Must match the current Windows user account.");
                        return false;
                    }
                }

                // Unwrap DPAPI-bound Master Key now that OS verification succeeded!
                lock (_sync)
                {
                    if (_envelope == null || string.IsNullOrEmpty(_envelope.WinDpapiWrappedKeyB64))
                    {
                        errorMsg = L10n.T("مفتاح الاستعادة غير متوفر.", "Recovery key unavailable.");
                        return false;
                    }
                    byte[] dpapiWrap = Convert.FromBase64String(_envelope.WinDpapiWrappedKeyB64);
                    byte[] master = ProtectedData.Unprotect(dpapiWrap, DpapiEntropy, DataProtectionScope.CurrentUser);
                    _masterKey = master;
                    LoadManifestLocked();
                    TouchActivity();
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMsg = L10n.T("فشل استعادة الخزنة: ", "Vault recovery failed: ") + ex.Message;
                return false;
            }
            finally
            {
                if (token != IntPtr.Zero) NativeMethods.CloseHandle(token);
                if (outBuf != IntPtr.Zero) NativeMethods.CoTaskMemFree(outBuf);
                userSb.Clear(); domainSb.Clear(); passSb.Clear();
            }
        }

        public bool ChangePassword(string newPassword)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4) return false;
            lock (_sync)
            {
                if (_masterKey == null || _envelope == null) return false;
                byte[] salt = RandomBytes(SaltLen);
                byte[] kek = DeriveKeys(newPassword, salt, Pbkdf2Iter);
                byte[] pwdWrap = EncryptBytes(_masterKey, kek);
                Array.Clear(kek, 0, kek.Length);

                _envelope.PasswordSaltB64 = Convert.ToBase64String(salt);
                _envelope.Pbkdf2Iterations = Pbkdf2Iter;
                _envelope.PwdWrappedKeyB64 = Convert.ToBase64String(pwdWrap);
                _envelope.WinDpapiWrappedKeyB64 = Convert.ToBase64String(
                    ProtectedData.Protect(_masterKey, DpapiEntropy, DataProtectionScope.CurrentUser));
                SaveManifestLocked();
                TouchActivity();
                return true;
            }
        }

        public void LockVault()
        {
            List<string> scrubNames = new List<string>();
            lock (_sync)
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (!string.IsNullOrEmpty(_entries[i].Name)) scrubNames.Add(_entries[i].Name);
                }
                if (_masterKey != null)
                {
                    Array.Clear(_masterKey, 0, _masterKey.Length);
                    _masterKey = null;
                }
                _entries.Clear();
            }
            WipeTempDecryptedFiles();
            ScrubWindowsRecentForNames(scrubNames, "vault_temp");
        }

        public void WipeTempDecryptedFiles()
        {
            try
            {
                if (!Directory.Exists(TempDir)) return;
                ClearReadOnlyRecursive(TempDir, true);
                Directory.Delete(TempDir, true);
            }
            catch { }
        }

        private static bool IsProtectedSystemPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return true;
            try
            {
                string norm = Path.GetFullPath(fullPath).TrimEnd('\\', '/').ToLowerInvariant();
                if (norm.Length <= 3) return true; // drive root like C:
                string win = (Environment.GetFolderPath(Environment.SpecialFolder.Windows) ?? "").TrimEnd('\\', '/').ToLowerInvariant();
                string pf = (Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) ?? "").TrimEnd('\\', '/').ToLowerInvariant();
                string pf86 = (Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) ?? "").TrimEnd('\\', '/').ToLowerInvariant();
                string appDir = (AppDomain.CurrentDomain.BaseDirectory ?? "").TrimEnd('\\', '/').ToLowerInvariant();
                if (norm == win || norm == pf || norm == pf86 || norm == appDir) return true;
                if (win.Length > 0 && norm.StartsWith(win + "\\")) return true;
                if (appDir.Length > 0 && norm.StartsWith(appDir + "\\")) return true;
            }
            catch { return true; }
            return false;
        }

        private static void ClearReadOnlyRecursive(string path, bool isDir)
        {
            if (!isDir)
            {
                FileAttributes a = File.GetAttributes(path);
                if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(path, FileAttributes.Normal);
                return;
            }
            foreach (string f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    FileAttributes a = File.GetAttributes(f);
                    if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(f, FileAttributes.Normal);
                }
                catch { }
            }
        }

        public bool AddPath(string path, string displayNameOverride, out string errorMsg)
        {
            bool deleted;
            return AddPath(path, displayNameOverride, MoveOriginalOnAdd, out errorMsg, out deleted);
        }

        public bool AddPath(string path, string displayNameOverride, bool moveOriginal, out string errorMsg, out bool originalDeleted)
        {
            errorMsg = "";
            originalDeleted = false;
            if (!IsUnlocked)
            {
                errorMsg = L10n.T("افتح الخزنة أولاً!", "Unlock the Vault first!");
                return false;
            }
            if (string.IsNullOrEmpty(path)) return false;

            // Support Store/UWP app shortcuts ("shell:AppsFolder\...")
            if (path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
            {
                lock (_sync)
                {
                    VaultEntry ae = new VaultEntry();
                    ae.Id = Guid.NewGuid().ToString("N");
                    ae.Name = string.IsNullOrEmpty(displayNameOverride) ? path : displayNameOverride;
                    ae.OriginalPath = path;
                    ae.EntryKind = "APP";
                    ae.OriginalSize = 0;
                    ae.AddedUtcTicks = DateTime.UtcNow.Ticks;
                    ae.BlobFileName = "";
                    _entries.Insert(0, ae);
                    SaveManifestLocked();
                    TouchActivity();
                    return true;
                }
            }

            bool isFile = File.Exists(path);
            bool isDir = !isFile && Directory.Exists(path);
            if (!isFile && !isDir)
            {
                errorMsg = L10n.T("المسار غير موجود.", "Path does not exist.");
                return false;
            }

            string id = Guid.NewGuid().ToString("N");
            string blobName = id + ".evlt";
            if (!Directory.Exists(BlobsDir)) Directory.CreateDirectory(BlobsDir);
            MarkHiddenNoIndex(BlobsDir, true);
            string blobPath = Path.Combine(BlobsDir, blobName);
            string blobTmp = blobPath + ".tmp";
            string tempZip = null;

            try
            {
                string srcToEncrypt = path;
                long origSize = 0;
                string kind = "FILE";
                string name = Path.GetFileName(path.TrimEnd('\\', '/'));
                if (string.IsNullOrEmpty(name)) name = path;

                if (isDir)
                {
                    tempZip = Path.Combine(Path.GetTempPath(), "eyedock_vault_" + id + ".zip");
                    if (File.Exists(tempZip)) File.Delete(tempZip);
                    ZipFile.CreateFromDirectory(path, tempZip, CompressionLevel.Fastest, false);
                    srcToEncrypt = tempZip;
                    origSize = new FileInfo(tempZip).Length;
                    kind = "DIR_ZIP";
                }
                else
                {
                    origSize = new FileInfo(path).Length;
                    string ext = (Path.GetExtension(path) ?? "").ToLowerInvariant();
                    if (ImgExts.Contains(ext)) kind = "IMAGE";
                    else if (ext == ".exe" || ext == ".lnk") kind = "APP";
                }

                byte[] keyCopy;
                lock (_sync)
                {
                    if (_masterKey == null) { errorMsg = L10n.T("الخزنة مقفلة.", "Vault is locked."); return false; }
                    keyCopy = (byte[])_masterKey.Clone();
                }

                try
                {
                    EncryptFileStream(srcToEncrypt, blobTmp, keyCopy);
                }
                finally
                {
                    Array.Clear(keyCopy, 0, keyCopy.Length);
                }

                if (File.Exists(blobPath)) File.Delete(blobPath);
                File.Move(blobTmp, blobPath);
                MarkHiddenNoIndex(blobPath, false);

                VaultEntry entry = new VaultEntry();
                entry.Id = id;
                entry.Name = name;
                entry.OriginalPath = path;
                entry.EntryKind = kind;
                entry.OriginalSize = origSize;
                entry.AddedUtcTicks = DateTime.UtcNow.Ticks;
                entry.BlobFileName = blobName;

                lock (_sync)
                {
                    if (_masterKey == null)
                    {
                        try { File.Delete(blobPath); } catch { }
                        return false;
                    }
                    _entries.Insert(0, entry);
                    SaveManifestLocked();
                    TouchActivity();
                }

                if (moveOriginal)
                {
                    if (IsProtectedSystemPath(path))
                    {
                        errorMsg = L10n.T("حُفظت نسخة في الخزنة (لم يُحذف الأصل لأنه مجلد/ملف نظام محمي).", "Saved copy in Vault (original kept because it is a protected system path).");
                    }
                    else
                    {
                        try
                        {
                            ClearReadOnlyRecursive(path, isDir);
                            if (isDir) Directory.Delete(path, true);
                            else File.Delete(path);
                            originalDeleted = true;

                            // Immediately notify Windows Explorer/Desktop & scrub Windows Recent shortcuts so it disappears from search!
                            try { NativeMethods.SHChangeNotify(isDir ? NativeMethods.SHCNE_RMDIR : NativeMethods.SHCNE_DELETE, NativeMethods.SHCNF_PATHW, path, IntPtr.Zero); } catch { }
                            string parentDir = Path.GetDirectoryName(path.TrimEnd('\\', '/'));
                            if (!string.IsNullOrEmpty(parentDir))
                            {
                                try { NativeMethods.SHChangeNotify(NativeMethods.SHCNE_UPDATEDIR, NativeMethods.SHCNF_PATHW, parentDir, IntPtr.Zero); } catch { }
                            }
                            ScrubWindowsRecentForNames(new string[] { name }, path);
                        }
                        catch
                        {
                            errorMsg = L10n.T("حُفظ الملف في الخزنة، لكن تعذّر حذف الأصل (قد يكون مفتوحاً ببرنامج آخر).", "Saved in Vault, but original could not be deleted (file may be in use).");
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                try { if (File.Exists(blobTmp)) File.Delete(blobTmp); } catch { }
                errorMsg = ex.Message;
                return false;
            }
            finally
            {
                try { if (tempZip != null && File.Exists(tempZip)) File.Delete(tempZip); } catch { }
            }
        }

        public VaultEntry GetEntryById(string vaultId)
        {
            string id = StripVaultPrefix(vaultId);
            lock (_sync)
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (string.Equals(_entries[i].Id, id, StringComparison.OrdinalIgnoreCase))
                        return _entries[i];
                }
            }
            return null;
        }

        public static string StripVaultPrefix(string pathOrId)
        {
            if (string.IsNullOrEmpty(pathOrId)) return "";
            if (pathOrId.StartsWith("vault://", StringComparison.OrdinalIgnoreCase))
                return pathOrId.Substring(8);
            return pathOrId;
        }

        public List<IndexedItem> QueryVaultItems(string query)
        {
            List<IndexedItem> res = new List<IndexedItem>();
            if (!IsUnlocked) return res;
            string q = string.IsNullOrEmpty(query) ? "" : query.Trim().ToLowerInvariant();
            lock (_sync)
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    VaultEntry ve = _entries[i];
                    if (q.Length > 0 && (ve.Name ?? "").ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0)
                        continue;

                    IndexedItem it = new IndexedItem();
                    it.Name = ve.Name;
                    it.Path = "vault://" + ve.Id;
                    it.Category = "vault";
                    it.Size = ve.OriginalSize;
                    it.LastWriteUtcTicks = ve.AddedUtcTicks;
                    it.Usage = 0;
                    it.ActionKind = CardActionKind.VaultItem;
                    it.ExtraPayload = ve.EntryKind ?? "FILE";
                    it.CustomExtBadge = ve.EntryKind == "IMAGE" ? "IMG🔐" : (ve.EntryKind == "APP" ? "APP🔐" : (ve.EntryKind == "DIR_ZIP" ? "DIR🔐" : "LOCK"));
                    DateTime localDt = new DateTime(ve.AddedUtcTicks, DateTimeKind.Utc).ToLocalTime();
                    it.CustomSubtitle = string.Format(
                        L10n.T("مشفّر AES-256  •  {0}  •  {1}", "AES-256 Encrypted  •  {0}  •  {1}"),
                        ve.EntryKind == "APP" && string.IsNullOrEmpty(ve.BlobFileName) ? L10n.T("تطبيق محمي", "Protected App") : FileIndexStore.FormatSize(ve.OriginalSize),
                        localDt.ToString("MMM dd HH:mm", CultureInfo.InvariantCulture));
                    res.Add(it);
                }
            }
            return res;
        }

        public byte[] DecryptEntryToMemory(string vaultId, long maxBytes)
        {
            VaultEntry ve = GetEntryById(vaultId);
            if (ve == null || string.IsNullOrEmpty(ve.BlobFileName) || ve.OriginalSize > maxBytes) return null;
            string blobPath = Path.Combine(BlobsDir, ve.BlobFileName);
            if (!File.Exists(blobPath)) return null;

            byte[] keyCopy;
            lock (_sync)
            {
                if (_masterKey == null) return null;
                keyCopy = (byte[])_masterKey.Clone();
                TouchActivity();
            }
            try
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    DecryptFileStream(blobPath, ms, keyCopy);
                    return ms.ToArray();
                }
            }
            finally
            {
                Array.Clear(keyCopy, 0, keyCopy.Length);
            }
        }

        public string DecryptEntryToTempFile(string vaultId)
        {
            VaultEntry ve = GetEntryById(vaultId);
            if (ve == null) return null;
            if (string.IsNullOrEmpty(ve.BlobFileName)) return ve.OriginalPath; // Protected UWP/shell app shortcut

            string blobPath = Path.Combine(BlobsDir, ve.BlobFileName);
            if (!File.Exists(blobPath)) return null;

            byte[] keyCopy;
            lock (_sync)
            {
                if (_masterKey == null) return null;
                keyCopy = (byte[])_masterKey.Clone();
                TouchActivity();
            }
            try
            {
                string itemTempDir = Path.Combine(TempDir, ve.Id);
                if (!Directory.Exists(TempDir)) Directory.CreateDirectory(TempDir);
                MarkHiddenNoIndex(TempDir, true);
                if (!Directory.Exists(itemTempDir)) Directory.CreateDirectory(itemTempDir);
                MarkHiddenNoIndex(itemTempDir, true);
                if (ve.EntryKind == "DIR_ZIP")
                {
                    string tmpZip = Path.Combine(itemTempDir, ve.Id + ".zip");
                    using (FileStream fs = new FileStream(tmpZip, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        DecryptFileStream(blobPath, fs, keyCopy);
                    }
                    string outFolder = Path.Combine(itemTempDir, ve.Name);
                    if (Directory.Exists(outFolder)) Directory.Delete(outFolder, true);
                    ZipFile.ExtractToDirectory(tmpZip, outFolder);
                    MarkHiddenNoIndex(outFolder, true);
                    try { File.Delete(tmpZip); } catch { }
                    return outFolder;
                }
                else
                {
                    string outPath = Path.Combine(itemTempDir, ve.Name);
                    using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        DecryptFileStream(blobPath, fs, keyCopy);
                    }
                    MarkHiddenNoIndex(outPath, false);
                    return outPath;
                }
            }
            finally
            {
                Array.Clear(keyCopy, 0, keyCopy.Length);
            }
        }

        public bool RestoreEntryToPath(string vaultId, string destinationPath, bool removeFromVault, out string errorMsg)
        {
            errorMsg = "";
            VaultEntry ve = GetEntryById(vaultId);
            if (ve == null) { errorMsg = L10n.T("العنصر غير موجود.", "Item not found."); return false; }
            if (string.IsNullOrEmpty(ve.BlobFileName))
            {
                if (removeFromVault) DeleteEntry(vaultId);
                return true;
            }
            string blobPath = Path.Combine(BlobsDir, ve.BlobFileName);
            if (!File.Exists(blobPath)) { errorMsg = L10n.T("الملف المشفّر مفقود.", "Encrypted blob missing."); return false; }

            byte[] keyCopy;
            lock (_sync)
            {
                if (_masterKey == null) { errorMsg = L10n.T("الخزنة مقفلة.", "Vault is locked."); return false; }
                keyCopy = (byte[])_masterKey.Clone();
                TouchActivity();
            }
            try
            {
                if (ve.EntryKind == "DIR_ZIP")
                {
                    string tmpZip = Path.Combine(Path.GetTempPath(), "eyedock_rst_" + ve.Id + ".zip");
                    try
                    {
                        using (FileStream fs = new FileStream(tmpZip, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            DecryptFileStream(blobPath, fs, keyCopy);
                        }
                        if (!Directory.Exists(destinationPath)) Directory.CreateDirectory(destinationPath);
                        ZipFile.ExtractToDirectory(tmpZip, destinationPath);
                    }
                    finally
                    {
                        try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
                    }
                }
                else
                {
                    string dir = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    using (FileStream fs = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        DecryptFileStream(blobPath, fs, keyCopy);
                    }
                }
                if (removeFromVault) DeleteEntry(vaultId);
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
            finally
            {
                Array.Clear(keyCopy, 0, keyCopy.Length);
            }
        }

        public bool DeleteEntry(string vaultId)
        {
            string id = StripVaultPrefix(vaultId);
            string blobName = null;
            bool removed = false;
            lock (_sync)
            {
                if (_masterKey == null) return false;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (string.Equals(_entries[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        blobName = _entries[i].BlobFileName;
                        _entries.RemoveAt(i);
                        removed = true;
                        break;
                    }
                }
                if (removed) SaveManifestLocked();
                TouchActivity();
            }
            if (removed && !string.IsNullOrEmpty(blobName))
            {
                try
                {
                    string p = Path.Combine(BlobsDir, blobName);
                    if (File.Exists(p)) File.Delete(p);
                }
                catch { }
            }
            return removed;
        }
    }

    // -----------------------------------------------------------------------
    // Main Living EyeDock v8.2 Bilingual Eyes, 34 Heads, Faces & Encrypted Vault
    // -----------------------------------------------------------------------

    public class EyeDockForm : Form
    {
        private const int BaseEyeW = 94;
        private const int BaseEyeH = 52;
        private const int BaseHeadSize = 86;
        private const int BasePairGap = 0;
        private const int DockW = 738;
        private const int BarH = 94;
        private const int PanelH = 454;
        private const int CustomizeH = 404;
        private const int EyeCareBannerW = 420;
        private const int EyeCareBannerH = 34;
        private const int HotkeyIdPrimary = 0x5151;
        private const int HotkeyIdFallback = 0x5152;

        private static readonly KeyValuePair<string, float>[] EyeScalePresets = new KeyValuePair<string, float>[]
        {
            new KeyValuePair<string, float>("أصغر ×2", 0.46f),
            new KeyValuePair<string, float>("أصغر ×1", 0.62f),
            new KeyValuePair<string, float>("صغير", 0.80f),
            new KeyValuePair<string, float>("متوسط", 1.00f),
            new KeyValuePair<string, float>("كبير", 1.22f),
            new KeyValuePair<string, float>("فائق HD ✦", 1.45f)
        };

        private static readonly KeyValuePair<string, int>[] CpuThresholdPresets = new KeyValuePair<string, int>[]
        {
            new KeyValuePair<string, int>("20%", 20),
            new KeyValuePair<string, int>("30%", 30),
            new KeyValuePair<string, int>("50%", 50),
            new KeyValuePair<string, int>("70%", 70),
            new KeyValuePair<string, int>("85%", 85),
            new KeyValuePair<string, int>("معطّل", 0)
        };

        private static string GetScaleLabel(float val, string arFallback)
        {
            if (!L10n.IsEn) return arFallback;
            if (Math.Abs(val - 0.46f) < 0.02f) return "Micro 2x";
            if (Math.Abs(val - 0.62f) < 0.02f) return "Compact";
            if (Math.Abs(val - 0.80f) < 0.02f) return "Small";
            if (Math.Abs(val - 1.00f) < 0.02f) return "Normal";
            if (Math.Abs(val - 1.22f) < 0.02f) return "Large";
            if (Math.Abs(val - 1.45f) < 0.02f) return "Ultra HD ✦";
            return arFallback;
        }

        private static string GetCpuPresetLabel(int val, string arFallback)
        {
            if (val == 0) return L10n.T("معطّل", "Off");
            return arFallback;
        }

        private static readonly int[] CpuTrayMenuValues = new int[] { 0, 20, 30, 40, 50, 60, 70, 80, 90 };

        private static readonly Color ColTransparent = Color.FromArgb(1, 1, 1);
        private static readonly Color ColCard = Color.FromArgb(26, 26, 33);
        private static readonly Color ColPill = Color.FromArgb(34, 34, 42);
        private static readonly Color ColBorder = Color.FromArgb(56, 56, 68);
        private static readonly Color ColText = Color.FromArgb(248, 248, 252);
        private static readonly Color ColMuted = Color.FromArgb(150, 150, 166);
        private static readonly Color ColAccent = Color.FromArgb(10, 132, 255);
        private static readonly Color ColDanger = Color.FromArgb(255, 69, 58);
        private static readonly Color ColSuccess = Color.FromArgb(48, 209, 88);
        private static readonly Color ColCyan = Color.FromArgb(6, 182, 212);

        private readonly FileIndexStore _store;
        private readonly VaultStore _vault;
        private readonly SystemMonitor _monitor;
        private readonly EyeSettings _eyeSettings;
        private readonly System.Windows.Forms.Timer _collapseTimer;
        private readonly System.Windows.Forms.Timer _guardTimer;
        private readonly System.Windows.Forms.Timer _tickTimer;
        private readonly System.Windows.Forms.Timer _clipDebounceTimer;
        private readonly System.Windows.Forms.Timer _eyeCareTimer;
        private readonly System.Windows.Forms.Timer _multiClickResolveTimer;

        private EyeOverlayForm _eyeOverlay;
        private SmoothPanel _studioMacroPreview;
        private readonly List<PillButton> _studioModeBtns = new List<PillButton>();
        private readonly List<PillButton> _studioPairBtns = new List<PillButton>();
        private readonly List<PillButton> _studioSizeBtns = new List<PillButton>();
        private readonly List<PillButton> _studioCpuBtns = new List<PillButton>();
        private readonly List<PillButton> _studioHideSecBtns = new List<PillButton>();
        private readonly List<PillButton> _studioHeadBtns = new List<PillButton>();
        private PillButton _studioHideToggleBtn;
        private Label _studioHideSecBadge;
        private FlowLayoutPanel _studioShapesRow;
        private FlowLayoutPanel _studioColorsRow;
        private FlowLayoutPanel _studioHeadsGrid;
        private Panel _studioFacesPanel;
        private FlowLayoutPanel _studioFacesList;
        private Label _studioFacesEmptyLbl;
        private FlowLayoutPanel _studioHeadControlsRow;
        private PillButton _studioEditFaceBtn;
        private PillButton _studioDelFaceBtn;
        private PillButton _studioHeadEyesBtn;
        private PillButton _studioHeadSleepBtn;
        private PillButton _studioHeadMotionBtn;
        private PillButton _studioHeadLaughBtn;
        private Label _studioTipLabel;
        private Label _studioCpuBadge;
        private SmoothPanel _eyeCareBanner;
        private Label _eyeCareLabel;
        private SmoothPanel _barPanel;
        private SmoothPanel _dropdownPanel;
        private SmoothPanel _customizePanel;
        private SmoothPanel _previewOverlay;
        private PictureBox _previewPicBox;
        private TextBox _previewTextBox;
        private Label _previewTitleLbl;
        private Label _previewMetaLbl;
        private PillButton _previewPinBtn;
        private PillButton _previewOpenBtn;
        private PillButton _previewCopyBtn;
        private PillButton _previewFolderBtn;
        private PillButton _previewShelfBtn;
        private IndexedItem _previewItem;
        private Bitmap _previewBitmap;

        private SmoothPanel _noteEditorOverlay;
        private TextBox _noteTitleBox;
        private TextBox _noteBodyBox;
        private Label _noteMetaLbl;
        private PillButton _notePinBtn;
        private PillButton _noteDeleteBtn;
        private string _editingNoteId;

        private SmoothPanel _vaultLockOverlay;
        private Label _vaultTitleLbl;
        private Label _vaultDescLbl;
        private TextBox _vaultPassBox;
        private SmoothPanel _vaultConfirmWrap;
        private TextBox _vaultConfirmBox;
        private Label _vaultErrLbl;
        private PillButton _vaultPrimaryBtn;
        private PillButton _vaultForgotBtn;
        private PillButton _vaultSkipResetBtn;
        private PillButton _vaultShowPwdBtn;
        private int _vaultUiMode; // 0=Setup, 1=Unlock, 2=ResetAfterWinAuth
        private bool _vaultPwdShown;
        private string[] _pendingVaultMovePaths;

        public bool RestartForLanguage { get; private set; }
        public bool ReopenStudioAfterRestart { get; private set; }
        public string ReopenCategoryAfterRestart { get; private set; }
        private readonly bool _reopenStudioOnStart;
        private readonly string _reopenCategoryOnStart;
        private bool _didReopenOnStart;
        private bool _cleanedUp;

        private VirtualCardList _cardList;
        private FlowLayoutPanel _filterBar;
        private FlowLayoutPanel _extFilterBar;
        private TextBox _searchBox;
        private Label _searchPlaceholder;
        private Label _clearSearchBtn;
        private PillButton _scopeToggleBtn;
        private Label _statusLabel;
        private Label _panelTitleLabel;
        private Label _panelHintLabel;
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _eyeMenu;
        private ContextMenuStrip _itemMenu;
        private IndexedItem _contextTargetItem;

        private readonly Dictionary<string, SmoothPanel> _catBoxes = new Dictionary<string, SmoothPanel>();
        private readonly Dictionary<string, Label> _catCountLabels = new Dictionary<string, Label>();

        private float _lookX;
        private float _lookY;
        private float _eyeGlowPhase;
        private float _blinkAmount;
        private int _blinkDir;
        private bool _prevMouseDown;
        private Point _prevCursorPos;
        private int _stationaryFrames;
        private int _idleBlinkCounter = 320;
        private readonly Random _rng = new Random();

        private bool _eyeHovered;
        private bool _expanded;
        private bool _customizeOpen;
        private bool _autoPaused;
        private bool _isDropHovering;
        private bool _isDraggingOutCard;
        private string _activeCategory;
        private bool _searchAllCategories;
        private string _activeDriveFilter = "ALL";
        private string _activeExtFilter = "ALL";
        private SortMode _activeSortMode = SortMode.MostUsed;
        private string _activeHotkeyLabel = "Alt+Space";

        private bool _eyeMouseDown;
        private long _eyePressStartTicks;
        private float _eyeHoldProgress;
        private bool _isDraggingEye;
        private Point _dragGrabOffset;
        private double _eyeMasterAlpha = 1.0;

        private long _suppressClipboardUntilTicks;
        private int _eyeCareElapsedSeconds;
        private int _eyeCareBreakRemaining;
        private bool _eyeCareBreakActive;

        // v7.2 Head Animation, Configurable Sleep, Head-Shake, Double-Click Laugh & Snake Tongue State
        private long _lastActivityTicks = DateTime.UtcNow.Ticks;
        private float _headPhase;
        private float _sleepBlend;
        private float _headClickBounce;
        private float _wakeBounce;
        private long _snakeTongueTicks;
        private float _snakeTongueProg;
        private long _lastHeadClickTicks;
        private int _headClickStreak;
        private long _headLaughTicks;
        private double _headLaughDuration = 1.75;
        private float _headLaughBlend;
        private float _headLaughIntensity = 1.0f;
        private long _headShakeTicks;
        private float _headShakeBlend;
        private bool _forceSleepTest;
        private long _forceSleepStartTicks;
        private int _wiggleLastDir;
        private int _wiggleFlips;
        private long _wiggleStartTicks;
        private bool _tempHidden;
        private long _tempHideUntilTicks;
        private bool _pendingHideAllowTemp;

        private bool IsFacesTab
        {
            get { return string.Equals(_eyeSettings.AvatarMode, "faces", StringComparison.OrdinalIgnoreCase); }
        }

        private bool IsHeadsTab
        {
            get { return string.Equals(_eyeSettings.AvatarMode, "heads", StringComparison.OrdinalIgnoreCase); }
        }

        private bool IsHeadMode
        {
            get { return IsHeadsTab || IsFacesTab; }
        }

        private int CurrentEyeW
        {
            get
            {
                if (IsHeadMode) return Math.Max(36, (int)Math.Round(BaseHeadSize * _eyeSettings.EyeScale));
                int baseW = _eyeSettings.EyeCount == 2 ? (BaseEyeW * 2 + BasePairGap) : BaseEyeW;
                int minW = _eyeSettings.EyeCount == 2 ? 70 : 34;
                return Math.Max(minW, (int)Math.Round(baseW * _eyeSettings.EyeScale));
            }
        }

        private int CurrentEyeH
        {
            get
            {
                if (IsHeadMode) return Math.Max(36, (int)Math.Round(BaseHeadSize * _eyeSettings.EyeScale));
                return Math.Max(19, (int)Math.Round(BaseEyeH * _eyeSettings.EyeScale));
            }
        }

        private void ResetIdleActivity()
        {
            _lastActivityTicks = DateTime.UtcNow.Ticks;
            if (_forceSleepTest)
            {
                double sinceSleepMs = (DateTime.UtcNow.Ticks - _forceSleepStartTicks) / 10000.0;
                if (sinceSleepMs > 650.0) _forceSleepTest = false;
            }
            if (_sleepBlend > 0.35f && !_forceSleepTest) _wakeBounce = 1.0f;
        }

        private void TriggerHeadClickReaction()
        {
            if (_tempHidden) return;
            _forceSleepTest = false;
            ResetIdleActivity();
            if (_headLaughTicks == 0) _headClickBounce = 1.0f;
            if (IsHeadMode && string.Equals(_eyeSettings.HeadShape, "snake", StringComparison.OrdinalIgnoreCase))
            {
                _snakeTongueTicks = DateTime.UtcNow.Ticks;
            }
        }

        private void TriggerHeadLaugh(int clickStreak)
        {
            if (_tempHidden) return;
            _forceSleepTest = false;
            ResetIdleActivity();
            _headLaughTicks = DateTime.UtcNow.Ticks;
            _headLaughDuration = clickStreak >= 4 ? 2.45 : 1.90;
            _headLaughIntensity = clickStreak >= 4 ? 1.40f : 1.12f;
            if (_tickTimer != null && _tickTimer.Interval != 16) _tickTimer.Interval = 16;
            RefreshEyeOverlay();
        }

        private void TriggerTemporaryHide(int seconds)
        {
            int sec = Math.Max(1, Math.Min(300, seconds));
            _tempHidden = true;
            _tempHideUntilTicks = DateTime.UtcNow.Ticks + TimeSpan.FromSeconds(sec).Ticks;
            _headLaughTicks = 0;
            _headLaughBlend = 0f;
            _headShakeTicks = 0;
            _headShakeBlend = 0f;
            _forceSleepTest = false;
            _eyeMouseDown = false;
            _isDraggingEye = false;
            _eyeHoldProgress = 0f;
            Collapse();
            if (_eyeOverlay != null && !_eyeOverlay.IsDisposed) _eyeOverlay.Hide();
            Hide();
            if (_tickTimer != null) _tickTimer.Interval = 200;
            SetTrayText(string.Format(L10n.T("EyeDock (مخفي لـ {0} ثانية)", "EyeDock (Hidden for {0}s)"), sec));
        }

        private void RestoreFromTemporaryHide()
        {
            if (!_tempHidden) return;
            _tempHidden = false;
            _tempHideUntilTicks = 0;
            if (_tickTimer != null) _tickTimer.Interval = 16;
            _eyeMasterAlpha = 1.0;
            ResetIdleActivity();
            if (!_autoPaused)
            {
                Show();
                if (_eyeOverlay != null && !_eyeOverlay.IsDisposed)
                {
                    _eyeOverlay.Show();
                    _eyeOverlay.TopMost = true;
                }
                TopMost = true;
                UpdateLayoutBounds();
                TriggerBlink();
                RefreshEyeOverlay();
            }
            UpdateStatusAndTrayText((int)Math.Round(_monitor.LastCpuPercent), _monitor.LastRamPercent);
        }

        private void ApplyDoubleClickHideSeconds(int seconds)
        {
            _eyeSettings.DoubleClickHideSeconds = Math.Max(1, Math.Min(300, seconds));
            _eyeSettings.DoubleClickHideEnabled = true;
            _eyeSettings.InitializedHideV73 = true;
            _store.SaveSettings(_eyeSettings);
            RefreshStudioHideControls();
            RefreshStudioTipLabel();
        }

        private void RefreshStudioHideControls()
        {
            if (_studioHideToggleBtn != null)
            {
                StyleTogglePill(_studioHideToggleBtn, _eyeSettings.DoubleClickHideEnabled, Color.FromArgb(168, 85, 247));
            }
            for (int i = 0; i < _studioHideSecBtns.Count; i++)
            {
                PillButton b = _studioHideSecBtns[i];
                int sv = (int)b.Tag;
                bool act = _eyeSettings.DoubleClickHideEnabled && _eyeSettings.DoubleClickHideSeconds == sv;
                b.FillColor = act ? Color.FromArgb(46, 28, 72) : ColPill;
                b.BorderColor = act ? Color.FromArgb(168, 85, 247) : ColBorder;
                b.TextColor = act ? Color.White : ColMuted;
                b.Invalidate();
            }
            if (_studioHideSecBadge != null)
            {
                _studioHideSecBadge.Text = string.Format(L10n.T("{0}ث", "{0}s"), _eyeSettings.DoubleClickHideSeconds);
                _studioHideSecBadge.ForeColor = _eyeSettings.DoubleClickHideEnabled ? Color.FromArgb(216, 180, 254) : ColMuted;
            }
        }

        private void TriggerHeadShake()
        {
            if (_tempHidden) return;
            _forceSleepTest = false;
            ResetIdleActivity();
            _headShakeTicks = DateTime.UtcNow.Ticks;
            if (_tickTimer != null && _tickTimer.Interval != 16) _tickTimer.Interval = 16;
            RefreshEyeOverlay();
        }

        private void TriggerSleepNow()
        {
            if (_tempHidden) return;
            _forceSleepTest = true;
            _forceSleepStartTicks = DateTime.UtcNow.Ticks;
            _headLaughTicks = 0;
            _headLaughBlend = 0f;
            _headShakeTicks = 0;
            _headShakeBlend = 0f;
            if (_tickTimer != null && _tickTimer.Interval != 16) _tickTimer.Interval = 16;
            RefreshEyeOverlay();
        }

        private void HandleDirectHeadSurfaceClick(bool allowTempHide)
        {
            if (_tempHidden) return;
            long now = DateTime.UtcNow.Ticks;
            double sinceLastMs = (now - _lastHeadClickTicks) / 10000.0;
            if (sinceLastMs <= 500.0) _headClickStreak++;
            else _headClickStreak = 1;
            _lastHeadClickTicks = now;

            if (_headClickStreak == 1)
            {
                if (_multiClickResolveTimer != null) _multiClickResolveTimer.Stop();
                TriggerHeadClickReaction();
            }
            else if (_headClickStreak == 2)
            {
                if (allowTempHide && _eyeSettings.DoubleClickHideEnabled && _multiClickResolveTimer != null)
                {
                    // Wait briefly so a 3rd click cleanly triggers Laugh instead of hiding!
                    _pendingHideAllowTemp = true;
                    _multiClickResolveTimer.Stop();
                    _multiClickResolveTimer.Start();
                }
                else
                {
                    TriggerHeadClickReaction();
                }
            }
            else
            {
                // 3+ clicks -> cancel any pending hide and trigger joyful Laugh!
                _pendingHideAllowTemp = false;
                if (_multiClickResolveTimer != null) _multiClickResolveTimer.Stop();
                if (IsHeadMode && _eyeSettings.HeadLaughEnabled)
                {
                    TriggerHeadLaugh(_headClickStreak);
                }
                else
                {
                    TriggerBlink();
                    TriggerHeadClickReaction();
                }
            }
        }

        private void OnMultiClickResolveTick(object sender, EventArgs e)
        {
            if (_multiClickResolveTimer != null) _multiClickResolveTimer.Stop();
            if (_pendingHideAllowTemp && _headClickStreak == 2 && !_isDraggingEye && !_eyeMouseDown && _eyeSettings.DoubleClickHideEnabled && !_autoPaused)
            {
                _pendingHideAllowTemp = false;
                _headClickStreak = 0;
                TriggerTemporaryHide(_eyeSettings.DoubleClickHideSeconds);
            }
            else
            {
                _pendingHideAllowTemp = false;
            }
        }

        private void OpenCustomFaceEditor(CustomFaceProfile editTarget)
        {
            _collapseTimer.Stop();
            Bitmap existingBmp = null;
            if (editTarget != null)
            {
                try
                {
                    string imgPath = _store.GetCustomFaceImagePath(editTarget.Id);
                    if (!string.IsNullOrEmpty(imgPath) && File.Exists(imgPath))
                    {
                        byte[] bytes = File.ReadAllBytes(imgPath);
                        using (MemoryStream ms = new MemoryStream(bytes))
                        using (Image tmp = Image.FromStream(ms))
                        {
                            existingBmp = new Bitmap(tmp);
                        }
                    }
                }
                catch { }
            }

            try
            {
                using (FaceEditorDialog dlg = new FaceEditorDialog(editTarget, existingBmp))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ResultProfile != null && dlg.ResultBitmap != null)
                    {
                        CustomFaceProfile saved = _store.UpsertCustomFace(dlg.ResultProfile, dlg.ResultBitmap);
                        try { dlg.ResultBitmap.Dispose(); } catch { }
                        if (saved != null)
                        {
                            RebuildStudioHeadsGrid();
                            RebuildStudioFacesList();
                            ApplyCustomFace("custom:" + saved.Id);
                            ShowFlashStatus(string.Format(L10n.T("👤 تم حفظ الوجه «{0}» وتفعيله! ✓", "👤 Face \"{0}\" saved & active! ✓"), saved.Name), ColSuccess);
                        }
                    }
                }
            }
            finally
            {
                if (existingBmp != null) existingBmp.Dispose();
            }
        }

        private void DeleteActiveCustomFace()
        {
            if (!HeadRenderer.IsCustomKey(_eyeSettings.HeadShape))
            {
                MessageBox.Show(
                    this,
                    L10n.T("اختر وجهاً من القائمة أولاً لحذفه.", "Select a face from the list first to delete it."),
                    "EyeDock",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            CustomFaceProfile cp = _store.GetCustomFaceById(_eyeSettings.HeadShape);
            string nm = cp != null ? cp.Name : "";
            _collapseTimer.Stop();
            DialogResult res = MessageBox.Show(
                this,
                string.Format(L10n.T("هل تريد حذف الوجه الشخصي «{0}» نهائياً؟", "Delete custom face \"{0}\" permanently?"), nm),
                "EyeDock",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            _store.DeleteCustomFace(_eyeSettings.HeadShape);
            List<CustomFaceProfile> rem = _store.GetCustomFaces();
            RebuildStudioHeadsGrid();
            RebuildStudioFacesList();
            if (rem.Count > 0)
            {
                ApplyCustomFace("custom:" + rem[0].Id);
            }
            else
            {
                _eyeSettings.HeadShape = "fox";
                _store.SaveSettings(_eyeSettings);
                RefreshStudioModeVisibility();
                RefreshEyeOverlay();
            }
            ShowFlashStatus(L10n.T("🗑 تم حذف الوجه الشخصي", "🗑 Custom face deleted"), ColMuted);
        }

        private void ApplyHeadSleepSeconds(int sec)
        {
            _eyeSettings.HeadSleepSeconds = Math.Max(5, Math.Min(300, sec));
            _eyeSettings.HeadSleepEnabled = true;
            _eyeSettings.InitializedHeadControlsV72 = true;
            _store.SaveSettings(_eyeSettings);
            RefreshStudioHeadControls();
            RefreshStudioTipLabel();
        }

        private void RebuildStudioHeadsGrid()
        {
            if (_studioHeadsGrid == null) return;
            _studioHeadsGrid.SuspendLayout();
            _studioHeadsGrid.Controls.Clear();
            _studioHeadBtns.Clear();

            Font hBtnFont = new Font("Segoe UI", 7.1f, FontStyle.Bold);
            for (int hi = 0; hi < HeadRenderer.Heads.Length; hi++)
            {
                HeadMeta hm = HeadRenderer.Heads[hi];
                string hKey = hm.Key;
                string hLbl = hm.DisplayLabel;
                PillButton hb = new PillButton();
                hb.Text = hLbl;
                hb.Font = hBtnFont;
                int hbw = Math.Max(54, TextRenderer.MeasureText(hLbl, hBtnFont).Width + 10);
                hb.Size = new Size(hbw, 22);
                hb.Margin = new Padding(3, 2, 0, 2);
                hb.CornerRadius = 8;
                hb.Tag = hKey;
                hb.Click += delegate { ApplyHeadShape(hKey); };
                _studioHeadBtns.Add(hb);
                _studioHeadsGrid.Controls.Add(hb);
            }
            _studioHeadsGrid.ResumeLayout();

            AttachHoverRecursive(_studioHeadsGrid);
            RefreshStudioHeadSelection();
        }

        private void RebuildStudioFacesList()
        {
            if (_studioFacesList == null) return;
            _studioFacesList.SuspendLayout();
            _studioFacesList.Controls.Clear();

            List<CustomFaceProfile> customFaces = _store.GetCustomFaces();
            Font fBtnFont = new Font("Segoe UI", 8.2f, FontStyle.Bold);

            for (int ci = 0; ci < customFaces.Count; ci++)
            {
                CustomFaceProfile cf = customFaces[ci];
                string cKey = "custom:" + cf.Id;
                string cLbl = "👤 " + (string.IsNullOrEmpty(cf.Name) ? L10n.T("وجهي", "My Face") : cf.Name);
                PillButton cb = new PillButton();
                cb.Text = cLbl;
                cb.Font = fBtnFont;
                int cbw = Math.Max(88, TextRenderer.MeasureText(cLbl, fBtnFont).Width + 18);
                cb.Size = new Size(cbw, 30);
                cb.Margin = new Padding(4, 3, 0, 3);
                cb.CornerRadius = 10;
                cb.Tag = cKey;
                cb.Click += delegate { ApplyCustomFace(cKey); };
                _studioFacesList.Controls.Add(cb);
            }
            _studioFacesList.ResumeLayout();

            if (_studioFacesEmptyLbl != null)
            {
                _studioFacesEmptyLbl.Visible = (customFaces.Count == 0);
            }

            // Update Faces tab counter
            for (int mi = 0; mi < _studioModeBtns.Count; mi++)
            {
                if (string.Equals(_studioModeBtns[mi].Tag as string, "faces", StringComparison.OrdinalIgnoreCase))
                {
                    _studioModeBtns[mi].Text = string.Format(L10n.T("👤 الوجوه ({0})", "👤 Faces ({0})"), customFaces.Count);
                    _studioModeBtns[mi].Invalidate();
                }
            }
            AttachHoverRecursive(_studioFacesList);
            RefreshStudioHeadSelection();
        }

        private void RefreshStudioHeadControls()
        {
            bool isCustom = HeadRenderer.IsCustomKey(_eyeSettings.HeadShape);
            if (_studioEditFaceBtn != null)
            {
                _studioEditFaceBtn.Enabled = isCustom;
                _studioEditFaceBtn.BorderColor = isCustom ? ColCyan : ColBorder;
                _studioEditFaceBtn.TextColor = isCustom ? Color.White : ColMuted;
                _studioEditFaceBtn.Invalidate();
            }
            if (_studioDelFaceBtn != null)
            {
                _studioDelFaceBtn.Enabled = isCustom;
                _studioDelFaceBtn.BorderColor = isCustom ? Color.FromArgb(180, ColDanger.R, ColDanger.G, ColDanger.B) : ColBorder;
                _studioDelFaceBtn.TextColor = isCustom ? Color.FromArgb(255, 170, 165) : ColMuted;
                _studioDelFaceBtn.Invalidate();
            }
            if (_studioHeadEyesBtn != null) StyleTogglePill(_studioHeadEyesBtn, _eyeSettings.HeadEyesEnabled, ColAccent);
            if (_studioHeadSleepBtn != null) StyleTogglePill(_studioHeadSleepBtn, _eyeSettings.HeadSleepEnabled, Color.FromArgb(148, 163, 255));
            if (_studioHeadMotionBtn != null) StyleTogglePill(_studioHeadMotionBtn, _eyeSettings.HeadMotionEnabled, Color.FromArgb(245, 158, 11));
            if (_studioHeadLaughBtn != null) StyleTogglePill(_studioHeadLaughBtn, _eyeSettings.HeadLaughEnabled, ColSuccess);
        }

        private void RefreshStudioTipLabel()
        {
            if (_studioTipLabel == null) return;
            if (IsFacesTab)
            {
                string sleepTxt = _eyeSettings.HeadSleepEnabled
                    ? string.Format(L10n.T("ينام بعد {0}ث", "Sleeps {0}s"), _eyeSettings.HeadSleepSeconds)
                    : L10n.T("النوم متوقف", "Sleep Off");
                string hideTxt = _eyeSettings.DoubleClickHideEnabled
                    ? string.Format(L10n.T("ضغطتين: إخفاء {0}ث", "2x: hide {0}s"), _eyeSettings.DoubleClickHideSeconds)
                    : L10n.T("الإخفاء متوقف", "2x hide off");
                _studioTipLabel.Text = string.Format(
                    L10n.T("👤 {0}  •  3+ ضغطات للضحك 😂  •  {1}",
                           "👤 {0}  •  3+ clicks to laugh 😂  •  {1}"),
                    hideTxt, sleepTxt);
                _studioTipLabel.ForeColor = ColCyan;
            }
            else if (IsHeadsTab)
            {
                HeadMeta hm = HeadRenderer.GetMeta(_eyeSettings.HeadShape);
                string sleepTxt = _eyeSettings.HeadSleepEnabled
                    ? string.Format(L10n.T("ينام بعد {0}ث", "Sleeps {0}s"), _eyeSettings.HeadSleepSeconds)
                    : L10n.T("النوم متوقف", "Sleep Off");
                string hideTxt = _eyeSettings.DoubleClickHideEnabled
                    ? string.Format(L10n.T("ضغطتين: إخفاء {0}ث", "2x: hide {0}s"), _eyeSettings.DoubleClickHideSeconds)
                    : L10n.T("الإخفاء متوقف", "2x hide off");
                _studioTipLabel.Text = string.Format(
                    L10n.T("✨ {0}: {1}  •  {2}  •  3+ للضحك 😂  •  {3}", "✨ {0}: {1}  •  {2}  •  3+ laugh 😂  •  {3}"),
                    hm.DisplayLabel, hm.DisplayPattern, hideTxt, sleepTxt);
                _studioTipLabel.ForeColor = Color.FromArgb(250, 204, 21);
            }
            else
            {
                string hideTxt = _eyeSettings.DoubleClickHideEnabled
                    ? string.Format(L10n.T("ضغطتين: إخفاء {0}ث", "2x click: hide {0}s"), _eyeSettings.DoubleClickHideSeconds)
                    : L10n.T("الإخفاء متوقف", "2x hide off");
                _studioTipLabel.Text = string.Format(
                    L10n.T("اختر عيناً أو عينين  •  {0}  •  حد CPU (10%–95%)  •  Ctrl + العجلة لحجم الشكل",
                           "Single or Paired eyes  •  {0}  •  CPU limit (10%–95%)  •  Ctrl+Wheel to resize"),
                    hideTxt);
                _studioTipLabel.ForeColor = ColMuted;
            }
        }

        private void ApplyAvatarMode(string mode)
        {
            string next;
            if (string.Equals(mode, "faces", StringComparison.OrdinalIgnoreCase)) next = "faces";
            else if (string.Equals(mode, "heads", StringComparison.OrdinalIgnoreCase)) next = "heads";
            else next = "eyes";

            Rectangle oldRect = GetEyeScreenRect();
            int oldCenterX = oldRect.X + oldRect.Width / 2;

            _eyeSettings.AvatarMode = next;
            _eyeSettings.InitializedHeadsV70 = true;

            if (next == "faces" && !HeadRenderer.IsCustomKey(_eyeSettings.HeadShape))
            {
                List<CustomFaceProfile> cf = _store.GetCustomFaces();
                if (cf.Count > 0) _eyeSettings.HeadShape = "custom:" + cf[0].Id;
            }
            else if (next == "heads" && HeadRenderer.IsCustomKey(_eyeSettings.HeadShape))
            {
                _eyeSettings.HeadShape = "fox";
            }

            if (_eyeSettings.HasCustomPos && !(_eyeSettings.CustomX == -1 && _eyeSettings.CustomY == -1))
            {
                int newW = CurrentEyeW;
                Rectangle scr = Screen.FromPoint(new Point(oldCenterX, oldRect.Y + oldRect.Height / 2)).Bounds;
                _eyeSettings.CustomX = Math.Max(scr.Left + 2, Math.Min(scr.Right - newW - 2, oldCenterX - newW / 2));
            }

            _store.SaveSettings(_eyeSettings);
            RefreshStudioModeVisibility();
            TriggerHeadClickReaction();
            UpdateLayoutBounds();
            RefreshEyeOverlay();
        }

        private void ApplyCustomFace(string customKey)
        {
            _eyeSettings.HeadShape = customKey;
            _eyeSettings.AvatarMode = "faces";
            _eyeSettings.InitializedHeadsV70 = true;
            _store.SaveSettings(_eyeSettings);
            RefreshStudioModeVisibility();
            RefreshStudioHeadSelection();
            TriggerHeadClickReaction();
            UpdateLayoutBounds();
            RefreshEyeOverlay();
        }

        private void ApplyHeadShape(string headKey)
        {
            _eyeSettings.HeadShape = headKey;
            _eyeSettings.AvatarMode = HeadRenderer.IsCustomKey(headKey) ? "faces" : "heads";
            _eyeSettings.InitializedHeadsV70 = true;
            _store.SaveSettings(_eyeSettings);
            RefreshStudioModeVisibility();
            RefreshStudioHeadSelection();
            TriggerHeadClickReaction();
            UpdateLayoutBounds();
            RefreshEyeOverlay();
        }

        private void RefreshStudioModeVisibility()
        {
            bool faces = IsFacesTab;
            bool heads = IsHeadsTab;
            bool eyes = !faces && !heads;

            for (int mi = 0; mi < _studioModeBtns.Count; mi++)
            {
                PillButton b = _studioModeBtns[mi];
                string tag = (b.Tag as string) ?? "";
                bool act = string.Equals(tag, _eyeSettings.AvatarMode, StringComparison.OrdinalIgnoreCase);
                Color activeFill = tag == "faces" ? Color.FromArgb(18, 56, 72) : (tag == "heads" ? Color.FromArgb(52, 40, 18) : Color.FromArgb(24, 48, 82));
                Color activeBorder = tag == "faces" ? ColCyan : (tag == "heads" ? Color.FromArgb(245, 158, 11) : ColAccent);
                b.FillColor = act ? activeFill : ColPill;
                b.BorderColor = act ? activeBorder : ColBorder;
                b.TextColor = act ? Color.White : ColMuted;
                b.Invalidate();
            }
            if (_studioShapesRow != null) _studioShapesRow.Visible = eyes;
            if (_studioColorsRow != null) _studioColorsRow.Visible = eyes;
            if (_studioHeadsGrid != null) _studioHeadsGrid.Visible = heads;
            if (_studioFacesPanel != null) _studioFacesPanel.Visible = faces;
            if (_studioHeadControlsRow != null) _studioHeadControlsRow.Visible = (heads || faces);
            if (_studioMacroPreview != null)
            {
                _studioMacroPreview.Size = new Size(144, 128);
                _studioMacroPreview.Invalidate();
            }
            RefreshStudioHeadSelection();
            RefreshStudioHeadControls();
            RefreshStudioTipLabel();
        }

        private void RefreshStudioHeadSelection()
        {
            for (int i = 0; i < _studioHeadBtns.Count; i++)
            {
                PillButton b = _studioHeadBtns[i];
                string tagKey = b.Tag as string;
                bool act = string.Equals(tagKey, _eyeSettings.HeadShape, StringComparison.OrdinalIgnoreCase);
                b.FillColor = act ? Color.FromArgb(58, 42, 16) : ColPill;
                b.BorderColor = act ? Color.FromArgb(245, 158, 11) : ColBorder;
                b.TextColor = act ? Color.White : ColMuted;
                b.Invalidate();
            }
            if (_studioFacesList != null)
            {
                for (int i = 0; i < _studioFacesList.Controls.Count; i++)
                {
                    PillButton b = _studioFacesList.Controls[i] as PillButton;
                    if (b == null) continue;
                    string tagKey = b.Tag as string;
                    bool act = string.Equals(tagKey, _eyeSettings.HeadShape, StringComparison.OrdinalIgnoreCase);
                    b.FillColor = act ? Color.FromArgb(20, 68, 84) : Color.FromArgb(22, 34, 44);
                    b.BorderColor = act ? ColCyan : Color.FromArgb(80, ColCyan.R, ColCyan.G, ColCyan.B);
                    b.TextColor = act ? Color.White : Color.FromArgb(195, 240, 255);
                    b.Invalidate();
                }
            }
            RefreshStudioHeadControls();
            RefreshStudioTipLabel();
        }

        private void ApplyEyeCount(int count)
        {
            int next = count == 2 ? 2 : 1;
            if (_eyeSettings.EyeCount == next) return;

            Rectangle oldRect = GetEyeScreenRect();
            int oldCenterX = oldRect.X + oldRect.Width / 2;
            _eyeSettings.EyeCount = next;
            _eyeSettings.InitializedPairV62 = true;

            if (_eyeSettings.HasCustomPos && !(_eyeSettings.CustomX == -1 && _eyeSettings.CustomY == -1))
            {
                int newW = CurrentEyeW;
                Rectangle scr = Screen.FromPoint(new Point(oldCenterX, oldRect.Y + oldRect.Height / 2)).Bounds;
                _eyeSettings.CustomX = Math.Max(scr.Left + 2, Math.Min(scr.Right - newW - 2, oldCenterX - newW / 2));
            }

            _store.SaveSettings(_eyeSettings);
            RefreshStudioPairButtons();
            TriggerBlink();
            UpdateLayoutBounds();
            RefreshEyeOverlay();
        }

        private void RefreshStudioPairButtons()
        {
            for (int pi = 0; pi < _studioPairBtns.Count; pi++)
            {
                PillButton b = _studioPairBtns[pi];
                int cnt = (int)b.Tag;
                bool act = _eyeSettings.EyeCount == cnt;
                b.FillColor = act ? Color.FromArgb(46, 32, 76) : ColPill;
                b.BorderColor = act ? Color.FromArgb(191, 90, 242) : ColBorder;
                b.TextColor = act ? Color.White : ColMuted;
                b.Invalidate();
            }
        }

        private void ApplyEyeScale(float newScale)
        {
            float clamped = Math.Max(0.38f, Math.Min(1.55f, newScale));
            _eyeSettings.EyeScale = (float)Math.Round(clamped, 2);
            _store.SaveSettings(_eyeSettings);
            RefreshStudioSizeButtons();
            UpdateLayoutBounds();
            RefreshEyeOverlay();
        }

        private void RefreshStudioSizeButtons()
        {
            for (int si = 0; si < _studioSizeBtns.Count; si++)
            {
                PillButton b = _studioSizeBtns[si];
                float sv = (float)b.Tag;
                bool act = Math.Abs(_eyeSettings.EyeScale - sv) < 0.05f;
                b.FillColor = act ? Color.FromArgb(30, 58, 92) : ColPill;
                b.BorderColor = act ? ColAccent : ColBorder;
                b.TextColor = act ? Color.White : ColMuted;
                b.Invalidate();
            }
        }

        private void SetTrayText(string text)
        {
            if (_trayIcon == null) return;
            string safe = text ?? "";
            if (safe.Length > 63) safe = safe.Substring(0, 63);
            _trayIcon.Text = safe;
        }

        private void SyncMonitorSettings()
        {
            _monitor.CpuGuardEnabled = _eyeSettings.CpuGuardEnabled;
            _monitor.PauseThreshold = (double)_eyeSettings.CpuPauseThreshold;
        }

        private void ApplyCpuThreshold(int percent)
        {
            if (percent <= 0)
            {
                _eyeSettings.CpuGuardEnabled = false;
            }
            else
            {
                _eyeSettings.CpuGuardEnabled = true;
                int clamped = Math.Max(10, Math.Min(95, percent));
                _eyeSettings.CpuPauseThreshold = clamped;
            }
            _eyeSettings.InitializedCpuV61 = true;
            _store.SaveSettings(_eyeSettings);
            SyncMonitorSettings();
            RefreshStudioCpuButtons();
            ApplyGuardEvaluation(_monitor.ReevaluateImmediate());
        }

        private void AdjustCpuThreshold(int delta)
        {
            if (!_eyeSettings.CpuGuardEnabled)
            {
                ApplyCpuThreshold(_eyeSettings.CpuPauseThreshold);
            }
            else
            {
                ApplyCpuThreshold(_eyeSettings.CpuPauseThreshold + delta);
            }
        }

        private void RefreshStudioCpuButtons()
        {
            for (int ci = 0; ci < _studioCpuBtns.Count; ci++)
            {
                PillButton b = _studioCpuBtns[ci];
                int tv = (int)b.Tag;
                bool act = (tv == 0 && !_eyeSettings.CpuGuardEnabled) ||
                           (tv > 0 && _eyeSettings.CpuGuardEnabled && _eyeSettings.CpuPauseThreshold == tv);
                b.FillColor = act
                    ? (tv == 0 ? Color.FromArgb(62, 46, 22) : Color.FromArgb(20, 56, 68))
                    : ColPill;
                b.BorderColor = act
                    ? (tv == 0 ? Color.FromArgb(245, 158, 11) : ColCyan)
                    : ColBorder;
                b.TextColor = act ? Color.White : ColMuted;
                b.Invalidate();
            }
            if (_studioCpuBadge != null)
            {
                if (_eyeSettings.CpuGuardEnabled)
                {
                    _studioCpuBadge.Text = string.Format("{0}%", _eyeSettings.CpuPauseThreshold);
                    _studioCpuBadge.ForeColor = ColCyan;
                }
                else
                {
                    _studioCpuBadge.Text = L10n.T("معطّل", "Off");
                    _studioCpuBadge.ForeColor = Color.FromArgb(245, 158, 11);
                }
            }
        }

        private void UpdateStatusAndTrayText(int cpu, int ram)
        {
            if (_autoPaused)
            {
                if (_monitor.LastPauseWasGame)
                {
                    SetTrayText(L10n.T("EyeDock v8.2 (متوقف: وضع اللعب)", "EyeDock v8.2 (Paused: Game Mode)"));
                }
                else if (_monitor.LastPauseWasCpu)
                {
                    SetTrayText(string.Format(L10n.T("EyeDock v8.2 (متوقف: CPU {0}% ≥ {1}%)", "EyeDock v8.2 (Paused: CPU {0}% ≥ {1}%)"), cpu, _eyeSettings.CpuPauseThreshold));
                }
                else
                {
                    SetTrayText(L10n.T("EyeDock v8.2 (متوقف مؤقتاً)", "EyeDock v8.2 (Paused)"));
                }
            }
            else
            {
                SetTrayText(string.Format("EyeDock v8.2 ({0}) • CPU {1}%", _activeHotkeyLabel, cpu));
                if (!_store.IsScanning && _statusLabel != null)
                {
                    if (_eyeSettings.CpuGuardEnabled)
                    {
                        _statusLabel.Text = string.Format(L10n.T("جاهز • CPU {0}% / حد {1}% • RAM {2}%", "Ready • CPU {0}% / Max {1}% • RAM {2}%"), cpu, _eyeSettings.CpuPauseThreshold, ram);
                    }
                    else
                    {
                        _statusLabel.Text = string.Format(L10n.T("جاهز • CPU {0}% (حر) • RAM {1}%", "Ready • CPU {0}% (Free) • RAM {1}%"), cpu, ram);
                    }
                    _statusLabel.ForeColor = ColMuted;
                }
            }
        }

        private void SwitchLanguage(string lang)
        {
            string target = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ar";
            if (string.Equals(_eyeSettings.Language, target, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(L10n.CurrentLang, target, StringComparison.OrdinalIgnoreCase))
                return;

            _eyeSettings.Language = target;
            _eyeSettings.InitializedLangV63 = true;
            _store.SaveSettings(_eyeSettings);
            L10n.SetLanguage(target);

            ReopenStudioAfterRestart = _customizeOpen;
            ReopenCategoryAfterRestart = _activeCategory;
            RestartForLanguage = true;
            Close();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // WS_EX_TOOLWINDOW hides floating dock cleanly from Windows Alt+Tab switcher
                cp.ExStyle |= 0x00000080;
                return cp;
            }
        }

        public EyeDockForm() : this(false, null) { }

        public EyeDockForm(bool reopenStudio, string reopenCategory)
        {
            _reopenStudioOnStart = reopenStudio;
            _reopenCategoryOnStart = reopenCategory;
            _store = new FileIndexStore();
            _vault = new VaultStore(_store.DataDir);
            ThumbnailProvider.VaultThumbResolver = ResolveVaultCardThumbnail;
            HeadRenderer.RegisterCustomFaceProvider(
                delegate(string key) { return _store.GetCustomFaceById(key); },
                delegate(string key) { return _store.GetCustomFaceImagePath(key); });
            _monitor = new SystemMonitor();
            _eyeSettings = _store.LoadSettings();
            if (HeadRenderer.IsCustomKey(_eyeSettings.HeadShape) && _store.GetCustomFaceById(_eyeSettings.HeadShape) == null)
            {
                _eyeSettings.HeadShape = "fox";
            }
            L10n.SetLanguage(_eyeSettings.Language);
            SyncMonitorSettings();

            Text = "EyeDock v8.2";
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = ColTransparent;
            TransparencyKey = ColTransparent;
            DoubleBuffered = true;
            KeyPreview = true;
            AllowDrop = true;

            BuildEyeOverlay();
            BuildUi();
            BuildMenusAndTray();
            AttachDropRecursive(this);
            AttachDropRecursive(_eyeOverlay);

            _collapseTimer = new System.Windows.Forms.Timer();
            _collapseTimer.Interval = 440;
            _collapseTimer.Tick += OnCollapseTimerTick;

            _guardTimer = new System.Windows.Forms.Timer();
            _guardTimer.Interval = 3500;
            _guardTimer.Tick += OnGuardTimerTick;
            _guardTimer.Start();

            _tickTimer = new System.Windows.Forms.Timer();
            _tickTimer.Interval = 16;
            _tickTimer.Tick += OnFrameTick;
            _tickTimer.Start();

            _clipDebounceTimer = new System.Windows.Forms.Timer();
            _clipDebounceTimer.Interval = 110;
            _clipDebounceTimer.Tick += OnClipboardDebounceTick;

            _eyeCareTimer = new System.Windows.Forms.Timer();
            _eyeCareTimer.Interval = 1000;
            _eyeCareTimer.Tick += OnEyeCareSecondTick;
            _eyeCareTimer.Start();

            try { SystemEvents.SessionSwitch += OnWindowsSessionSwitch; } catch { }

            _multiClickResolveTimer = new System.Windows.Forms.Timer();
            _multiClickResolveTimer.Interval = 400;
            _multiClickResolveTimer.Tick += OnMultiClickResolveTick;

            UpdateLayoutBounds();

            // Start real-time FileSystemWatchers on Downloads, Desktop, Pictures, Documents
            _store.StartRealtimeWatchers(delegate
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed) return;
                        UpdateCounts();
                        if (_expanded && !string.IsNullOrEmpty(_activeCategory)) RenderList();
                    });
                }
                catch { }
            });

            bool needsScan = !_store.HasAnyItems() ||
                             _store.IndexVersion < FileIndexStore.CurrentIndexVersion ||
                             (DateTime.UtcNow - new DateTime(_store.LastScanUtcTicks, DateTimeKind.Utc)).TotalHours > 24.0;
            if (needsScan)
            {
                TriggerScan();
            }
            else
            {
                UpdateCounts();
                RebuildFilterChips();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                bool ok = NativeMethods.RegisterHotKey(Handle, HotkeyIdPrimary, NativeMethods.MOD_ALT, NativeMethods.VK_SPACE);
                if (!ok)
                {
                    if (NativeMethods.RegisterHotKey(Handle, HotkeyIdFallback, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT, NativeMethods.VK_SPACE))
                    {
                        _activeHotkeyLabel = "Ctrl+Shift+Space";
                    }
                }
                else
                {
                    // Also register Ctrl+Shift+Space as secondary convenience shortcut
                    NativeMethods.RegisterHotKey(Handle, HotkeyIdFallback, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT, NativeMethods.VK_SPACE);
                }
            }
            catch { }

            try { NativeMethods.AddClipboardFormatListener(Handle); } catch { }
            SetTrayText(string.Format(L10n.T("EyeDock v8.2 ({0} للبحث السريع)", "EyeDock v8.2 ({0} quick search)"), _activeHotkeyLabel));

            // Safely reopen Studio or active category AFTER window handle exists (fixes BeginInvoke crash on language switch!)
            if (!_didReopenOnStart && (_reopenStudioOnStart || !string.IsNullOrEmpty(_reopenCategoryOnStart)))
            {
                _didReopenOnStart = true;
                if (_reopenStudioOnStart)
                {
                    BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) OpenCustomizePanel(); });
                }
                else
                {
                    string catCopy = _reopenCategoryOnStart;
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed) { ExpandBar(); ShowCategory(catCopy); }
                    });
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HotkeyIdPrimary || id == HotkeyIdFallback)
                {
                if (!_autoPaused)
                {
                    if (_tempHidden) RestoreFromTemporaryHide();
                    _eyeMasterAlpha = 1.0;
                    Opacity = 1.0;
                    Show();
                    if (_eyeOverlay != null && !_eyeOverlay.Visible) _eyeOverlay.Show();
                    TopMost = true;
                    string targetCat = string.IsNullOrEmpty(_activeCategory) ? "apps" : _activeCategory;
                    ShowCategory(targetCat);
                    Activate();
                    _searchBox.Focus();
                    _searchBox.SelectAll();
                }
                    return;
                }
            }
            else if (m.Msg == NativeMethods.WM_CLIPBOARDUPDATE)
            {
                if (_eyeSettings.ClipboardEnabled && DateTime.UtcNow.Ticks >= _suppressClipboardUntilTicks)
                {
                    _clipDebounceTimer.Stop();
                    _clipDebounceTimer.Start();
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void OnClipboardDebounceTick(object sender, EventArgs e)
        {
            _clipDebounceTimer.Stop();
            if (!_eyeSettings.ClipboardEnabled || DateTime.UtcNow.Ticks < _suppressClipboardUntilTicks) return;

            bool captured = false;
            try
            {
                if (Clipboard.ContainsFileDropList())
                {
                    StringCollection files = Clipboard.GetFileDropList();
                    captured = _store.CaptureClipboardFiles(files);
                }
                else if (Clipboard.ContainsText())
                {
                    string txt = Clipboard.GetText();
                    captured = _store.CaptureClipboardText(txt);
                }
            }
            catch { }

            if (captured)
            {
                UpdateCounts();
                if (_expanded && (_activeCategory == "clipboard" || _searchAllCategories))
                {
                    RenderList();
                }
            }
        }

        // -- Spotlight Keyboard Workflow --

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            ResetIdleActivity();
            if (_expanded)
            {
                if (_vaultLockOverlay != null && _vaultLockOverlay.Visible)
                {
                    if (keyData == Keys.Escape)
                    {
                        Collapse();
                        return true;
                    }
                    if (keyData == Keys.Enter)
                    {
                        SubmitVaultPasswordAction();
                        return true;
                    }
                    return base.ProcessCmdKey(ref msg, keyData);
                }

                if (_noteEditorOverlay != null && _noteEditorOverlay.Visible)
                {
                    if (keyData == Keys.Escape)
                    {
                        CloseNoteEditor();
                        return true;
                    }
                    if (keyData == (Keys.Control | Keys.S))
                    {
                        SaveNoteFromEditor();
                        return true;
                    }
                    return base.ProcessCmdKey(ref msg, keyData);
                }

                if (keyData == Keys.Escape)
                {
                    if (_previewOverlay != null && _previewOverlay.Visible)
                    {
                        CloseQuickLook();
                        return true;
                    }
                    if (_searchBox.Text.Length > 0)
                    {
                        _searchBox.Text = "";
                        return true;
                    }
                    Collapse();
                    return true;
                }

                if (!_customizeOpen && !string.IsNullOrEmpty(_activeCategory))
                {
                    if (keyData == Keys.Down)
                    {
                        if (_previewOverlay.Visible) CloseQuickLook();
                        _cardList.SelectRelative(1);
                        return true;
                    }
                    if (keyData == Keys.Up)
                    {
                        if (_previewOverlay.Visible) CloseQuickLook();
                        _cardList.SelectRelative(-1);
                        return true;
                    }
                    if (keyData == Keys.Enter || keyData == (Keys.Control | Keys.Enter))
                    {
                        IndexedItem sel = _previewOverlay.Visible ? _previewItem : _cardList.GetSelectedOrFirstItem();
                        if (sel != null)
                        {
                            if ((keyData & Keys.Control) != 0) RevealInExplorer(sel.Path);
                            else ActivateCardItem(sel);
                        }
                        return true;
                    }
                    if (keyData == Keys.F3 || keyData == (Keys.Alt | Keys.P))
                    {
                        if (_previewOverlay.Visible) CloseQuickLook();
                        else
                        {
                            IndexedItem sel = _cardList.GetSelectedOrFirstItem();
                            if (sel != null) OpenQuickLook(sel);
                        }
                        return true;
                    }
                    if (keyData == (Keys.Control | Keys.P))
                    {
                        IndexedItem sel = _previewOverlay.Visible ? _previewItem : _cardList.GetSelectedOrFirstItem();
                        if (sel != null && !string.IsNullOrEmpty(sel.Path))
                        {
                            bool nowPin = _store.TogglePin(sel.Path);
                            ShowFlashStatus(nowPin ? L10n.T("📌 تم التثبيت في الأعلى ✓", "📌 Pinned to top ✓") : L10n.T("تم إلغاء التثبيت", "Unpinned"), ColSuccess);
                            RenderList();
                        }
                        return true;
                    }
                    if (keyData == (Keys.Control | Keys.Shift | Keys.C))
                    {
                        IndexedItem sel = _previewOverlay.Visible ? _previewItem : _cardList.GetSelectedOrFirstItem();
                        if (sel != null) CopyItemDirectlyToClipboard(sel);
                        return true;
                    }
                    if (keyData == (Keys.Control | Keys.D))
                    {
                        IndexedItem sel = _previewOverlay.Visible ? _previewItem : _cardList.GetSelectedOrFirstItem();
                        if (sel != null && sel.ActionKind == CardActionKind.NormalFile && (File.Exists(sel.Path) || Directory.Exists(sel.Path)))
                        {
                            _store.AddPathsToShelf(new string[] { sel.Path });
                            UpdateCounts();
                            ShowFlashStatus(L10n.T("🧲 تمت الإضافة إلى الرف السريع ✓", "🧲 Added to Drop Shelf ✓"), ColCyan);
                        }
                        return true;
                    }
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // -- Magnetic Drag & Drop onto Eye or Dock --

        private void AttachDropRecursive(Control ctrl)
        {
            ctrl.AllowDrop = true;
            ctrl.DragEnter += OnAnyDragEnter;
            ctrl.DragOver += OnAnyDragOver;
            ctrl.DragLeave += OnAnyDragLeave;
            ctrl.DragDrop += OnAnyDragDrop;
            for (int i = 0; i < ctrl.Controls.Count; i++)
            {
                AttachDropRecursive(ctrl.Controls[i]);
            }
        }

        private bool IsPointOverVaultTab(Point screenPt)
        {
            SmoothPanel vBox;
            if (!_catBoxes.TryGetValue("vault", out vBox) || vBox == null || !vBox.Visible) return false;
            try
            {
                Rectangle sr = vBox.RectangleToScreen(new Rectangle(0, 0, vBox.Width, vBox.Height));
                sr.Inflate(4, 4);
                return sr.Contains(screenPt);
            }
            catch { return false; }
        }

        private void OnAnyDragEnter(object sender, DragEventArgs e)
        {
            Point screenPt = new Point(e.X, e.Y);
            bool overVaultTab = IsPointOverVaultTab(screenPt);
            if (_isDraggingOutCard && !overVaultTab) return;

            bool hasFiles = e.Data.GetDataPresent(DataFormats.FileDrop);
            if (hasFiles ||
                e.Data.GetDataPresent(DataFormats.UnicodeText) ||
                e.Data.GetDataPresent(DataFormats.Text))
            {
                _isDropHovering = true;
                _collapseTimer.Stop();
                _eyeMasterAlpha = 1.0;
                Opacity = 1.0;

                if (overVaultTab && hasFiles)
                {
                    if (!_expanded || _activeCategory != "vault")
                    {
                        ExpandBar();
                        ShowCategory("vault");
                    }
                    e.Effect = DragDropEffects.Move;
                    ShowFlashStatus(
                        _vault.IsUnlocked
                            ? L10n.T("🔐 أفلت لنقل وتشفير الملفات داخل الخزنة (نقل وليس نسخ)!", "🔐 Drop to MOVE & encrypt into Vault!")
                            : L10n.T("🔐 أفلت هنا ثم افتح الخزنة لنقل الملفات إليها!", "🔐 Drop here, then unlock Vault to complete move!"),
                        Color.FromArgb(16, 185, 129));
                }
                else if (_activeCategory == "vault" && hasFiles && _expanded && !_customizeOpen)
                {
                    e.Effect = DragDropEffects.Move;
                    ShowFlashStatus(
                        _vault.IsUnlocked
                            ? L10n.T("🔐 أفلت لنقل وتشفير الملفات داخل الخزنة (نقل وليس نسخ)!", "🔐 Drop to MOVE & encrypt into Vault!")
                            : L10n.T("🔐 أفلت هنا ثم افتح الخزنة لنقل الملفات إليها!", "🔐 Drop here, then unlock Vault to complete move!"),
                        Color.FromArgb(16, 185, 129));
                }
                else
                {
                    e.Effect = DragDropEffects.Copy;
                    if (!_expanded || _activeCategory != "shelf")
                    {
                        ExpandBar();
                        ShowCategory("shelf");
                    }
                    ShowFlashStatus(L10n.T("🧲 أفلت الملفات هنا لحفظها في الرف السريع!", "🧲 Drop files here to keep them on the Shelf!"), ColCyan);
                }
                RefreshEyeOverlay();
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void OnAnyDragOver(object sender, DragEventArgs e)
        {
            Point screenPt = new Point(e.X, e.Y);
            bool overVaultTab = IsPointOverVaultTab(screenPt);
            if (_isDraggingOutCard && !overVaultTab) return;

            bool hasFiles = e.Data.GetDataPresent(DataFormats.FileDrop);
            if (hasFiles ||
                e.Data.GetDataPresent(DataFormats.UnicodeText) ||
                e.Data.GetDataPresent(DataFormats.Text))
            {
                if (overVaultTab && hasFiles && _activeCategory != "vault")
                {
                    ShowCategory("vault");
                }
                bool targetVault = hasFiles && (overVaultTab || (_activeCategory == "vault" && _expanded && !_customizeOpen));
                e.Effect = targetVault ? DragDropEffects.Move : DragDropEffects.Copy;
                _collapseTimer.Stop();
            }
        }

        private void OnAnyDragLeave(object sender, EventArgs e)
        {
            Point cur = Cursor.Position;
            bool insideEye = _eyeOverlay != null && _eyeOverlay.Bounds.Contains(cur);
            if (_isDropHovering && !Bounds.Contains(cur) && !insideEye)
            {
                _isDropHovering = false;
                RefreshEyeOverlay();
                _collapseTimer.Start();
            }
        }

        private void OnAnyDragDrop(object sender, DragEventArgs e)
        {
            Point screenPt = new Point(e.X, e.Y);
            bool overVaultTab = IsPointOverVaultTab(screenPt);
            bool wasDragOut = _isDraggingOutCard;
            _isDropHovering = false;
            RefreshEyeOverlay();
            if (wasDragOut && !overVaultTab) return;

            try
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
                    bool dropToVault = overVaultTab || (_activeCategory == "vault" && _expanded && !_customizeOpen);
                    if (dropToVault)
                    {
                        if (_vault.IsUnlocked)
                        {
                            AddPathsToVaultWithFeedback(paths, true);
                        }
                        else if (paths != null && paths.Length > 0)
                        {
                            _pendingVaultMovePaths = paths;
                            ShowCategory("vault");
                            ShowFlashStatus(
                                string.Format(L10n.T("🔐 افتح الخزنة لإتمام نقل {0} عنصر إليها!", "🔐 Unlock Vault to finish moving {0} item(s)!"), paths.Length),
                                Color.FromArgb(245, 158, 11));
                        }
                    }
                    else
                    {
                        int count = _store.AddPathsToShelf(paths);
                        if (count > 0)
                        {
                            UpdateCounts();
                            TriggerBlink();
                            ShowCategory("shelf");
                            RenderList();
                            ShowFlashStatus(string.Format(L10n.T("🧲 تمت إضافة {0} إلى الرف السريع ✓", "🧲 Added {0} item(s) to Drop Shelf ✓"), count), ColCyan);
                        }
                    }
                }
                else if (e.Data.GetDataPresent(DataFormats.UnicodeText) || e.Data.GetDataPresent(DataFormats.Text))
                {
                    string txt = (e.Data.GetData(DataFormats.UnicodeText) ?? e.Data.GetData(DataFormats.Text) ?? "").ToString();
                    if (_store.CaptureClipboardText(txt))
                    {
                        UpdateCounts();
                        TriggerBlink();
                        ShowCategory("clipboard");
                        RenderList();
                        ShowFlashStatus(L10n.T("📋 تم حفظ النص في الحافظة الذكية ✓", "📋 Saved text to Smart Clipboard ✓"), ColSuccess);
                    }
                }
            }
            catch { }
        }

        // -- 20-20-20 Smart Eye Care Guardian --

        private void OnEyeCareSecondTick(object sender, EventArgs e)
        {
            if (_autoPaused)
            {
                return;
            }

            // Auto-lock Vault after 3 minutes of inactivity
            if (_vault != null && _vault.IsUnlocked && (DateTime.UtcNow - _vault.LastActivityUtc).TotalMinutes >= 3.0)
            {
                LockVaultAndRefresh();
            }

            if (_tempHidden)
            {
                int remSec = Math.Max(0, (int)Math.Ceiling((_tempHideUntilTicks - DateTime.UtcNow.Ticks) / 10000000.0));
                if (remSec <= 0) RestoreFromTemporaryHide();
                else SetTrayText(string.Format(L10n.T("EyeDock (مخفي لـ {0}ث • انقر للإظهار)", "EyeDock (Hidden {0}s • Click to show)"), remSec));
                return;
            }

            if (_eyeCareBreakActive)
            {
                _eyeCareBreakRemaining--;
                if (_eyeCareBreakRemaining <= 0)
                {
                    DismissEyeCareBreak();
                    ShowFlashStatus(L10n.T("✨ انتهت استراحة العين — دمت بصحة!", "✨ Eye break finished — stay healthy!"), ColSuccess);
                }
                else
                {
                    _eyeCareLabel.Text = string.Format(L10n.T("👁️ راحة للعين (20-20-20): انظر لبعيد لمدة {0} ثانية ✨", "👁️ Eye Care (20-20-20): Look 20ft away for {0}s ✨"), _eyeCareBreakRemaining);
                    if (_eyeCareBreakRemaining % 4 == 0) TriggerBlink();
                }
                return;
            }

            if (!_eyeSettings.EyeCareEnabled) return;

            _eyeCareElapsedSeconds++;
            int targetSec = Math.Max(5, _eyeSettings.EyeCareMinutes) * 60;
            if (_eyeCareElapsedSeconds >= targetSec)
            {
                StartEyeCareBreak();
            }
        }

        private void StartEyeCareBreak()
        {
            _eyeCareElapsedSeconds = 0;
            _eyeCareBreakActive = true;
            _eyeCareBreakRemaining = 20;
            _eyeCareLabel.Text = L10n.T("👁️ راحة للعين (20-20-20): انظر لبعيد لمدة 20 ثانية ✨", "👁️ Eye Care (20-20-20): Look 20ft away for 20s ✨");
            Opacity = 1.0;
            TriggerBlink();
            UpdateLayoutBounds();
        }

        private void DismissEyeCareBreak()
        {
            _eyeCareBreakActive = false;
            _eyeCareElapsedSeconds = 0;
            UpdateLayoutBounds();
        }

        // -- Context Menus & System Tray --

        private void BuildMenusAndTray()
        {
            _eyeMenu = new ContextMenuStrip();
            _eyeMenu.RightToLeft = L10n.Rtl;
            _eyeMenu.Items.Add(L10n.T("🎨 إعدادات الشكل", "🎨 Appearance Settings"), null, delegate { OpenCustomizePanel(); });

            ToolStripMenuItem langSubMenu = new ToolStripMenuItem(L10n.T("🌐 اللغة / Language", "🌐 Language / اللغة"));
            ToolStripMenuItem arLangItem = new ToolStripMenuItem("العربية (Arabic - RTL)");
            arLangItem.Checked = !L10n.IsEn;
            arLangItem.Click += delegate { SwitchLanguage("ar"); };
            ToolStripMenuItem enLangItem = new ToolStripMenuItem("English (LTR)");
            enLangItem.Checked = L10n.IsEn;
            enLangItem.Click += delegate { SwitchLanguage("en"); };
            langSubMenu.DropDownItems.Add(arLangItem);
            langSubMenu.DropDownItems.Add(enLangItem);
            _eyeMenu.Items.Add(langSubMenu);

            ToolStripMenuItem modeSubMenu = new ToolStripMenuItem(L10n.T("🐾 النمط (عيون / رؤوس / وجوه)", "🐾 Mode (Eyes / Heads / Faces)"));
            ToolStripMenuItem eyesModeItem = new ToolStripMenuItem(L10n.T("👁 العيون الحية (22)", "👁 Living Eyes (22)"));
            eyesModeItem.Click += delegate { ApplyAvatarMode("eyes"); };
            ToolStripMenuItem headsModeItem = new ToolStripMenuItem(L10n.T("🐾 الرؤوس التفاعلية (34)", "🐾 Interactive Heads (34)"));
            headsModeItem.Click += delegate { ApplyAvatarMode("heads"); };
            ToolStripMenuItem facesModeItem = new ToolStripMenuItem(L10n.T("👤 الوجوه الشخصية", "👤 My Faces"));
            facesModeItem.Click += delegate { ApplyAvatarMode("faces"); };
            ToolStripMenuItem addFaceMenuItem = new ToolStripMenuItem(L10n.T("➕ إضافة وجه بشري (صورتك)...", "➕ Add Human Face (Photo)..."));
            addFaceMenuItem.Click += delegate { OpenCustomFaceEditor(null); };
            modeSubMenu.DropDownItems.Add(eyesModeItem);
            modeSubMenu.DropDownItems.Add(headsModeItem);
            modeSubMenu.DropDownItems.Add(facesModeItem);
            modeSubMenu.DropDownItems.Add(addFaceMenuItem);
            modeSubMenu.DropDownItems.Add(new ToolStripSeparator());
            for (int hi = 0; hi < HeadRenderer.Heads.Length; hi++)
            {
                HeadMeta hm = HeadRenderer.Heads[hi];
                string hKey = hm.Key;
                ToolStripMenuItem hItem = new ToolStripMenuItem(hm.DisplayLabel);
                hItem.Tag = hKey;
                hItem.Click += delegate { ApplyHeadShape(hKey); };
                modeSubMenu.DropDownItems.Add(hItem);
            }
            _eyeMenu.Items.Add(modeSubMenu);

            ToolStripMenuItem headCtrlMenu = new ToolStripMenuItem(L10n.T("🎭 تحكم الرأس والوجه", "🎭 Head & Face Controls"));
            ToolStripMenuItem hcEyesItem = new ToolStripMenuItem(L10n.T("👁 تفعيل العيون الحية والرمش", "👁 Live Eyes & Blinking"));
            hcEyesItem.Click += delegate
            {
                _eyeSettings.HeadEyesEnabled = !_eyeSettings.HeadEyesEnabled;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
                RefreshEyeOverlay();
            };
            ToolStripMenuItem hcSleepItem = new ToolStripMenuItem(L10n.T("💤 تفعيل النوم التلقائي", "💤 Auto Sleep Mode"));
            hcSleepItem.Click += delegate
            {
                _eyeSettings.HeadSleepEnabled = !_eyeSettings.HeadSleepEnabled;
                if (!_eyeSettings.HeadSleepEnabled) _forceSleepTest = false;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
                RefreshStudioTipLabel();
                RefreshEyeOverlay();
            };
            ToolStripMenuItem hcSleep15 = new ToolStripMenuItem(L10n.T("⏱ مدة النوم: 15 ثانية", "⏱ Sleep After: 15s"));
            hcSleep15.Tag = 15;
            hcSleep15.Click += delegate { ApplyHeadSleepSeconds(15); };
            ToolStripMenuItem hcSleep30 = new ToolStripMenuItem(L10n.T("⏱ مدة النوم: 30 ثانية", "⏱ Sleep After: 30s"));
            hcSleep30.Tag = 30;
            hcSleep30.Click += delegate { ApplyHeadSleepSeconds(30); };
            ToolStripMenuItem hcSleep60 = new ToolStripMenuItem(L10n.T("⏱ مدة النوم: 60 ثانية", "⏱ Sleep After: 60s"));
            hcSleep60.Tag = 60;
            hcSleep60.Click += delegate { ApplyHeadSleepSeconds(60); };
            ToolStripMenuItem hcMotionItem = new ToolStripMenuItem(L10n.T("↔ تفعيل حركة وهز الرأس", "↔ Head Motion & Shake"));
            hcMotionItem.Click += delegate
            {
                _eyeSettings.HeadMotionEnabled = !_eyeSettings.HeadMotionEnabled;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
                RefreshEyeOverlay();
            };
            ToolStripMenuItem hcLaughItem = new ToolStripMenuItem(L10n.T("😂 الضحك عند 3 ضغطات أو أكثر", "😂 Laugh on 3+ Clicks"));
            hcLaughItem.Click += delegate
            {
                _eyeSettings.HeadLaughEnabled = !_eyeSettings.HeadLaughEnabled;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
            };
            ToolStripMenuItem hcHideToggle = new ToolStripMenuItem(L10n.T("🙈 إخفاء الشكل عند ضغطتين", "🙈 Hide on Double-Click"));
            hcHideToggle.Click += delegate
            {
                _eyeSettings.DoubleClickHideEnabled = !_eyeSettings.DoubleClickHideEnabled;
                _eyeSettings.InitializedHideV73 = true;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHideControls();
                RefreshStudioTipLabel();
            };
            ToolStripMenuItem hcHide3 = new ToolStripMenuItem(L10n.T("⏱ مدة الإخفاء: 3 ثوانٍ", "⏱ Hide Duration: 3s"));
            hcHide3.Click += delegate { ApplyDoubleClickHideSeconds(3); };
            ToolStripMenuItem hcHide5 = new ToolStripMenuItem(L10n.T("⏱ مدة الإخفاء: 5 ثوانٍ", "⏱ Hide Duration: 5s"));
            hcHide5.Click += delegate { ApplyDoubleClickHideSeconds(5); };
            ToolStripMenuItem hcHide10 = new ToolStripMenuItem(L10n.T("⏱ مدة الإخفاء: 10 ثوانٍ", "⏱ Hide Duration: 10s"));
            hcHide10.Click += delegate { ApplyDoubleClickHideSeconds(10); };
            ToolStripMenuItem hcHide30 = new ToolStripMenuItem(L10n.T("⏱ مدة الإخفاء: 30 ثانية", "⏱ Hide Duration: 30s"));
            hcHide30.Click += delegate { ApplyDoubleClickHideSeconds(30); };
            ToolStripMenuItem hcHide60 = new ToolStripMenuItem(L10n.T("⏱ مدة الإخفاء: 60 ثانية", "⏱ Hide Duration: 60s"));
            hcHide60.Click += delegate { ApplyDoubleClickHideSeconds(60); };
            headCtrlMenu.DropDownItems.Add(hcEyesItem);
            headCtrlMenu.DropDownItems.Add(hcSleepItem);
            headCtrlMenu.DropDownItems.Add(hcSleep15);
            headCtrlMenu.DropDownItems.Add(hcSleep30);
            headCtrlMenu.DropDownItems.Add(hcSleep60);
            headCtrlMenu.DropDownItems.Add(hcMotionItem);
            headCtrlMenu.DropDownItems.Add(hcLaughItem);
            headCtrlMenu.DropDownItems.Add(new ToolStripSeparator());
            headCtrlMenu.DropDownItems.Add(hcHideToggle);
            headCtrlMenu.DropDownItems.Add(hcHide3);
            headCtrlMenu.DropDownItems.Add(hcHide5);
            headCtrlMenu.DropDownItems.Add(hcHide10);
            headCtrlMenu.DropDownItems.Add(hcHide30);
            headCtrlMenu.DropDownItems.Add(hcHide60);
            headCtrlMenu.DropDownItems.Add(L10n.T("🙈 إخفاء الشكل الآن", "🙈 Hide Now"), null, delegate { TriggerTemporaryHide(_eyeSettings.DoubleClickHideSeconds); });
            headCtrlMenu.DropDownItems.Add(new ToolStripSeparator());
            headCtrlMenu.DropDownItems.Add(L10n.T("😂 إضحاك الآن!", "😂 Laugh Now!"), null, delegate { if (!IsHeadMode) ApplyAvatarMode("heads"); TriggerHeadLaugh(3); });
            headCtrlMenu.DropDownItems.Add(L10n.T("↔ هز الرأس الآن!", "↔ Shake Head Now!"), null, delegate { if (!IsHeadMode) ApplyAvatarMode("heads"); TriggerHeadShake(); });
            headCtrlMenu.DropDownItems.Add(L10n.T("😴 نوم الآن", "😴 Sleep Now"), null, delegate { TriggerSleepNow(); });
            headCtrlMenu.DropDownItems.Add(new ToolStripSeparator());
            headCtrlMenu.DropDownItems.Add(L10n.T("👤 إضافة وجه بشري (صورتك)...", "👤 Add Human Face (Photo)..."), null, delegate { OpenCustomFaceEditor(null); });
            _eyeMenu.Items.Add(headCtrlMenu);

            ToolStripMenuItem pairSubMenu = new ToolStripMenuItem(L10n.T("👀 عدد العيون (عين / عينان)", "👀 Eye Count (1 / 2)"));
            ToolStripMenuItem oneEyeItem = new ToolStripMenuItem(L10n.T("👁 عين واحدة", "👁 Single Eye"));
            oneEyeItem.Tag = 1;
            oneEyeItem.Click += delegate { ApplyEyeCount(1); };
            ToolStripMenuItem twoEyesItem = new ToolStripMenuItem(L10n.T("👀 عينان متناسقتان", "👀 Paired Eyes"));
            twoEyesItem.Tag = 2;
            twoEyesItem.Click += delegate { ApplyEyeCount(2); };
            pairSubMenu.DropDownItems.Add(oneEyeItem);
            pairSubMenu.DropDownItems.Add(twoEyesItem);

            ToolStripMenuItem sizeSubMenu = new ToolStripMenuItem(L10n.T("📏 حجم الشكل (تصغير / تكبير)", "📏 Shape Size"));
            for (int si = 0; si < EyeScalePresets.Length; si++)
            {
                string sLabel = GetScaleLabel(EyeScalePresets[si].Value, EyeScalePresets[si].Key);
                float sVal = EyeScalePresets[si].Value;
                ToolStripMenuItem sItem = new ToolStripMenuItem(sLabel);
                sItem.Tag = sVal;
                sItem.Click += delegate { ApplyEyeScale(sVal); };
                sizeSubMenu.DropDownItems.Add(sItem);
            }

            ToolStripMenuItem cpuSubMenu = new ToolStripMenuItem(L10n.T("⚙ حد توقف المعالج (CPU)", "⚙ CPU Auto-Pause Limit"));
            for (int ci = 0; ci < CpuTrayMenuValues.Length; ci++)
            {
                int cVal = CpuTrayMenuValues[ci];
                string cLabel = cVal == 0
                    ? L10n.T("معطّل (لا يتوقف بالمعالج)", "Disabled (never pause on CPU)")
                    : string.Format(L10n.T("توقف عند {0}%", "Pause at {0}%"), cVal);
                ToolStripMenuItem cItem = new ToolStripMenuItem(cLabel);
                cItem.Tag = cVal;
                cItem.Click += delegate { ApplyCpuThreshold(cVal); };
                cpuSubMenu.DropDownItems.Add(cItem);
            }
            cpuSubMenu.DropDownItems.Add(new ToolStripSeparator());
            cpuSubMenu.DropDownItems.Add(L10n.T("زيادة الحد (+5%)", "Raise limit (+5%)"), null, delegate { AdjustCpuThreshold(5); });
            cpuSubMenu.DropDownItems.Add(L10n.T("تقليل الحد (−5%)", "Lower limit (−5%)"), null, delegate { AdjustCpuThreshold(-5); });

            _eyeMenu.Opening += delegate
            {
                eyesModeItem.Checked = !IsHeadMode;
                headsModeItem.Checked = IsHeadsTab;
                facesModeItem.Checked = IsFacesTab;
                hcEyesItem.Checked = _eyeSettings.HeadEyesEnabled;
                hcSleepItem.Checked = _eyeSettings.HeadSleepEnabled;
                hcSleep15.Checked = _eyeSettings.HeadSleepEnabled && _eyeSettings.HeadSleepSeconds == 15;
                hcSleep30.Checked = _eyeSettings.HeadSleepEnabled && _eyeSettings.HeadSleepSeconds == 30;
                hcSleep60.Checked = _eyeSettings.HeadSleepEnabled && _eyeSettings.HeadSleepSeconds == 60;
                hcMotionItem.Checked = _eyeSettings.HeadMotionEnabled;
                hcLaughItem.Checked = _eyeSettings.HeadLaughEnabled;
                hcHideToggle.Checked = _eyeSettings.DoubleClickHideEnabled;
                hcHide3.Checked = _eyeSettings.DoubleClickHideEnabled && _eyeSettings.DoubleClickHideSeconds == 3;
                hcHide5.Checked = _eyeSettings.DoubleClickHideEnabled && _eyeSettings.DoubleClickHideSeconds == 5;
                hcHide10.Checked = _eyeSettings.DoubleClickHideEnabled && _eyeSettings.DoubleClickHideSeconds == 10;
                hcHide30.Checked = _eyeSettings.DoubleClickHideEnabled && _eyeSettings.DoubleClickHideSeconds == 30;
                hcHide60.Checked = _eyeSettings.DoubleClickHideEnabled && _eyeSettings.DoubleClickHideSeconds == 60;

                // Refresh dynamically inserted custom faces inside modeSubMenu
                for (int ri = modeSubMenu.DropDownItems.Count - 1; ri >= 0; ri--)
                {
                    ToolStripItem ti = modeSubMenu.DropDownItems[ri];
                    string tk = ti.Tag as string;
                    if (!string.IsNullOrEmpty(tk) && HeadRenderer.IsCustomKey(tk))
                    {
                        modeSubMenu.DropDownItems.RemoveAt(ri);
                    }
                }
                List<CustomFaceProfile> cFaces = _store.GetCustomFaces();
                int insertAt = 5;
                for (int ci = 0; ci < cFaces.Count; ci++)
                {
                    CustomFaceProfile cf = cFaces[ci];
                    string ck = "custom:" + cf.Id;
                    ToolStripMenuItem cmi = new ToolStripMenuItem("👤 " + cf.Name);
                    cmi.Tag = ck;
                    cmi.Click += delegate { ApplyCustomFace(ck); };
                    modeSubMenu.DropDownItems.Insert(insertAt + ci, cmi);
                }

                for (int mi = 0; mi < modeSubMenu.DropDownItems.Count; mi++)
                {
                    ToolStripMenuItem hmi = modeSubMenu.DropDownItems[mi] as ToolStripMenuItem;
                    if (hmi != null && hmi.Tag is string)
                    {
                        hmi.Checked = IsHeadMode && string.Equals(hmi.Tag as string, _eyeSettings.HeadShape, StringComparison.OrdinalIgnoreCase);
                    }
                }
                arLangItem.Checked = !L10n.IsEn;
                enLangItem.Checked = L10n.IsEn;
                oneEyeItem.Checked = _eyeSettings.EyeCount != 2;
                twoEyesItem.Checked = _eyeSettings.EyeCount == 2;
                pairSubMenu.Text = _eyeSettings.EyeCount == 2
                    ? L10n.T("👀 عدد العيون (عينان)", "👀 Eye Count (Paired)")
                    : L10n.T("👀 عدد العيون (عين واحدة)", "👀 Eye Count (Single)");

                for (int si = 0; si < sizeSubMenu.DropDownItems.Count; si++)
                {
                    ToolStripMenuItem mi = sizeSubMenu.DropDownItems[si] as ToolStripMenuItem;
                    if (mi != null && mi.Tag is float)
                    {
                        mi.Checked = Math.Abs(_eyeSettings.EyeScale - (float)mi.Tag) < 0.05f;
                    }
                }
                for (int ci = 0; ci < cpuSubMenu.DropDownItems.Count; ci++)
                {
                    ToolStripMenuItem mi = cpuSubMenu.DropDownItems[ci] as ToolStripMenuItem;
                    if (mi != null && mi.Tag is int)
                    {
                        int tv = (int)mi.Tag;
                        mi.Checked = (tv == 0 && !_eyeSettings.CpuGuardEnabled) ||
                                     (tv > 0 && _eyeSettings.CpuGuardEnabled && _eyeSettings.CpuPauseThreshold == tv);
                    }
                }
                cpuSubMenu.Text = _eyeSettings.CpuGuardEnabled
                    ? string.Format(L10n.T("⚙ حد توقف المعالج (CPU: {0}%)", "⚙ CPU Auto-Pause (Limit: {0}%)"), _eyeSettings.CpuPauseThreshold)
                    : L10n.T("⚙ حد توقف المعالج (CPU: معطّل)", "⚙ CPU Auto-Pause (Off)");
            };
            _eyeMenu.Items.Add(pairSubMenu);
            _eyeMenu.Items.Add(sizeSubMenu);
            _eyeMenu.Items.Add(cpuSubMenu);

            _eyeMenu.Items.Add(L10n.T("🧲 فتح الرف السريع (Drop Shelf)", "🧲 Open Drop Shelf"), null, delegate { ExpandBar(); ShowCategory("shelf"); });
            _eyeMenu.Items.Add(L10n.T("📋 فتح الحافظة الذكية", "📋 Open Smart Clipboard"), null, delegate { ExpandBar(); ShowCategory("clipboard"); });
            _eyeMenu.Items.Add(L10n.T("📝 فتح الملاحظات السريعة", "📝 Open Quick Notes"), null, delegate { ExpandBar(); ShowCategory("notes"); });
            _eyeMenu.Items.Add(L10n.T("🔐 فتح الخزنة الخاصة", "🔐 Open Private Vault"), null, delegate { ExpandBar(); ShowCategory("vault"); });
            _eyeMenu.Items.Add(L10n.T("➕ ملاحظة جديدة", "➕ New Quick Note"), null, delegate { ExpandBar(); ShowCategory("notes"); OpenNoteEditor(null); });
            _eyeMenu.Items.Add(L10n.T("👁️ استراحة راحة العين الآن (20 ثانية)", "👁️ Start Eye Break Now (20s)"), null, delegate { StartEyeCareBreak(); });
            _eyeMenu.Items.Add(new ToolStripSeparator());
            _eyeMenu.Items.Add(L10n.T("📍 موضع العين: أعلى المنتصف", "📍 Position: Top Center"), null, delegate { SnapEyePreset("center"); });
            _eyeMenu.Items.Add(L10n.T("↗ موضع العين: أعلى اليمين", "↗ Position: Top Right"), null, delegate { SnapEyePreset("right"); });
            _eyeMenu.Items.Add(L10n.T("↖ موضع العين: أعلى اليسار", "↖ Position: Top Left"), null, delegate { SnapEyePreset("left"); });
            _eyeMenu.Items.Add(new ToolStripSeparator());
            _eyeMenu.Items.Add(L10n.T("↻ إعادة فحص الأقراص بالكامل", "↻ Rescan All Drives"), null, delegate { TriggerScan(); });
            _eyeMenu.Items.Add(L10n.T("📂 فتح مجلد بيانات EyeDock", "📂 Open EyeDock Data Folder"), null, delegate { OpenPath(_store.DataDir); });
            _eyeMenu.Items.Add(new ToolStripSeparator());
            _eyeMenu.Items.Add(L10n.T("✕ إغلاق EyeDock", "✕ Exit EyeDock"), null, delegate { ExitApp(); });
            if (_eyeOverlay != null) _eyeOverlay.ContextMenuStrip = _eyeMenu;

            _itemMenu = new ContextMenuStrip();
            _itemMenu.RightToLeft = L10n.Rtl;
            _itemMenu.Opening += delegate
            {
                _itemMenu.Items.Clear();
                if (_contextTargetItem == null) return;
                IndexedItem target = _contextTargetItem;

                if (target.ActionKind == CardActionKind.VaultItem)
                {
                    _itemMenu.Items.Add(L10n.T("🔓 فتح / تشغيل", "🔓 Open / Launch"), null, delegate { ActivateCardItem(target); });
                    _itemMenu.Items.Add(L10n.T("👁 معاينة مشفّرة (F3)", "👁 Encrypted Quick Look (F3)"), null, delegate { OpenQuickLook(target); });
                    _itemMenu.Items.Add(new ToolStripSeparator());
                    _itemMenu.Items.Add(L10n.T("↩ استعادة لمكانه الأصلي", "↩ Restore to Original Path"), null, delegate { RestoreVaultItem(target, false); });
                    _itemMenu.Items.Add(L10n.T("📤 تصدير إلى مكان آخر...", "📤 Export to Folder..."), null, delegate { RestoreVaultItem(target, true); });
                    _itemMenu.Items.Add(new ToolStripSeparator());
                    _itemMenu.Items.Add(L10n.T("🗑 حذف نهائياً من الخزنة", "🗑 Delete Permanently"), null, delegate
                    {
                        if (MessageBox.Show(this, string.Format(L10n.T("هل تريد حذف «{0}» نهائياً من الخزنة؟", "Permanently delete \"{0}\" from the Vault?"), target.Name), "EyeDock Vault", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                        {
                            _vault.DeleteEntry(target.Path);
                            UpdateCounts();
                            RenderList();
                            ShowFlashStatus(L10n.T("🗑 تم حذف العنصر من الخزنة", "🗑 Item deleted from Vault"), ColMuted);
                        }
                    });
                    return;
                }

                if (target.ActionKind == CardActionKind.NoteItem)
                {
                    _itemMenu.Items.Add(L10n.T("✏️ فتح وتعديل الملاحظة", "✏️ Open & Edit Note"), null, delegate { OpenNoteEditor(target); });
                    _itemMenu.Items.Add(L10n.T("📋 نسخ محتوى الملاحظة", "📋 Copy Note Text"), null, delegate { CopyItemDirectlyToClipboard(target); });
                    _itemMenu.Items.Add(L10n.T("👁 معاينة سريعة (F3)", "👁 Quick Look (F3)"), null, delegate { OpenQuickLook(target); });
                    _itemMenu.Items.Add(L10n.T("📌 تثبيت / إلغاء التثبيت", "📌 Pin / Unpin"), null, delegate
                    {
                        _store.TogglePin(target.Path);
                        RenderList();
                    });
                    _itemMenu.Items.Add(new ToolStripSeparator());
                    _itemMenu.Items.Add(L10n.T("🗑 حذف الملاحظة", "🗑 Delete Note"), null, delegate
                    {
                        _store.RemoveNoteById(target.Path);
                        UpdateCounts();
                        RenderList();
                    });
                    return;
                }

                if (target.ActionKind == CardActionKind.ClipboardText ||
                    target.ActionKind == CardActionKind.ClipboardColor ||
                    target.ActionKind == CardActionKind.ClipboardLink)
                {
                    _itemMenu.Items.Add(L10n.T("📋 نسخ النص للحافظة", "📋 Copy Text"), null, delegate { ActivateCardItem(target); });
                    if (target.ActionKind == CardActionKind.ClipboardLink)
                    {
                        _itemMenu.Items.Add(L10n.T("🌐 فتح الرابط في المتصفح", "🌐 Open Link in Browser"), null, delegate
                        {
                            string u = (target.ExtraPayload ?? "").Trim();
                            if (u.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) u = "https://" + u;
                            OpenPath(u);
                        });
                    }
                    _itemMenu.Items.Add(L10n.T("👁 معاينة النص كاملاً", "👁 Preview Full Text"), null, delegate { OpenQuickLook(target); });
                    _itemMenu.Items.Add(L10n.T("📌 تثبيت / إلغاء التثبيت", "📌 Pin / Unpin"), null, delegate
                    {
                        _store.TogglePin(target.Path);
                        RenderList();
                    });
                    _itemMenu.Items.Add(new ToolStripSeparator());
                    _itemMenu.Items.Add(L10n.T("🗑 حذف من الحافظة", "🗑 Delete from Clipboard"), null, delegate
                    {
                        _store.RemoveClipboardById(target.Path);
                        UpdateCounts();
                        RenderList();
                    });
                    return;
                }

                _itemMenu.Items.Add(L10n.T("▶ فتح / تشغيل", "▶ Open / Launch"), null, delegate { ActivateCardItem(target); });
                _itemMenu.Items.Add(L10n.T("👁 معاينة سريعة (F3)", "👁 Quick Look (F3)"), null, delegate { OpenQuickLook(target); });
                _itemMenu.Items.Add(L10n.T("📌 تثبيت / إلغاء التثبيت (Ctrl+P)", "📌 Pin / Unpin (Ctrl+P)"), null, delegate
                {
                    _store.TogglePin(target.Path);
                    RenderList();
                });

                bool realDiskItem = !string.IsNullOrEmpty(target.Path) &&
                                    !target.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase) &&
                                    (File.Exists(target.Path) || Directory.Exists(target.Path));
                if (realDiskItem || (!string.IsNullOrEmpty(target.Path) && target.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase)))
                {
                    _itemMenu.Items.Add(L10n.T("🔐 نقل إلى الخزنة (Vault)", "🔐 Move to Vault"), null, delegate
                    {
                        SendItemToVaultFromCard(target);
                    });
                }
                if (realDiskItem)
                {
                    _itemMenu.Items.Add(L10n.T("📎 نسخ الملف للصق المباشر (Ctrl+Shift+C)", "📎 Copy File for Paste (Ctrl+Shift+C)"), null, delegate
                    {
                        CopyItemDirectlyToClipboard(target);
                    });
                    if (_activeCategory != "shelf")
                    {
                        _itemMenu.Items.Add(L10n.T("🧲 إرسال إلى الرف السريع (Ctrl+D)", "🧲 Send to Drop Shelf (Ctrl+D)"), null, delegate
                        {
                            _store.AddPathsToShelf(new string[] { target.Path });
                            UpdateCounts();
                            ShowFlashStatus(L10n.T("🧲 أُضيف إلى الرف السريع ✓", "🧲 Added to Drop Shelf ✓"), ColCyan);
                        });
                    }
                    else
                    {
                        _itemMenu.Items.Add(L10n.T("✕ إزالة من الرف السريع", "✕ Remove from Shelf"), null, delegate
                        {
                            _store.RemoveFromShelf(target.Path);
                            UpdateCounts();
                            RenderList();
                        });
                    }
                }

                _itemMenu.Items.Add(L10n.T("📂 فتح موقع الملف (Ctrl+Enter)", "📂 Show in Explorer (Ctrl+Enter)"), null, delegate { RevealInExplorer(target.Path); });
                _itemMenu.Items.Add(L10n.T("📋 نسخ المسار كنص", "📋 Copy Path as Text"), null, delegate
                {
                    SafeSetClipboardText(target.Path);
                    ShowFlashStatus(L10n.T("📋 تم نسخ المسار ✓", "📋 Path copied ✓"), ColSuccess);
                });
            };

            _trayIcon = new NotifyIcon();
            SetTrayText(L10n.T("EyeDock v8.2 (Alt+Space للبحث السريع)", "EyeDock v8.2 (Alt+Space quick search)"));
            try { _trayIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { _trayIcon.Icon = SystemIcons.Application; }
            _trayIcon.ContextMenuStrip = _eyeMenu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && !_autoPaused)
                {
                    if (_tempHidden) RestoreFromTemporaryHide();
                    Opacity = 1.0;
                    Show();
                    ExpandBar();
                }
            };
        }

        private void SnapEyePreset(string preset)
        {
            Rectangle wa = Screen.PrimaryScreen.Bounds;
            if (preset == "center")
            {
                _eyeSettings.HasCustomPos = false;
                _eyeSettings.CustomX = -1;
                _eyeSettings.CustomY = -1;
            }
            else if (preset == "right")
            {
                _eyeSettings.HasCustomPos = true;
                _eyeSettings.CustomX = wa.Right - CurrentEyeW - 220;
                _eyeSettings.CustomY = wa.Top + 3;
            }
            else if (preset == "left")
            {
                _eyeSettings.HasCustomPos = true;
                _eyeSettings.CustomX = wa.Left + 220;
                _eyeSettings.CustomY = wa.Top + 3;
            }
            _store.SaveSettings(_eyeSettings);
            UpdateLayoutBounds();
        }

        // -- Build 32-Bit Per-Pixel Alpha Living Eye Overlay & Complete UI --

        private Rectangle GetEyeScreenRect()
        {
            int ew = CurrentEyeW;
            int eh = CurrentEyeH;
            bool useCustom = _eyeSettings.HasCustomPos && !(_eyeSettings.CustomX == -1 && _eyeSettings.CustomY == -1);
            Rectangle screen = useCustom
                ? Screen.FromPoint(new Point(_eyeSettings.CustomX, _eyeSettings.CustomY)).Bounds
                : Screen.PrimaryScreen.Bounds;

            int eyeAbsX = useCustom
                ? Math.Max(screen.Left + 2, Math.Min(screen.Right - ew - 2, _eyeSettings.CustomX))
                : screen.Left + Math.Max(0, (screen.Width - ew) / 2);
            int eyeAbsY = useCustom
                ? Math.Max(screen.Top + 1, Math.Min(screen.Bottom - eh - 2, _eyeSettings.CustomY))
                : screen.Top + 2;

            return new Rectangle(eyeAbsX, eyeAbsY, ew, eh);
        }

        private void RefreshEyeOverlay()
        {
            if (_eyeOverlay == null || _eyeOverlay.IsDisposed || _autoPaused) return;
            Rectangle r = GetEyeScreenRect();
            byte alphaByte = (byte)Math.Max(30, Math.Min(255, (int)Math.Round(_eyeMasterAlpha * 255.0)));
            _eyeOverlay.EyeCount = IsHeadMode ? 1 : _eyeSettings.EyeCount;
            _eyeOverlay.PresentEye(r.X, r.Y, r.Width, r.Height, alphaByte);
            if (_customizeOpen && _studioMacroPreview != null && _studioMacroPreview.Visible)
            {
                _studioMacroPreview.Invalidate();
            }
        }

        private void BuildEyeOverlay()
        {
            _eyeOverlay = new EyeOverlayForm();
            _eyeOverlay.EyeCount = IsHeadMode ? 1 : _eyeSettings.EyeCount;
            _eyeOverlay.RenderCallback = delegate(Graphics g, RectangleF rect)
            {
                if (IsHeadMode)
                {
                    HeadRenderer.DrawHead(
                        g, rect, _eyeSettings.HeadShape,
                        _lookX, _lookY, _blinkAmount, _headPhase, _sleepBlend,
                        _headClickBounce, _wakeBounce, _snakeTongueProg,
                        _eyeHovered, _eyeHoldProgress, _isDraggingEye, _isDropHovering,
                        _eyeSettings.HeadEyesEnabled, _eyeSettings.HeadMotionEnabled,
                        _headLaughBlend, _headLaughIntensity, _headShakeBlend,
                        null, null);
                }
                else
                {
                    Color iris = _eyeCareBreakActive ? Color.FromArgb(48, 209, 88) : Color.FromArgb(_eyeSettings.ColorArgb);
                    float effBlink = Math.Max(_blinkAmount, _sleepBlend);
                    EyeRenderer.DrawEyeOrPair(
                        g,
                        rect,
                        _eyeSettings.Shape,
                        iris,
                        _lookX, _lookY, effBlink, _eyeHovered, _eyeGlowPhase,
                        _eyeHoldProgress, _isDraggingEye, _isDropHovering,
                        _eyeSettings.EyeCount);
                    if (_sleepBlend > 0.15f)
                    {
                        float u = Math.Min(rect.Width, rect.Height) / 56f;
                        HeadRenderer.DrawSleepZzz(g, rect.X + rect.Width * 0.72f, rect.Y + rect.Height * 0.28f, u, _headPhase, _sleepBlend);
                    }
                }
            };
            _eyeOverlay.MouseEnter += delegate
            {
                if (_autoPaused || _isDraggingEye) return;
                _collapseTimer.Stop();
                _eyeMasterAlpha = 1.0;
                Opacity = 1.0;
                _eyeHovered = true;
                RefreshEyeOverlay();
                ExpandBar();
            };
            _eyeOverlay.MouseLeave += delegate
            {
                if (!_isDraggingEye) _collapseTimer.Start();
            };
            _eyeOverlay.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button != MouseButtons.Left) return;
                _collapseTimer.Stop();
                _eyeMouseDown = true;
                _isDraggingEye = false;
                _eyePressStartTicks = DateTime.UtcNow.Ticks;
                _eyeHoldProgress = 0.08f;
                Point cur = Cursor.Position;
                Rectangle er = GetEyeScreenRect();
                _dragGrabOffset = new Point(cur.X - er.X, cur.Y - er.Y);
                HandleDirectHeadSurfaceClick(true);
                RefreshEyeOverlay();
            };
            _eyeOverlay.MouseWheel += delegate(object s, MouseEventArgs me)
            {
                if ((ModifierKeys & Keys.Control) != 0)
                {
                    float step = me.Delta > 0 ? 0.10f : -0.10f;
                    ApplyEyeScale(_eyeSettings.EyeScale + step);
                }
            };
            _eyeOverlay.Show();
            RefreshEyeOverlay();
        }

        private void BuildUi()
        {
            // 1B. Non-Intrusive 20-20-20 Eye Care Floating Micro-Pill
            _eyeCareBanner = new SmoothPanel();
            _eyeCareBanner.Size = new Size(EyeCareBannerW, EyeCareBannerH);
            _eyeCareBanner.BackColor = ColTransparent;
            _eyeCareBanner.Visible = false;
            _eyeCareBanner.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.DrawGlassSheet(e.Graphics, _eyeCareBanner.Width, _eyeCareBanner.Height, 16f, ColSuccess, Color.FromArgb(160, ColSuccess));
            };

            PillButton skipCareBtn = new PillButton();
            skipCareBtn.Text = L10n.T("تخطي ✕", "Skip ✕");
            skipCareBtn.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            skipCareBtn.Size = new Size(62, 22);
            skipCareBtn.Location = new Point(10, 6);
            skipCareBtn.CornerRadius = 9;
            skipCareBtn.Click += delegate { DismissEyeCareBreak(); };
            _eyeCareBanner.Controls.Add(skipCareBtn);

            _eyeCareLabel = new Label();
            _eyeCareLabel.Text = L10n.T("👁️ راحة للعين (20-20-20): انظر لبعيد لمدة 20 ثانية ✨", "👁️ Eye Care (20-20-20): Look 20ft away for 20s ✨");
            _eyeCareLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _eyeCareLabel.ForeColor = Color.FromArgb(190, 255, 215);
            _eyeCareLabel.BackColor = Color.Transparent;
            _eyeCareLabel.RightToLeft = L10n.Rtl;
            _eyeCareLabel.TextAlign = L10n.IsEn ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            _eyeCareLabel.Size = new Size(EyeCareBannerW - 84, 24);
            _eyeCareLabel.Location = new Point(76, 5);
            _eyeCareBanner.Controls.Add(_eyeCareLabel);
            Controls.Add(_eyeCareBanner);

            // 2. Category Dock Bar (8 Categories incl. Notes!)
            _barPanel = new SmoothPanel();
            _barPanel.Size = new Size(DockW, BarH);
            _barPanel.BackColor = ColTransparent;
            _barPanel.Visible = false;
            _barPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                Color aura = string.IsNullOrEmpty(_activeCategory)
                    ? Color.FromArgb(_eyeSettings.ColorArgb)
                    : FileIndexStore.GetCategoryMeta(_activeCategory).Accent;
                GraphicsHelper.DrawGlassSheet(e.Graphics, _barPanel.Width, _barPanel.Height, 22f, aura, Color.FromArgb(72, 76, 96));
            };

            Label closeLbl = new Label();
            closeLbl.Text = "✕";
            closeLbl.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            closeLbl.ForeColor = ColMuted;
            closeLbl.BackColor = Color.Transparent;
            closeLbl.AutoSize = true;
            closeLbl.Location = new Point(14, 8);
            closeLbl.Cursor = Cursors.Hand;
            closeLbl.Click += delegate { ExitApp(); };
            closeLbl.MouseEnter += delegate { closeLbl.ForeColor = ColDanger; };
            closeLbl.MouseLeave += delegate { closeLbl.ForeColor = ColMuted; };
            _barPanel.Controls.Add(closeLbl);

            Label rescanLbl = new Label();
            rescanLbl.Text = L10n.T("↻ فحص", "↻ Scan");
            rescanLbl.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            rescanLbl.ForeColor = ColAccent;
            rescanLbl.BackColor = Color.Transparent;
            rescanLbl.AutoSize = true;
            rescanLbl.Location = new Point(36, 8);
            rescanLbl.Cursor = Cursors.Hand;
            rescanLbl.Click += delegate { TriggerScan(); };
            _barPanel.Controls.Add(rescanLbl);

            Label styleLbl = new Label();
            styleLbl.Text = L10n.T("🎨 إعدادات الشكل", "🎨 Appearance");
            styleLbl.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            styleLbl.ForeColor = Color.FromArgb(245, 158, 11);
            styleLbl.BackColor = Color.Transparent;
            styleLbl.AutoSize = true;
            styleLbl.Location = new Point(92, 8);
            styleLbl.Cursor = Cursors.Hand;
            styleLbl.Click += delegate { ToggleCustomizePanel(); };
            _barPanel.Controls.Add(styleLbl);

            Label langLbl = new Label();
            langLbl.Text = L10n.T("🌐 EN", "🌐 عربي");
            langLbl.Font = new Font("Segoe UI", 8.4f, FontStyle.Bold);
            langLbl.ForeColor = ColCyan;
            langLbl.BackColor = Color.Transparent;
            langLbl.AutoSize = true;
            langLbl.Location = new Point(L10n.IsEn ? 182 : 204, 8);
            langLbl.Cursor = Cursors.Hand;
            langLbl.Click += delegate { SwitchLanguage(L10n.IsEn ? "ar" : "en"); };
            _barPanel.Controls.Add(langLbl);

            _statusLabel = new Label();
            _statusLabel.Text = L10n.T("جاهز • EyeDock v8.2 HD", "Ready • EyeDock v8.2 HD");
            _statusLabel.Font = new Font("Segoe UI", 8.3f, FontStyle.Regular);
            _statusLabel.ForeColor = ColMuted;
            _statusLabel.BackColor = Color.Transparent;
            _statusLabel.RightToLeft = L10n.Rtl;
            _statusLabel.TextAlign = L10n.IsEn ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            _statusLabel.Size = new Size(340, 18);
            _statusLabel.Location = new Point(DockW - 354, 8);
            _barPanel.Controls.Add(_statusLabel);

            int catCount = FileIndexStore.Categories.Length; // 9 categories incl. Vault
            int boxW = 77;
            int boxH = 53;
            int gap = 3;
            int startX = (DockW - (catCount * boxW + (catCount - 1) * gap)) / 2;

            for (int i = 0; i < catCount; i++)
            {
                int visualIdx = L10n.IsEn ? i : ((catCount - 1) - i);
                CategoryMeta cat = FileIndexStore.Categories[i];
                string catKey = cat.Key;

                SmoothPanel box = new SmoothPanel();
                box.Size = new Size(boxW, boxH);
                box.Location = new Point(startX + visualIdx * (boxW + gap), 32);
                box.Cursor = Cursors.Hand;
                box.Tag = catKey;
                box.BackColor = Color.Transparent;
                box.Paint += delegate(object s, PaintEventArgs e)
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    bool active = catKey == _activeCategory && !_customizeOpen;
                    Color topC = active ? Color.FromArgb(68, cat.Accent.R, cat.Accent.G, cat.Accent.B) : Color.FromArgb(34, 36, 48);
                    Color botC = active ? cat.GlowBg : Color.FromArgb(22, 24, 32);
                    Color bdrC = active ? cat.Accent : Color.FromArgb(56, 58, 74);

                    using (GraphicsPath bp = GraphicsHelper.CreateRoundedRect(0.5f, 0.5f, box.Width - 1.5f, box.Height - 1.5f, 14f))
                    using (LinearGradientBrush br = new LinearGradientBrush(new PointF(0, 0), new PointF(0, box.Height), topC, botC))
                    using (Pen pn = new Pen(bdrC, active ? 1.6f : 1f))
                    {
                        g.FillPath(br, bp);
                        g.DrawPath(pn, bp);
                    }

                    if (active)
                    {
                        using (GraphicsPath ind = GraphicsHelper.CreateRoundedRect((box.Width - 28f) / 2f, box.Height - 4.5f, 28f, 3f, 1.5f))
                        using (SolidBrush indBr = new SolidBrush(cat.Accent))
                        {
                            g.FillPath(indBr, ind);
                        }
                    }
                };

                Label titleLbl = new Label();
                titleLbl.Text = string.Format("{0} {1}", cat.Icon, cat.DisplayLabel);
                titleLbl.Font = new Font("Segoe UI", 7.7f, FontStyle.Bold);
                titleLbl.ForeColor = ColText;
                titleLbl.BackColor = Color.Transparent;
                titleLbl.TextAlign = ContentAlignment.MiddleCenter;
                titleLbl.Size = new Size(boxW - 2, 24);
                titleLbl.Location = new Point(1, 5);
                titleLbl.Cursor = Cursors.Hand;

                Label countLbl = new Label();
                countLbl.Text = "0";
                countLbl.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
                countLbl.ForeColor = cat.Accent;
                countLbl.BackColor = Color.Transparent;
                countLbl.TextAlign = ContentAlignment.MiddleCenter;
                countLbl.Size = new Size(boxW - 4, 18);
                countLbl.Location = new Point(2, 29);
                countLbl.Cursor = Cursors.Hand;

                box.Controls.Add(titleLbl);
                box.Controls.Add(countLbl);

                EventHandler enterHandler = delegate { ShowCategory(catKey); };
                box.MouseEnter += enterHandler;
                titleLbl.MouseEnter += enterHandler;
                countLbl.MouseEnter += enterHandler;
                box.Click += enterHandler;
                titleLbl.Click += enterHandler;
                countLbl.Click += enterHandler;

                _catBoxes[catKey] = box;
                _catCountLabels[catKey] = countLbl;
                _barPanel.Controls.Add(box);
            }

            AttachHoverRecursive(_barPanel);
            Controls.Add(_barPanel);

            // 3. Eye Customization & Preferences Studio Panel (v5.0)
            BuildCustomizePanel();

            // 4. Dropdown Search, Virtualized Card Panel & Quick-Look Drawer
            _dropdownPanel = new SmoothPanel();
            _dropdownPanel.Size = new Size(DockW, PanelH);
            _dropdownPanel.BackColor = ColTransparent;
            _dropdownPanel.Visible = false;
            _dropdownPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                Color aura = string.IsNullOrEmpty(_activeCategory)
                    ? ColAccent
                    : FileIndexStore.GetCategoryMeta(_activeCategory).Accent;
                GraphicsHelper.DrawGlassSheet(e.Graphics, _dropdownPanel.Width, _dropdownPanel.Height, 22f, aura, Color.FromArgb(72, 76, 96));
            };

            _panelTitleLabel = new Label();
            _panelTitleLabel.Font = new Font("Segoe UI", 10.8f, FontStyle.Bold);
            _panelTitleLabel.ForeColor = ColText;
            _panelTitleLabel.BackColor = Color.Transparent;
            _panelTitleLabel.RightToLeft = L10n.Rtl;
            _panelTitleLabel.TextAlign = ContentAlignment.MiddleLeft;
            _panelTitleLabel.Size = new Size(230, 24);
            _panelTitleLabel.Location = new Point(L10n.IsEn ? 14 : (DockW - 244), 10);
            _dropdownPanel.Controls.Add(_panelTitleLabel);

            _panelHintLabel = new Label();
            _panelHintLabel.Font = new Font("Segoe UI", 8.3f, FontStyle.Regular);
            _panelHintLabel.ForeColor = ColMuted;
            _panelHintLabel.BackColor = Color.Transparent;
            _panelHintLabel.RightToLeft = L10n.Rtl;
            _panelHintLabel.TextAlign = ContentAlignment.MiddleRight;
            _panelHintLabel.Size = new Size(380, 24);
            _panelHintLabel.Location = new Point(L10n.IsEn ? (DockW - 394) : 14, 10);
            _dropdownPanel.Controls.Add(_panelHintLabel);

            _scopeToggleBtn = new PillButton();
            _scopeToggleBtn.Text = L10n.T("بحث: الفئة", "Scope: Tab");
            _scopeToggleBtn.Font = new Font("Segoe UI", 8.4f, FontStyle.Bold);
            _scopeToggleBtn.Size = new Size(94, 32);
            _scopeToggleBtn.Location = new Point(L10n.IsEn ? (DockW - 108) : 14, 40);
            _scopeToggleBtn.CornerRadius = 12;
            _scopeToggleBtn.Click += delegate
            {
                _searchAllCategories = !_searchAllCategories;
                _scopeToggleBtn.Text = _searchAllCategories
                    ? L10n.T("بحث: الكل ✦", "Scope: All ✦")
                    : L10n.T("بحث: الفئة", "Scope: Tab");
                _scopeToggleBtn.FillColor = _searchAllCategories ? Color.FromArgb(24, 48, 82) : ColPill;
                _scopeToggleBtn.BorderColor = _searchAllCategories ? ColAccent : ColBorder;
                _scopeToggleBtn.TextColor = _searchAllCategories ? Color.FromArgb(130, 200, 255) : ColText;
                _scopeToggleBtn.Invalidate();
                RebuildFilterChips();
                RenderList();
            };
            _dropdownPanel.Controls.Add(_scopeToggleBtn);

            SmoothPanel searchWrap = new SmoothPanel();
            searchWrap.Size = new Size(DockW - 130, 32);
            searchWrap.Location = new Point(L10n.IsEn ? 14 : 116, 40);
            searchWrap.BackColor = Color.Transparent;
            searchWrap.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                GraphicsHelper.FillAndStrokeRounded(e.Graphics, 0.5f, 0.5f, searchWrap.Width - 1.5f, searchWrap.Height - 1.5f, 12f, ColCard, ColBorder, 1f);
            };

            _clearSearchBtn = new Label();
            _clearSearchBtn.Text = "✕";
            _clearSearchBtn.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _clearSearchBtn.ForeColor = ColMuted;
            _clearSearchBtn.BackColor = ColCard;
            _clearSearchBtn.TextAlign = ContentAlignment.MiddleCenter;
            _clearSearchBtn.Size = new Size(22, 22);
            _clearSearchBtn.Location = new Point(L10n.IsEn ? (searchWrap.Width - 30) : 8, 5);
            _clearSearchBtn.Cursor = Cursors.Hand;
            _clearSearchBtn.Visible = false;
            _clearSearchBtn.Click += delegate { _searchBox.Text = ""; _searchBox.Focus(); };
            searchWrap.Controls.Add(_clearSearchBtn);

            Label searchIcon = new Label();
            searchIcon.Text = "🔍";
            searchIcon.Font = new Font("Segoe UI Emoji", 9.5f, FontStyle.Regular);
            searchIcon.ForeColor = ColMuted;
            searchIcon.BackColor = ColCard;
            searchIcon.TextAlign = ContentAlignment.MiddleCenter;
            searchIcon.Size = new Size(24, 22);
            searchIcon.Location = new Point(L10n.IsEn ? 8 : (searchWrap.Width - 30), 5);
            searchWrap.Controls.Add(searchIcon);

            _searchBox = new TextBox();
            _searchBox.BorderStyle = BorderStyle.None;
            _searchBox.BackColor = ColCard;
            _searchBox.ForeColor = ColText;
            _searchBox.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            _searchBox.RightToLeft = L10n.Rtl;
            _searchBox.Size = new Size(searchWrap.Width - 68, 20);
            _searchBox.Location = new Point(34, 7);
            _searchBox.TextChanged += delegate
            {
                bool hasText = _searchBox.Text.Length > 0;
                _searchPlaceholder.Visible = !hasText;
                _clearSearchBtn.Visible = hasText;
                if (_previewOverlay != null && _previewOverlay.Visible) CloseQuickLook();
                RenderList();
            };
            _searchBox.MouseDown += delegate { Activate(); _searchBox.Focus(); };
            searchWrap.Controls.Add(_searchBox);

            _searchPlaceholder = new Label();
            _searchPlaceholder.Text = L10n.T(
                "ابحث عن ملف، أو احسب معادلة (150*3.5)، أو اكتب > للأوامر السريعة...",
                "Search files, calculate (150*3.5), or type > for quick commands...");
            _searchPlaceholder.Font = new Font("Segoe UI", 8.4f, FontStyle.Regular);
            _searchPlaceholder.ForeColor = ColMuted;
            _searchPlaceholder.BackColor = ColCard;
            _searchPlaceholder.RightToLeft = L10n.Rtl;
            _searchPlaceholder.TextAlign = ContentAlignment.MiddleLeft;
            _searchPlaceholder.Size = new Size(searchWrap.Width - 70, 20);
            _searchPlaceholder.Location = new Point(34, 6);
            _searchPlaceholder.Cursor = Cursors.IBeam;
            _searchPlaceholder.Click += delegate { Activate(); _searchBox.Focus(); };
            searchWrap.Controls.Add(_searchPlaceholder);
            _searchPlaceholder.BringToFront();

            _dropdownPanel.Controls.Add(searchWrap);

            _filterBar = new FlowLayoutPanel();
            _filterBar.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            _filterBar.WrapContents = false;
            _filterBar.AutoScroll = false;
            _filterBar.BackColor = Color.Transparent;
            _filterBar.Size = new Size(DockW - 28, 28);
            _filterBar.Location = new Point(14, 78);
            _dropdownPanel.Controls.Add(_filterBar);

            _extFilterBar = new FlowLayoutPanel();
            _extFilterBar.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            _extFilterBar.WrapContents = false;
            _extFilterBar.AutoScroll = false;
            _extFilterBar.BackColor = Color.Transparent;
            _extFilterBar.Size = new Size(DockW - 28, 26);
            _extFilterBar.Location = new Point(14, 108);
            _extFilterBar.Visible = false;
            _dropdownPanel.Controls.Add(_extFilterBar);

            _cardList = new VirtualCardList();
            _cardList.Size = new Size(DockW - 28, 4 * VirtualCardList.ItemStride + 8);
            _cardList.Location = new Point(14, 114);
            _cardList.ItemLeftClicked += delegate(IndexedItem it) { ActivateCardItem(it); };
            _cardList.ItemRightClicked += delegate(IndexedItem it, Point screenPt)
            {
                _contextTargetItem = it;
                _collapseTimer.Stop();
                _itemMenu.Show(screenPt);
            };
            _cardList.ItemPreviewRequested += delegate(IndexedItem it) { OpenQuickLook(it); };
            _cardList.DragOutStateChanged += delegate(bool dragging)
            {
                _isDraggingOutCard = dragging;
                if (dragging)
                {
                    _collapseTimer.Stop();
                    Opacity = 0.36; // Translucent ghost dock while dragging file out so any window behind is visible!
                }
                else
                {
                    Opacity = 1.0;
                    _collapseTimer.Start();
                }
            };
            _dropdownPanel.Controls.Add(_cardList);

            BuildQuickLookOverlay();
            BuildNoteEditorOverlay();
            BuildVaultLockOverlay();
            RebuildFilterChips();

            Label footerLbl = new Label();
            footerLbl.Text = L10n.T(
                "اسحب أي بطاقة للخارج لإرسالها لأي برنامج  •  ↑↓ و Enter للتنقل  •  👁 أو F3 للمعاينة  •  يمين للخيارات",
                "Drag any card out to send to any app  •  ↑↓ & Enter to navigate  •  👁 or F3 Quick Look  •  Right-click menu");
            footerLbl.Font = new Font("Segoe UI", 7.8f, FontStyle.Regular);
            footerLbl.ForeColor = ColMuted;
            footerLbl.BackColor = Color.Transparent;
            footerLbl.RightToLeft = L10n.Rtl;
            footerLbl.TextAlign = ContentAlignment.MiddleLeft;
            footerLbl.Size = new Size(DockW - 28, 20);
            footerLbl.Location = new Point(14, PanelH - 26);
            _dropdownPanel.Controls.Add(footerLbl);

            AttachHoverRecursive(_dropdownPanel);
            Controls.Add(_dropdownPanel);
        }

        // -- Quick-Look Preview Drawer (Images, Text/Code, Clipboard & Files) --

        private void BuildQuickLookOverlay()
        {
            _previewOverlay = new SmoothPanel();
            _previewOverlay.Size = new Size(DockW - 28, PanelH - 114);
            _previewOverlay.Location = new Point(14, 80);
            _previewOverlay.BackColor = Color.FromArgb(18, 19, 27);
            _previewOverlay.Visible = false;
            _previewOverlay.Paint += delegate(object s, PaintEventArgs e)
            {
                Color aura = _previewItem != null
                    ? FileIndexStore.GetCategoryMeta(_previewItem.Category).Accent
                    : ColAccent;
                GraphicsHelper.DrawGlassSheet(e.Graphics, _previewOverlay.Width, _previewOverlay.Height, 16f, aura, Color.FromArgb(110, aura));
            };

            PillButton backBtn = new PillButton();
            backBtn.Text = L10n.T("← رجوع (Esc)", "← Back (Esc)");
            backBtn.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            backBtn.Size = new Size(96, 26);
            backBtn.Location = new Point(12, 10);
            backBtn.CornerRadius = 10;
            backBtn.Click += delegate { CloseQuickLook(); };
            _previewOverlay.Controls.Add(backBtn);

            _previewTitleLbl = new Label();
            _previewTitleLbl.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            _previewTitleLbl.ForeColor = ColText;
            _previewTitleLbl.BackColor = Color.Transparent;
            _previewTitleLbl.RightToLeft = L10n.Rtl;
            _previewTitleLbl.TextAlign = ContentAlignment.MiddleLeft;
            _previewTitleLbl.Size = new Size(_previewOverlay.Width - 128, 24);
            _previewTitleLbl.Location = new Point(114, 11);
            _previewOverlay.Controls.Add(_previewTitleLbl);

            _previewPicBox = new PictureBox();
            _previewPicBox.Size = new Size(_previewOverlay.Width - 28, 206);
            _previewPicBox.Location = new Point(14, 42);
            _previewPicBox.BackColor = Color.FromArgb(12, 13, 18);
            _previewPicBox.SizeMode = PictureBoxSizeMode.Zoom;
            _previewPicBox.Visible = false;
            _previewOverlay.Controls.Add(_previewPicBox);

            _previewTextBox = new TextBox();
            _previewTextBox.Multiline = true;
            _previewTextBox.ReadOnly = true;
            _previewTextBox.ScrollBars = ScrollBars.Vertical;
            _previewTextBox.BorderStyle = BorderStyle.None;
            _previewTextBox.BackColor = Color.FromArgb(14, 15, 22);
            _previewTextBox.ForeColor = Color.FromArgb(232, 236, 245);
            _previewTextBox.Font = new Font("Consolas", 9.2f, FontStyle.Regular);
            _previewTextBox.Size = new Size(_previewOverlay.Width - 28, 206);
            _previewTextBox.Location = new Point(14, 42);
            _previewTextBox.Visible = false;
            _previewOverlay.Controls.Add(_previewTextBox);

            _previewMetaLbl = new Label();
            _previewMetaLbl.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _previewMetaLbl.ForeColor = ColMuted;
            _previewMetaLbl.BackColor = Color.Transparent;
            _previewMetaLbl.RightToLeft = L10n.Rtl;
            _previewMetaLbl.TextAlign = ContentAlignment.MiddleLeft;
            _previewMetaLbl.Size = new Size(_previewOverlay.Width - 28, 36);
            _previewMetaLbl.Location = new Point(14, 254);
            _previewOverlay.Controls.Add(_previewMetaLbl);

            FlowLayoutPanel actionRow = new FlowLayoutPanel();
            actionRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            actionRow.WrapContents = false;
            actionRow.BackColor = Color.Transparent;
            actionRow.Size = new Size(_previewOverlay.Width - 28, 34);
            actionRow.Location = new Point(14, 296);

            _previewOpenBtn = new PillButton();
            _previewOpenBtn.Text = L10n.T("▶ فتح / نسخ", "▶ Open / Copy");
            _previewOpenBtn.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _previewOpenBtn.Size = new Size(112, 28);
            _previewOpenBtn.FillColor = Color.FromArgb(24, 52, 92);
            _previewOpenBtn.BorderColor = ColAccent;
            _previewOpenBtn.Click += delegate
            {
                if (_previewItem == null) return;
                if (_previewItem.ActionKind == CardActionKind.VaultItem) OpenVaultItemExternal(_previewItem);
                else ActivateCardItem(_previewItem);
            };
            actionRow.Controls.Add(_previewOpenBtn);

            _previewCopyBtn = new PillButton();
            _previewCopyBtn.Text = L10n.T("📎 نسخ مباشر", "📎 Direct Copy");
            _previewCopyBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _previewCopyBtn.Size = new Size(104, 28);
            _previewCopyBtn.Click += delegate { if (_previewItem != null) CopyItemDirectlyToClipboard(_previewItem); };
            actionRow.Controls.Add(_previewCopyBtn);

            _previewFolderBtn = new PillButton();
            _previewFolderBtn.Text = L10n.T("📂 فتح المجلد", "📂 Open Folder");
            _previewFolderBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _previewFolderBtn.Size = new Size(104, 28);
            _previewFolderBtn.Click += delegate
            {
                if (_previewItem == null) return;
                if (_previewItem.ActionKind == CardActionKind.VaultItem) RestoreVaultItem(_previewItem, true);
                else if (!_previewItem.Path.StartsWith("clip://") && !_previewItem.Path.StartsWith("note://") && !_previewItem.Path.StartsWith("vault://"))
                    RevealInExplorer(_previewItem.Path);
            };
            actionRow.Controls.Add(_previewFolderBtn);

            _previewPinBtn = new PillButton();
            _previewPinBtn.Text = L10n.T("📌 تثبيت", "📌 Pin");
            _previewPinBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _previewPinBtn.Size = new Size(88, 28);
            _previewPinBtn.Click += delegate
            {
                if (_previewItem != null && !string.IsNullOrEmpty(_previewItem.Path))
                {
                    bool pinned = _store.TogglePin(_previewItem.Path);
                    _previewPinBtn.Text = pinned ? L10n.T("📌 مثبّت ✓", "📌 Pinned ✓") : L10n.T("📌 تثبيت", "📌 Pin");
                    _previewPinBtn.Invalidate();
                    RenderList();
                }
            };
            actionRow.Controls.Add(_previewPinBtn);

            _previewShelfBtn = new PillButton();
            _previewShelfBtn.Text = L10n.T("🧲 للرف", "🧲 To Shelf");
            _previewShelfBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _previewShelfBtn.Size = new Size(86, 28);
            _previewShelfBtn.Click += delegate
            {
                if (_previewItem == null) return;
                if (_previewItem.ActionKind == CardActionKind.VaultItem)
                {
                    IndexedItem target = _previewItem;
                    if (MessageBox.Show(this, string.Format(L10n.T("هل تريد حذف «{0}» نهائياً من الخزنة؟", "Permanently delete \"{0}\" from the Vault?"), target.Name), "EyeDock Vault", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    {
                        _vault.DeleteEntry(target.Path);
                        ThumbnailProvider.ClearVaultCache();
                        CloseQuickLook();
                        UpdateCounts();
                        RenderList();
                        ShowFlashStatus(L10n.T("🗑 تم حذف العنصر من الخزنة", "🗑 Item deleted from Vault"), ColMuted);
                    }
                    return;
                }
                if (File.Exists(_previewItem.Path) || Directory.Exists(_previewItem.Path))
                {
                    _store.AddPathsToShelf(new string[] { _previewItem.Path });
                    UpdateCounts();
                    ShowFlashStatus(L10n.T("🧲 أُضيف إلى الرف السريع ✓", "🧲 Added to Drop Shelf ✓"), ColCyan);
                }
            };
            actionRow.Controls.Add(_previewShelfBtn);

            _previewOverlay.Controls.Add(actionRow);
            _dropdownPanel.Controls.Add(_previewOverlay);
            _previewOverlay.BringToFront();
        }

        private Bitmap ResolveVaultCardThumbnail(string vaultPath)
        {
            if (_vault == null || !_vault.IsUnlocked) return null;
            VaultEntry ve = _vault.GetEntryById(vaultPath);
            if (ve == null) return null;

            string ext = (Path.GetExtension(ve.Name) ?? "").ToLowerInvariant();
            if (ve.EntryKind == "IMAGE")
            {
                try
                {
                    byte[] imgBytes = _vault.DecryptEntryToMemory(ve.Id, 15 * 1024 * 1024);
                    if (imgBytes != null)
                    {
                        using (MemoryStream ms = new MemoryStream(imgBytes))
                        using (Image src = Image.FromStream(ms, false, false))
                        {
                            Bitmap thumb = new Bitmap(44, 44);
                            using (Graphics g = Graphics.FromImage(thumb))
                            {
                                g.SmoothingMode = SmoothingMode.HighQuality;
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.Clear(Color.Transparent);
                                using (GraphicsPath clip = GraphicsHelper.CreateRoundedRect(0.5f, 0.5f, 43f, 43f, 9f))
                                {
                                    g.SetClip(clip);
                                    double ratio = Math.Max(44.0 / src.Width, 44.0 / src.Height);
                                    int dw = (int)Math.Ceiling(src.Width * ratio);
                                    int dh = (int)Math.Ceiling(src.Height * ratio);
                                    g.DrawImage(src, (44 - dw) / 2, (44 - dh) / 2, dw, dh);
                                    g.ResetClip();
                                    using (Pen p = new Pen(Color.FromArgb(160, 16, 185, 129), 1.4f)) g.DrawPath(p, clip);
                                }
                                using (SolidBrush dot = new SolidBrush(Color.FromArgb(245, 16, 185, 129)))
                                {
                                    g.FillEllipse(dot, 31f, 31f, 11f, 11f);
                                }
                            }
                            Array.Clear(imgBytes, 0, imgBytes.Length);
                            return thumb;
                        }
                    }
                }
                catch { }
            }

            // Crisp color-coded file-type mini-badge for unlocked Vault entries!
            string tag = "FILE";
            Color accent = Color.FromArgb(16, 185, 129);
            if (ve.EntryKind == "DIR_ZIP") { tag = "DIR"; accent = Color.FromArgb(245, 158, 11); }
            else if (ve.EntryKind == "APP") { tag = "APP"; accent = Color.FromArgb(10, 132, 255); }
            else if (ext == ".pdf") { tag = "PDF"; accent = Color.FromArgb(239, 68, 68); }
            else if (ext == ".mp4" || ext == ".mkv" || ext == ".avi" || ext == ".mov" || ext == ".wmv" || ext == ".webm") { tag = "VID"; accent = Color.FromArgb(255, 55, 95); }
            else if (ext == ".mp3" || ext == ".wav" || ext == ".flac" || ext == ".m4a" || ext == ".ogg") { tag = "AUD"; accent = Color.FromArgb(48, 209, 88); }
            else if (ext == ".zip" || ext == ".rar" || ext == ".7z" || ext == ".tar") { tag = "ZIP"; accent = Color.FromArgb(234, 179, 8); }
            else if (ext == ".doc" || ext == ".docx" || ext == ".xls" || ext == ".xlsx" || ext == ".ppt" || ext == ".pptx") { tag = ext.TrimStart('.').ToUpperInvariant(); accent = Color.FromArgb(59, 130, 246); }
            else if (FileIndexStore.PreviewableTextExts.Contains(ext)) { tag = "TXT"; accent = Color.FromArgb(148, 163, 184); }
            else if (ext.Length > 1 && ext.Length <= 5) { tag = ext.TrimStart('.').ToUpperInvariant(); }

            Bitmap badge = new Bitmap(44, 44);
            using (Graphics g = Graphics.FromImage(badge))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                GraphicsHelper.FillAndStrokeRounded(g, 0.5f, 0.5f, 43f, 43f, 10f, Color.FromArgb(24, accent.R / 4, accent.G / 4, accent.B / 4), Color.FromArgb(150, accent), 1.2f);
                using (Font f = new Font("Segoe UI", tag.Length >= 4 ? 7.4f : 8.5f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, tag, f, new Rectangle(0, 6, 44, 24), accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(220, 16, 185, 129)))
                {
                    g.FillEllipse(dot, 32f, 32f, 8f, 8f);
                }
            }
            return badge;
        }

        private static string DecodeBytesSmart(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return "";
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            try { return new UTF8Encoding(false, true).GetString(bytes); }
            catch { return Encoding.GetEncoding(1256).GetString(bytes); }
        }

        private static string BuildZipListingText(byte[] zipBytes, bool isFolder)
        {
            StringBuilder sb = new StringBuilder();
            using (MemoryStream ms = new MemoryStream(zipBytes))
            using (ZipArchive za = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                int files = 0;
                long totalBytes = 0;
                sb.AppendLine(isFolder
                    ? L10n.T("📁 محتويات المجلد المشفّر داخل الخزنة:", "📁 Encrypted Folder Contents:")
                    : L10n.T("🗜 محتويات الأرشيف المضغوط (.zip):", "🗜 Archive (.zip) Contents:"));
                sb.AppendLine("────────────────────────────────────────");
                for (int i = 0; i < za.Entries.Count && i < 180; i++)
                {
                    ZipArchiveEntry ze = za.Entries[i];
                    if (string.IsNullOrEmpty(ze.Name))
                    {
                        sb.AppendLine("📂 " + ze.FullName);
                    }
                    else
                    {
                        files++;
                        totalBytes += ze.Length;
                        sb.AppendLine(string.Format("📄 {0}   ({1})", ze.FullName, FileIndexStore.FormatSize(ze.Length)));
                    }
                }
                if (za.Entries.Count > 180)
                    sb.AppendLine(string.Format(L10n.T("... و {0} عنصر آخر", "... and {0} more items"), za.Entries.Count - 180));
                sb.AppendLine("────────────────────────────────────────");
                sb.AppendLine(string.Format(L10n.T("الإجمالي: {0} ملف  •  {1}", "Total: {0} file(s)  •  {1}"), files, FileIndexStore.FormatSize(totalBytes)));
            }
            return sb.ToString();
        }

        private static string BuildOfficeDocPreviewText(byte[] docBytes, string ext)
        {
            StringBuilder sb = new StringBuilder();
            using (MemoryStream ms = new MemoryStream(docBytes))
            using (ZipArchive za = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                List<string> xmlEntries = new List<string>();
                if (ext == ".docx") xmlEntries.Add("word/document.xml");
                else if (ext == ".xlsx") xmlEntries.Add("xl/sharedStrings.xml");
                else if (ext == ".pptx")
                {
                    for (int i = 0; i < za.Entries.Count && xmlEntries.Count < 6; i++)
                    {
                        if (za.Entries[i].FullName.StartsWith("ppt/slides/slide", StringComparison.OrdinalIgnoreCase) &&
                            za.Entries[i].FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                            xmlEntries.Add(za.Entries[i].FullName);
                    }
                }

                for (int e = 0; e < xmlEntries.Count; e++)
                {
                    string targetNorm = xmlEntries[e].Replace('\\', '/');
                    ZipArchiveEntry ze = null;
                    for (int idx = 0; idx < za.Entries.Count; idx++)
                    {
                        string enNorm = (za.Entries[idx].FullName ?? "").Replace('\\', '/');
                        if (string.Equals(enNorm, targetNorm, StringComparison.OrdinalIgnoreCase))
                        {
                            ze = za.Entries[idx];
                            break;
                        }
                    }
                    if (ze == null) continue;
                    using (Stream s = ze.Open())
                    using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                    {
                        string xml = sr.ReadToEnd();
                        // Fast zero-regex readable text extraction between XML tags
                        xml = xml.Replace("</w:p>", "\r\n").Replace("</a:p>", "\r\n").Replace("</si>", "\r\n").Replace("<w:tab/>", "  ");
                        bool inTag = false;
                        int added = 0;
                        for (int k = 0; k < xml.Length && added < 8000; k++)
                        {
                            char c = xml[k];
                            if (c == '<') { inTag = true; continue; }
                            if (c == '>') { inTag = false; continue; }
                            if (!inTag) { sb.Append(c); added++; }
                        }
                        if (ext == ".pptx" && xmlEntries.Count > 1) sb.AppendLine("\r\n──────────");
                    }
                }
            }
            string txt = System.Net.WebUtility.HtmlDecode(sb.ToString()).Trim();
            return txt.Length > 0 ? txt : L10n.T("المستند لا يحتوي نصاً قابلاً للعرض السريع — اضغط «▶ فتح بالبرنامج» لعرضه كاملاً.", "No quick-preview text found — click 'Open in App' to view fully.");
        }

        private void OpenVaultItemExternal(IndexedItem item)
        {
            if (item == null) return;
            VaultEntry ve = _vault.GetEntryById(item.Path);
            if (ve == null) return;
            string tmpOut = _vault.DecryptEntryToTempFile(ve.Id);
            if (!string.IsNullOrEmpty(tmpOut))
            {
                OpenPath(tmpOut);
                ShowFlashStatus(L10n.T("🔓 فُكّ التشفير مؤقتاً بالبرنامج (يُمسح عند قفل الخزنة!)", "🔓 Opened decrypted copy (wiped on lock!)"), Color.FromArgb(16, 185, 129));
            }
        }

        private void OpenQuickLook(IndexedItem item)
        {
            if (item == null) return;
            _previewItem = item;
            DisposePreviewBitmap();

            _previewTitleLbl.Text = item.Name ?? "";
            bool isVault = (item.ActionKind == CardActionKind.VaultItem);
            if (_previewOpenBtn != null)
            {
                _previewOpenBtn.Text = isVault ? L10n.T("▶ فتح بالبرنامج", "▶ Open in App") : L10n.T("▶ فتح / نسخ", "▶ Open / Copy");
                _previewOpenBtn.Invalidate();
            }
            if (_previewCopyBtn != null)
            {
                _previewCopyBtn.Text = isVault ? L10n.T("📋 نسخ المحتوى", "📋 Copy Content") : L10n.T("📎 نسخ مباشر", "📎 Direct Copy");
                _previewCopyBtn.Invalidate();
            }
            if (_previewFolderBtn != null)
            {
                _previewFolderBtn.Text = isVault ? L10n.T("↩ استعادة...", "↩ Restore...") : L10n.T("📂 فتح المجلد", "📂 Open Folder");
                _previewFolderBtn.Invalidate();
            }
            if (_previewPinBtn != null)
            {
                _previewPinBtn.Visible = !isVault;
                if (!isVault)
                {
                    bool isPinned = !string.IsNullOrEmpty(item.Path) && _store.GetPinnedSnapshot().Contains(item.Path);
                    _previewPinBtn.Text = isPinned ? L10n.T("📌 مثبّت ✓", "📌 Pinned ✓") : L10n.T("📌 تثبيت", "📌 Pin");
                }
            }
            if (_previewShelfBtn != null)
            {
                _previewShelfBtn.Text = isVault ? L10n.T("🗑 حذف", "🗑 Delete") : L10n.T("🧲 للرف", "🧲 To Shelf");
                _previewShelfBtn.BorderColor = isVault ? Color.FromArgb(160, ColDanger.R, ColDanger.G, ColDanger.B) : ColBorder;
                _previewShelfBtn.TextColor = isVault ? Color.FromArgb(255, 165, 160) : ColText;
                _previewShelfBtn.Invalidate();
            }

            _previewPicBox.Visible = false;
            _previewTextBox.Visible = false;

            if (isVault)
            {
                VaultEntry ve = _vault.GetEntryById(item.Path);
                if (ve == null)
                {
                    _previewTextBox.Text = L10n.T("تعذّر قراءة العنصر (قد تكون الخزنة مقفلة).", "Could not read item (Vault may be locked).");
                    _previewTextBox.Visible = true;
                }
                else
                {
                    string ext = (Path.GetExtension(ve.Name) ?? "").ToLowerInvariant();
                    DateTime addedDt = new DateTime(ve.AddedUtcTicks, DateTimeKind.Utc).ToLocalTime();

                    if (ve.EntryKind == "IMAGE")
                    {
                        try
                        {
                            byte[] imgBytes = _vault.DecryptEntryToMemory(ve.Id, 50 * 1024 * 1024);
                            if (imgBytes != null)
                            {
                                using (MemoryStream ms = new MemoryStream(imgBytes))
                                using (Image srcImg = Image.FromStream(ms, false, false))
                                {
                                    _previewBitmap = new Bitmap(srcImg);
                                    _previewPicBox.Image = _previewBitmap;
                                    _previewPicBox.Visible = true;
                                    _previewMetaLbl.Text = string.Format(
                                        L10n.T("🔐 صورة مشفّرة (معاينة في الذاكرة فقط!)  •  {0} × {1} px  •  {2}\r\nأُضيفت: {3:yyyy-MM-dd HH:mm}",
                                               "🔐 Encrypted Image (memory-only!)  •  {0} × {1} px  •  {2}\r\nAdded: {3:yyyy-MM-dd HH:mm}"),
                                        srcImg.Width, srcImg.Height, FileIndexStore.FormatSize(ve.OriginalSize), addedDt);
                                }
                                Array.Clear(imgBytes, 0, imgBytes.Length);
                            }
                            else
                            {
                                _previewPicBox.Image = ThumbnailProvider.GetFallbackBadge("vault");
                                _previewPicBox.Visible = true;
                                _previewMetaLbl.Text = L10n.T("صورة كبيرة جداً — اضغط «▶ فتح بالبرنامج» لعرضها", "Large image — click 'Open in App' to view");
                            }
                        }
                        catch
                        {
                            _previewPicBox.Image = ThumbnailProvider.GetFallbackBadge("vault");
                            _previewPicBox.Visible = true;
                            _previewMetaLbl.Text = L10n.T("تعذّرت معاينة هذه الصورة (قد تكون صيغة غير مدعومة مثل HEIC/WEBP) — اضغط «▶ فتح بالبرنامج»", "Format not previewable inline — click 'Open in App'");
                        }
                    }
                    else if (FileIndexStore.PreviewableTextExts.Contains(ext))
                    {
                        try
                        {
                            byte[] txtBytes = _vault.DecryptEntryToMemory(ve.Id, 4 * 1024 * 1024);
                            if (txtBytes != null)
                            {
                                string text = DecodeBytesSmart(txtBytes);
                                _previewTextBox.Text = text.Length > 24000 ? text.Substring(0, 24000) + "\r\n..." : text;
                                Array.Clear(txtBytes, 0, txtBytes.Length);
                            }
                            else
                            {
                                _previewTextBox.Text = L10n.T("الملف كبير للمعاينة المباشرة — اضغط «▶ فتح بالبرنامج».", "File too large for inline preview — click 'Open in App'.");
                            }
                            _previewTextBox.Visible = true;
                            _previewMetaLbl.Text = string.Format(
                                L10n.T("🔐 ملف نصي مشفّر (معاينة في الذاكرة فقط!)  •  {0}  •  أُضيف: {1:yyyy-MM-dd HH:mm}",
                                       "🔐 Encrypted Text (memory-only!)  •  {0}  •  Added: {1:yyyy-MM-dd HH:mm}"),
                                FileIndexStore.FormatSize(ve.OriginalSize), addedDt);
                        }
                        catch
                        {
                            _previewTextBox.Text = L10n.T("تعذّرت قراءة الملف النصي المشفّر.", "Failed to read encrypted text file.");
                            _previewTextBox.Visible = true;
                        }
                    }
                    else if (ve.EntryKind == "DIR_ZIP" || ext == ".zip")
                    {
                        try
                        {
                            byte[] zBytes = _vault.DecryptEntryToMemory(ve.Id, 60 * 1024 * 1024);
                            if (zBytes != null)
                            {
                                _previewTextBox.Text = BuildZipListingText(zBytes, ve.EntryKind == "DIR_ZIP");
                                Array.Clear(zBytes, 0, zBytes.Length);
                            }
                            else
                            {
                                _previewTextBox.Text = L10n.T("الأرشيف كبير للمعاينة السريعة — اضغط «▶ فتح بالبرنامج» أو «↩ استعادة...».", "Archive too large for quick listing — click 'Open in App' or 'Restore...'.");
                            }
                            _previewTextBox.Visible = true;
                            _previewMetaLbl.Text = string.Format(
                                L10n.T("🔐 {0} مشفّر (AES-256)  •  الحجم: {1}  •  أُضيف: {2:yyyy-MM-dd HH:mm}",
                                       "🔐 Encrypted {0} (AES-256)  •  Size: {1}  •  Added: {2:yyyy-MM-dd HH:mm}"),
                                ve.EntryKind == "DIR_ZIP" ? L10n.T("مجلد", "Folder") : "ZIP",
                                FileIndexStore.FormatSize(ve.OriginalSize), addedDt);
                        }
                        catch
                        {
                            _previewTextBox.Text = L10n.T("تعذّر استعراض محتوى الأرشيف.", "Failed to list archive contents.");
                            _previewTextBox.Visible = true;
                        }
                    }
                    else if (ext == ".docx" || ext == ".xlsx" || ext == ".pptx")
                    {
                        try
                        {
                            byte[] oBytes = _vault.DecryptEntryToMemory(ve.Id, 30 * 1024 * 1024);
                            if (oBytes != null)
                            {
                                _previewTextBox.Text = BuildOfficeDocPreviewText(oBytes, ext);
                                Array.Clear(oBytes, 0, oBytes.Length);
                            }
                            else
                            {
                                _previewTextBox.Text = L10n.T("المستند كبير للمعاينة النصية — اضغط «▶ فتح بالبرنامج».", "Document too large — click 'Open in App'.");
                            }
                            _previewTextBox.Visible = true;
                            _previewMetaLbl.Text = string.Format(
                                L10n.T("🔐 مستند Office مشفّر (معاينة نصية في الذاكرة!)  •  {0}  •  {1:yyyy-MM-dd HH:mm}",
                                       "🔐 Encrypted Office Doc (memory-only preview!)  •  {0}  •  {1:yyyy-MM-dd HH:mm}"),
                                FileIndexStore.FormatSize(ve.OriginalSize), addedDt);
                        }
                        catch
                        {
                            _previewPicBox.Image = ThumbnailProvider.GetFallbackBadge("vault");
                            _previewPicBox.Visible = true;
                            _previewMetaLbl.Text = L10n.T("اضغط «▶ فتح بالبرنامج» لعرض المستند كاملاً", "Click 'Open in App' to view document");
                        }
                    }
                    else
                    {
                        // Real high-resolution Windows Shell preview thumbnail (video frame, PDF page 1, app icon!)
                        string shellTarget = string.IsNullOrEmpty(ve.BlobFileName)
                            ? ve.OriginalPath
                            : _vault.DecryptEntryToTempFile(ve.Id);
                        Bitmap shellPrev = !string.IsNullOrEmpty(shellTarget)
                            ? ThumbnailProvider.ExtractLargePreview(shellTarget, 256)
                            : null;
                        if (shellPrev != null)
                        {
                            _previewBitmap = shellPrev;
                            _previewPicBox.Image = _previewBitmap;
                        }
                        else
                        {
                            _previewPicBox.Image = ThumbnailProvider.GetFallbackBadge("vault");
                        }
                        _previewPicBox.Visible = true;
                        _previewMetaLbl.Text = string.Format(
                            L10n.T("🔐 عنصر مشفّر داخل الخزنة (AES-256)  •  الحجم: {0}  •  أُضيف: {1:yyyy-MM-dd HH:mm}\r\nاضغط «▶ فتح بالبرنامج» لتشغيله أو عرضه كاملاً (يُمسح عند قفل الخزنة!)",
                                   "🔐 AES-256 Vault Item  •  Size: {0}  •  Added: {1:yyyy-MM-dd HH:mm}\r\nClick 'Open in App' to launch full viewer (temp wiped on lock!)"),
                            FileIndexStore.FormatSize(ve.OriginalSize), addedDt);
                    }
                }
            }
            else if (item.ActionKind == CardActionKind.NoteItem)
            {
                string body = item.ExtraPayload ?? "";
                _previewTextBox.Text = body;
                _previewTextBox.Visible = true;
                int lines = body.Length == 0 ? 0 : body.Split('\n').Length;
                _previewMetaLbl.Text = string.Format(L10n.T("ملاحظات سريعة  •  {0} حرف  •  {1} سطر", "Quick Notes  •  {0} chars  •  {1} lines"), body.Length, lines);
            }
            else if (item.ActionKind == CardActionKind.ClipboardText ||
                item.ActionKind == CardActionKind.ClipboardLink ||
                item.ActionKind == CardActionKind.ClipboardColor)
            {
                string body = item.ExtraPayload ?? "";
                _previewTextBox.Text = body;
                _previewTextBox.Visible = true;
                int lines = body.Split('\n').Length;
                _previewMetaLbl.Text = string.Format(L10n.T("الحافظة الذكية  •  {0} حرف  •  {1} سطر", "Smart Clipboard  •  {0} chars  •  {1} lines"), body.Length, lines);
            }
            else if (item.Category == "images" && File.Exists(item.Path))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(item.Path);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    using (Image srcImg = Image.FromStream(ms, false, false))
                    {
                        int w = srcImg.Width;
                        int h = srcImg.Height;
                        _previewBitmap = new Bitmap(srcImg);
                        _previewPicBox.Image = _previewBitmap;
                        _previewPicBox.Visible = true;
                        DateTime dt = new FileInfo(item.Path).LastWriteTime;
                        _previewMetaLbl.Text = string.Format(L10n.T("الأبعاد: {0} × {1} px  •  الحجم: {2}  •  التعديل: {3:yyyy-MM-dd HH:mm}\r\n{4}", "Size: {0} × {1} px  •  File: {2}  •  Modified: {3:yyyy-MM-dd HH:mm}\r\n{4}"),
                            w, h, FileIndexStore.FormatSize(item.Size), dt, item.Path);
                    }
                }
                catch
                {
                    _previewPicBox.Image = ThumbnailProvider.GetOrExtract(item.Path, item.Category);
                    _previewPicBox.Visible = true;
                    _previewMetaLbl.Text = item.Path;
                }
            }
            else if (!string.IsNullOrEmpty(item.Path) && File.Exists(item.Path) &&
                     FileIndexStore.PreviewableTextExts.Contains(Path.GetExtension(item.Path) ?? ""))
            {
                try
                {
                    string snippet;
                    using (FileStream fs = new FileStream(item.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
                    {
                        char[] buf = new char[4096];
                        int read = sr.Read(buf, 0, buf.Length);
                        snippet = new string(buf, 0, read);
                    }
                    _previewTextBox.Text = snippet;
                    _previewTextBox.Visible = true;
                }
                catch
                {
                    _previewTextBox.Text = L10n.T("تعذّرت قراءة محتوى الملف النصي.", "Could not read text file contents.");
                    _previewTextBox.Visible = true;
                }
                _previewMetaLbl.Text = string.Format(L10n.T("الحجم: {0}  •  {1}", "Size: {0}  •  {1}"), FileIndexStore.FormatSize(item.Size), item.Path);
            }
            else
            {
                _previewPicBox.Image = ThumbnailProvider.GetOrExtract(item.Path, item.Category);
                _previewPicBox.Visible = true;
                string modified = File.Exists(item.Path)
                    ? new FileInfo(item.Path).LastWriteTime.ToString("yyyy-MM-dd HH:mm")
                    : L10n.T("تطبيق نظام", "System app");
                _previewMetaLbl.Text = string.Format(L10n.T("الحجم: {0}  •  آخر استخدام/تعديل: {1}  •  مرات الفتح: {2}\r\n{3}", "Size: {0}  •  Modified: {1}  •  Opens: {2}\r\n{3}"),
                    FileIndexStore.FormatSize(item.Size), modified, item.Usage, item.Path);
            }

            _previewOverlay.Visible = true;
            _previewOverlay.BringToFront();
            _previewOverlay.Invalidate();
        }

        private void CloseQuickLook()
        {
            if (_previewOverlay == null || !_previewOverlay.Visible) return;
            _previewOverlay.Visible = false;
            _previewPicBox.Image = null;
            DisposePreviewBitmap();
            _previewItem = null;
        }

        private void DisposePreviewBitmap()
        {
            if (_previewBitmap != null)
            {
                try { _previewBitmap.Dispose(); } catch { }
                _previewBitmap = null;
            }
        }

        // -- Simple Quick Notes Inline Editor Drawer --

        private void BuildNoteEditorOverlay()
        {
            Color noteGold = Color.FromArgb(234, 179, 8);
            _noteEditorOverlay = new SmoothPanel();
            _noteEditorOverlay.Size = new Size(DockW - 28, PanelH - 114);
            _noteEditorOverlay.Location = new Point(14, 80);
            _noteEditorOverlay.BackColor = Color.FromArgb(18, 19, 27);
            _noteEditorOverlay.Visible = false;
            _noteEditorOverlay.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.DrawGlassSheet(e.Graphics, _noteEditorOverlay.Width, _noteEditorOverlay.Height, 16f, noteGold, Color.FromArgb(120, noteGold));
            };

            PillButton backBtn = new PillButton();
            backBtn.Text = L10n.T("← رجوع (Esc)", "← Back (Esc)");
            backBtn.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            backBtn.Size = new Size(96, 26);
            backBtn.Location = new Point(12, 10);
            backBtn.CornerRadius = 10;
            backBtn.Click += delegate { CloseNoteEditor(); };
            _noteEditorOverlay.Controls.Add(backBtn);

            SmoothPanel titleWrap = new SmoothPanel();
            titleWrap.Size = new Size(_noteEditorOverlay.Width - 130, 28);
            titleWrap.Location = new Point(116, 9);
            titleWrap.BackColor = Color.Transparent;
            titleWrap.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.FillAndStrokeRounded(e.Graphics, 0.5f, 0.5f, titleWrap.Width - 1.5f, titleWrap.Height - 1.5f, 9f, Color.FromArgb(26, 28, 38), Color.FromArgb(80, noteGold), 1f);
            };

            _noteTitleBox = new TextBox();
            _noteTitleBox.BorderStyle = BorderStyle.None;
            _noteTitleBox.BackColor = Color.FromArgb(26, 28, 38);
            _noteTitleBox.ForeColor = ColText;
            _noteTitleBox.Font = new Font("Segoe UI", 9.6f, FontStyle.Bold);
            _noteTitleBox.RightToLeft = L10n.Rtl;
            _noteTitleBox.Size = new Size(titleWrap.Width - 18, 20);
            _noteTitleBox.Location = new Point(9, 5);
            titleWrap.Controls.Add(_noteTitleBox);
            _noteEditorOverlay.Controls.Add(titleWrap);

            _noteBodyBox = new TextBox();
            _noteBodyBox.Multiline = true;
            _noteBodyBox.AcceptsReturn = true;
            _noteBodyBox.ScrollBars = ScrollBars.Vertical;
            _noteBodyBox.BorderStyle = BorderStyle.FixedSingle;
            _noteBodyBox.BackColor = Color.FromArgb(14, 15, 22);
            _noteBodyBox.ForeColor = Color.FromArgb(240, 242, 248);
            _noteBodyBox.Font = new Font("Segoe UI", 9.6f, FontStyle.Regular);
            _noteBodyBox.RightToLeft = L10n.Rtl;
            _noteBodyBox.Size = new Size(_noteEditorOverlay.Width - 28, 214);
            _noteBodyBox.Location = new Point(14, 44);
            _noteBodyBox.TextChanged += delegate { UpdateNoteEditorMeta(); };
            _noteEditorOverlay.Controls.Add(_noteBodyBox);

            _noteMetaLbl = new Label();
            _noteMetaLbl.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
            _noteMetaLbl.ForeColor = ColMuted;
            _noteMetaLbl.BackColor = Color.Transparent;
            _noteMetaLbl.RightToLeft = L10n.Rtl;
            _noteMetaLbl.TextAlign = ContentAlignment.MiddleLeft;
            _noteMetaLbl.Size = new Size(_noteEditorOverlay.Width - 28, 20);
            _noteMetaLbl.Location = new Point(14, 264);
            _noteEditorOverlay.Controls.Add(_noteMetaLbl);

            FlowLayoutPanel noteActions = new FlowLayoutPanel();
            noteActions.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            noteActions.WrapContents = false;
            noteActions.BackColor = Color.Transparent;
            noteActions.Size = new Size(_noteEditorOverlay.Width - 28, 34);
            noteActions.Location = new Point(14, 292);

            PillButton saveBtn = new PillButton();
            saveBtn.Text = L10n.T("💾 حفظ (Ctrl+S)", "💾 Save (Ctrl+S)");
            saveBtn.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            saveBtn.Size = new Size(122, 29);
            saveBtn.FillColor = Color.FromArgb(52, 42, 14);
            saveBtn.BorderColor = noteGold;
            saveBtn.TextColor = Color.White;
            saveBtn.Click += delegate { SaveNoteFromEditor(); };
            noteActions.Controls.Add(saveBtn);

            PillButton copyBtn = new PillButton();
            copyBtn.Text = L10n.T("📋 نسخ النص", "📋 Copy Text");
            copyBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            copyBtn.Size = new Size(102, 29);
            copyBtn.Click += delegate
            {
                string txt = _noteBodyBox.Text ?? "";
                if (txt.Length == 0) txt = _noteTitleBox.Text ?? "";
                SafeSetClipboardText(txt);
                ShowFlashStatus(L10n.T("📋 تم نسخ الملاحظة ✓", "📋 Note copied ✓"), ColSuccess);
            };
            noteActions.Controls.Add(copyBtn);

            _notePinBtn = new PillButton();
            _notePinBtn.Text = L10n.T("📌 تثبيت", "📌 Pin");
            _notePinBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _notePinBtn.Size = new Size(92, 29);
            _notePinBtn.Click += delegate
            {
                if (string.IsNullOrEmpty(_editingNoteId)) SaveNoteFromEditor(false);
                if (!string.IsNullOrEmpty(_editingNoteId))
                {
                    bool pinned = _store.TogglePin(_editingNoteId);
                    _notePinBtn.Text = pinned ? L10n.T("📌 مثبّت ✓", "📌 Pinned ✓") : L10n.T("📌 تثبيت", "📌 Pin");
                    _notePinBtn.Invalidate();
                    RenderList();
                }
            };
            noteActions.Controls.Add(_notePinBtn);

            _noteDeleteBtn = new PillButton();
            _noteDeleteBtn.Text = L10n.T("🗑 حذف", "🗑 Delete");
            _noteDeleteBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            _noteDeleteBtn.Size = new Size(86, 29);
            _noteDeleteBtn.BorderColor = Color.FromArgb(140, ColDanger.R, ColDanger.G, ColDanger.B);
            _noteDeleteBtn.TextColor = Color.FromArgb(255, 160, 155);
            _noteDeleteBtn.Click += delegate
            {
                if (!string.IsNullOrEmpty(_editingNoteId))
                {
                    _store.RemoveNoteById(_editingNoteId);
                    UpdateCounts();
                    RenderList();
                    ShowFlashStatus(L10n.T("🗑 تم حذف الملاحظة", "🗑 Note deleted"), ColMuted);
                }
                CloseNoteEditor();
            };
            noteActions.Controls.Add(_noteDeleteBtn);

            _noteEditorOverlay.Controls.Add(noteActions);
            _dropdownPanel.Controls.Add(_noteEditorOverlay);
        }

        private void UpdateNoteEditorMeta()
        {
            if (_noteMetaLbl == null || _noteBodyBox == null) return;
            string body = _noteBodyBox.Text ?? "";
            int lines = body.Length == 0 ? 0 : body.Split('\n').Length;
            _noteMetaLbl.Text = string.Format(
                L10n.T("العنوان اختياري (يؤخذ تلقائياً من أول سطر)  •  {0} حرف  •  {1} سطر",
                       "Title optional (auto-filled from first line)  •  {0} chars  •  {1} lines"),
                body.Length, lines);
        }

        private void OpenNoteEditor(IndexedItem existing)
        {
            if (_noteEditorOverlay == null) return;
            CloseQuickLook();
            _collapseTimer.Stop();
            Opacity = 1.0;

            if (existing != null && !string.IsNullOrEmpty(existing.Path))
            {
                NoteEntry ne = _store.GetNoteById(existing.Path);
                _editingNoteId = ne != null ? ne.Id : existing.Path;
                _noteTitleBox.Text = ne != null ? (ne.Title ?? "") : (existing.Name ?? "");
                _noteBodyBox.Text = ne != null ? (ne.Content ?? "") : (existing.ExtraPayload ?? "");
                bool pinned = _store.GetPinnedSnapshot().Contains(_editingNoteId);
                _notePinBtn.Text = pinned ? L10n.T("📌 مثبّت ✓", "📌 Pinned ✓") : L10n.T("📌 تثبيت", "📌 Pin");
                _noteDeleteBtn.Visible = true;
            }
            else
            {
                _editingNoteId = null;
                _noteTitleBox.Text = "";
                _noteBodyBox.Text = "";
                _notePinBtn.Text = L10n.T("📌 تثبيت", "📌 Pin");
                _noteDeleteBtn.Visible = false;
            }

            UpdateNoteEditorMeta();
            _noteEditorOverlay.Visible = true;
            _noteEditorOverlay.BringToFront();
            _noteEditorOverlay.Invalidate();
            Activate();
            _noteBodyBox.Focus();
            _noteBodyBox.SelectionStart = _noteBodyBox.Text.Length;
        }

        private void SaveNoteFromEditor()
        {
            SaveNoteFromEditor(true);
        }

        private void SaveNoteFromEditor(bool closeAfter)
        {
            string title = (_noteTitleBox.Text ?? "").Trim();
            string body = (_noteBodyBox.Text ?? "").Trim();
            if (title.Length == 0 && body.Length == 0)
            {
                if (closeAfter) CloseNoteEditor();
                return;
            }

            if (string.IsNullOrEmpty(_editingNoteId))
            {
                NoteEntry created = _store.AddNote(title, body);
                _editingNoteId = created.Id;
                _noteDeleteBtn.Visible = true;
            }
            else
            {
                _store.UpdateNote(_editingNoteId, title, body);
            }

            UpdateCounts();
            RenderList();
            ShowFlashStatus(L10n.T("💾 تم حفظ الملاحظة ✓", "💾 Note saved ✓"), Color.FromArgb(234, 179, 8));
            if (closeAfter) CloseNoteEditor();
        }

        private void CloseNoteEditor()
        {
            if (_noteEditorOverlay == null || !_noteEditorOverlay.Visible) return;
            _noteEditorOverlay.Visible = false;
            _editingNoteId = null;
        }

        // -- Encrypted Personal Vault Inline Lock / Setup / Windows Recovery Panel --

        private void BuildVaultLockOverlay()
        {
            Color vaultEmerald = Color.FromArgb(16, 185, 129);
            _vaultLockOverlay = new SmoothPanel();
            _vaultLockOverlay.Size = new Size(DockW - 28, PanelH - 96);
            _vaultLockOverlay.Location = new Point(14, 80);
            _vaultLockOverlay.BackColor = Color.FromArgb(14, 18, 24);
            _vaultLockOverlay.Visible = false;
            _vaultLockOverlay.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.DrawGlassSheet(e.Graphics, _vaultLockOverlay.Width, _vaultLockOverlay.Height, 16f, vaultEmerald, Color.FromArgb(120, vaultEmerald));
            };

            int cx = _vaultLockOverlay.Width / 2;
            int boxW = 330;

            Label iconLbl = new Label();
            iconLbl.Text = "🔐";
            iconLbl.Font = new Font("Segoe UI Emoji", 28f, FontStyle.Regular);
            iconLbl.ForeColor = vaultEmerald;
            iconLbl.BackColor = Color.Transparent;
            iconLbl.TextAlign = ContentAlignment.MiddleCenter;
            iconLbl.Size = new Size(80, 52);
            iconLbl.Location = new Point(cx - 40, 26);
            _vaultLockOverlay.Controls.Add(iconLbl);

            _vaultTitleLbl = new Label();
            _vaultTitleLbl.Font = new Font("Segoe UI", 12.2f, FontStyle.Bold);
            _vaultTitleLbl.ForeColor = ColText;
            _vaultTitleLbl.BackColor = Color.Transparent;
            _vaultTitleLbl.RightToLeft = L10n.Rtl;
            _vaultTitleLbl.TextAlign = ContentAlignment.MiddleCenter;
            _vaultTitleLbl.Size = new Size(_vaultLockOverlay.Width - 40, 26);
            _vaultTitleLbl.Location = new Point(20, 82);
            _vaultLockOverlay.Controls.Add(_vaultTitleLbl);

            _vaultDescLbl = new Label();
            _vaultDescLbl.Font = new Font("Segoe UI", 8.6f, FontStyle.Regular);
            _vaultDescLbl.ForeColor = ColMuted;
            _vaultDescLbl.BackColor = Color.Transparent;
            _vaultDescLbl.RightToLeft = L10n.Rtl;
            _vaultDescLbl.TextAlign = ContentAlignment.MiddleCenter;
            _vaultDescLbl.Size = new Size(_vaultLockOverlay.Width - 60, 38);
            _vaultDescLbl.Location = new Point(30, 110);
            _vaultLockOverlay.Controls.Add(_vaultDescLbl);

            SmoothPanel passWrap = new SmoothPanel();
            passWrap.Size = new Size(boxW, 34);
            passWrap.Location = new Point(cx - boxW / 2, 156);
            passWrap.BackColor = Color.Transparent;
            passWrap.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.FillAndStrokeRounded(e.Graphics, 0.5f, 0.5f, passWrap.Width - 1.5f, passWrap.Height - 1.5f, 10f, Color.FromArgb(24, 28, 38), Color.FromArgb(130, vaultEmerald), 1.1f);
            };

            _vaultPassBox = new TextBox();
            _vaultPassBox.BorderStyle = BorderStyle.None;
            _vaultPassBox.BackColor = Color.FromArgb(24, 28, 38);
            _vaultPassBox.ForeColor = ColText;
            _vaultPassBox.Font = new Font("Segoe UI", 10.2f, FontStyle.Bold);
            _vaultPassBox.UseSystemPasswordChar = true;
            _vaultPassBox.RightToLeft = L10n.Rtl;
            _vaultPassBox.Size = new Size(boxW - 52, 22);
            _vaultPassBox.Location = new Point(12, 7);
            _vaultPassBox.GotFocus += delegate { _collapseTimer.Stop(); };
            passWrap.Controls.Add(_vaultPassBox);

            _vaultShowPwdBtn = new PillButton();
            _vaultShowPwdBtn.Text = "👁";
            _vaultShowPwdBtn.Font = new Font("Segoe UI Emoji", 8.5f, FontStyle.Regular);
            _vaultShowPwdBtn.Size = new Size(32, 24);
            _vaultShowPwdBtn.Location = new Point(boxW - 38, 5);
            _vaultShowPwdBtn.CornerRadius = 7;
            _vaultShowPwdBtn.Click += delegate
            {
                _vaultPwdShown = !_vaultPwdShown;
                _vaultPassBox.UseSystemPasswordChar = !_vaultPwdShown;
                if (_vaultConfirmBox != null) _vaultConfirmBox.UseSystemPasswordChar = !_vaultPwdShown;
            };
            passWrap.Controls.Add(_vaultShowPwdBtn);
            _vaultLockOverlay.Controls.Add(passWrap);

            _vaultConfirmWrap = new SmoothPanel();
            _vaultConfirmWrap.Size = new Size(boxW, 34);
            _vaultConfirmWrap.Location = new Point(cx - boxW / 2, 198);
            _vaultConfirmWrap.BackColor = Color.Transparent;
            _vaultConfirmWrap.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.FillAndStrokeRounded(e.Graphics, 0.5f, 0.5f, _vaultConfirmWrap.Width - 1.5f, _vaultConfirmWrap.Height - 1.5f, 10f, Color.FromArgb(24, 28, 38), Color.FromArgb(95, vaultEmerald), 1.0f);
            };

            _vaultConfirmBox = new TextBox();
            _vaultConfirmBox.BorderStyle = BorderStyle.None;
            _vaultConfirmBox.BackColor = Color.FromArgb(24, 28, 38);
            _vaultConfirmBox.ForeColor = ColText;
            _vaultConfirmBox.Font = new Font("Segoe UI", 10.2f, FontStyle.Bold);
            _vaultConfirmBox.UseSystemPasswordChar = true;
            _vaultConfirmBox.RightToLeft = L10n.Rtl;
            _vaultConfirmBox.Size = new Size(boxW - 24, 22);
            _vaultConfirmBox.Location = new Point(12, 7);
            _vaultConfirmBox.GotFocus += delegate { _collapseTimer.Stop(); };
            _vaultConfirmWrap.Controls.Add(_vaultConfirmBox);
            _vaultLockOverlay.Controls.Add(_vaultConfirmWrap);

            _vaultErrLbl = new Label();
            _vaultErrLbl.Font = new Font("Segoe UI", 8.4f, FontStyle.Bold);
            _vaultErrLbl.ForeColor = Color.FromArgb(255, 118, 112);
            _vaultErrLbl.BackColor = Color.Transparent;
            _vaultErrLbl.RightToLeft = L10n.Rtl;
            _vaultErrLbl.TextAlign = ContentAlignment.MiddleCenter;
            _vaultErrLbl.Size = new Size(_vaultLockOverlay.Width - 40, 22);
            _vaultErrLbl.Location = new Point(20, 238);
            _vaultLockOverlay.Controls.Add(_vaultErrLbl);

            _vaultPrimaryBtn = new PillButton();
            _vaultPrimaryBtn.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            _vaultPrimaryBtn.Size = new Size(216, 36);
            _vaultPrimaryBtn.Location = new Point(cx - 108, 266);
            _vaultPrimaryBtn.CornerRadius = 12;
            _vaultPrimaryBtn.FillColor = Color.FromArgb(16, 72, 54);
            _vaultPrimaryBtn.BorderColor = vaultEmerald;
            _vaultPrimaryBtn.TextColor = Color.White;
            _vaultPrimaryBtn.Click += delegate { SubmitVaultPasswordAction(); };
            _vaultLockOverlay.Controls.Add(_vaultPrimaryBtn);

            _vaultForgotBtn = new PillButton();
            string forgotTxt = L10n.T("🔑 نسيت كلمة السر؟ (فتح بحساب ويندوز / PIN)", "🔑 Forgot Password? (Unlock w/ Windows / PIN)");
            _vaultForgotBtn.Text = forgotTxt;
            _vaultForgotBtn.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
            int forgotW = Math.Max(360, TextRenderer.MeasureText(forgotTxt, _vaultForgotBtn.Font).Width + 34);
            forgotW = Math.Min(_vaultLockOverlay.Width - 28, forgotW);
            _vaultForgotBtn.Size = new Size(forgotW, 32);
            _vaultForgotBtn.Location = new Point(cx - forgotW / 2, 310);
            _vaultForgotBtn.CornerRadius = 10;
            _vaultForgotBtn.FillColor = Color.FromArgb(26, 32, 46);
            _vaultForgotBtn.BorderColor = ColAccent;
            _vaultForgotBtn.TextColor = Color.FromArgb(168, 214, 255);
            _vaultForgotBtn.Click += delegate { OnVaultForgotPasswordClick(); };
            _vaultLockOverlay.Controls.Add(_vaultForgotBtn);

            _vaultSkipResetBtn = new PillButton();
            _vaultSkipResetBtn.Text = L10n.T("تخطّي وفتح الخزنة الآن ←", "Skip & Open Vault Now →");
            _vaultSkipResetBtn.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            _vaultSkipResetBtn.Size = new Size(210, 28);
            _vaultSkipResetBtn.Location = new Point(cx - 105, 310);
            _vaultSkipResetBtn.CornerRadius = 10;
            _vaultSkipResetBtn.Visible = false;
            _vaultSkipResetBtn.Click += delegate
            {
                _vaultLockOverlay.Visible = false;
                UpdateCounts();
                RebuildFilterChips();
                RenderList();
            };
            _vaultLockOverlay.Controls.Add(_vaultSkipResetBtn);

            _dropdownPanel.Controls.Add(_vaultLockOverlay);
        }

        private void ShowVaultLockOverlay(int mode)
        {
            if (_vaultLockOverlay == null) return;
            CloseQuickLook();
            CloseNoteEditor();
            _vaultUiMode = mode;
            _vaultPwdShown = false;
            _vaultPassBox.UseSystemPasswordChar = true;
            _vaultConfirmBox.UseSystemPasswordChar = true;
            _vaultPassBox.Text = "";
            _vaultConfirmBox.Text = "";
            _vaultErrLbl.Text = "";

            if (mode == 0)
            {
                _vaultTitleLbl.Text = L10n.T("إنشاء كلمة سر للخزنة الخاصة", "Create Your Private Vault Password");
                _vaultDescLbl.Text = L10n.T(
                    "احفظ ملفاتك وصورك وتطبيقاتك مشفّرة (AES-256).\r\nأدخل كلمة السر الجديدة ثم أعد كتابتها بالأسفل (4 أحرف على الأقل).",
                    "Protect files, photos & apps with AES-256 encryption.\r\nEnter & confirm your new password below (min 4 characters).");
                _vaultConfirmWrap.Visible = true;
                _vaultPrimaryBtn.Text = L10n.T("✨ إنشاء وفتح الخزنة", "✨ Create & Unlock Vault");
                _vaultForgotBtn.Visible = false;
                _vaultSkipResetBtn.Visible = false;
            }
            else if (mode == 1)
            {
                _vaultTitleLbl.Text = L10n.T("الخزنة مقفلة", "Vault is Locked");
                _vaultDescLbl.Text = L10n.T(
                    "أدخل كلمة سر الخزنة لعرض ملفاتك وصورك وتطبيقاتك المحمية.",
                    "Enter your Vault password to access protected files, photos & apps.");
                _vaultConfirmWrap.Visible = false;
                _vaultPrimaryBtn.Text = L10n.T("🔓 فتح الخزنة", "🔓 Unlock Vault");
                _vaultForgotBtn.Visible = true;
                _vaultSkipResetBtn.Visible = false;
            }
            else
            {
                _vaultTitleLbl.Text = L10n.T("تعيين كلمة سر جديدة للخزنة", "Set a New Vault Password");
                _vaultDescLbl.Text = L10n.T(
                    "✅ تم التحقق من حساب ويندوز بنجاح!\r\nيمكنك تعيين كلمة سر جديدة للخزنة أو التخطّي لفتح واستعادة ملفاتك مباشرةً.",
                    "✅ Windows account verified!\r\nSet a new Vault password below, or skip to open & restore your files.");
                _vaultConfirmWrap.Visible = true;
                _vaultPrimaryBtn.Text = L10n.T("💾 حفظ الكلمة الجديدة", "💾 Save New Password");
                _vaultForgotBtn.Visible = false;
                _vaultSkipResetBtn.Visible = true;
            }

            _vaultLockOverlay.Visible = true;
            _vaultLockOverlay.BringToFront();
            _vaultLockOverlay.Invalidate();
            _collapseTimer.Stop();
            Activate();
            _vaultPassBox.Focus();
        }

        private void SubmitVaultPasswordAction()
        {
            string p1 = _vaultPassBox.Text ?? "";
            string p2 = _vaultConfirmBox.Text ?? "";
            _vaultErrLbl.ForeColor = Color.FromArgb(255, 118, 112);

            if (_vaultUiMode == 1)
            {
                if (p1.Length == 0)
                {
                    _vaultErrLbl.Text = L10n.T("أدخل كلمة السر أولاً.", "Please enter your password.");
                    return;
                }
                if (_vault.UnlockWithPassword(p1))
                {
                    _vaultPassBox.Text = "";
                    _vaultLockOverlay.Visible = false;
                    UpdateCounts();
                    RebuildFilterChips();
                    RenderList();
                    ShowFlashStatus(L10n.T("🔓 تم فتح الخزنة بنجاح ✓", "🔓 Vault unlocked ✓"), Color.FromArgb(16, 185, 129));
                    ProcessPendingVaultMove();
                }
                else
                {
                    _vaultErrLbl.Text = L10n.T("❌ كلمة السر غير صحيحة — حاول مجدداً أو استخدم استعادة ويندوز.", "❌ Incorrect password — try again or recover with Windows.");
                    _vaultPassBox.SelectAll();
                }
                return;
            }

            if (p1.Length < 4)
            {
                _vaultErrLbl.Text = L10n.T("يجب أن تكون كلمة السر 4 أحرف على الأقل.", "Password must be at least 4 characters.");
                return;
            }
            if (!string.Equals(p1, p2, StringComparison.Ordinal))
            {
                _vaultErrLbl.Text = L10n.T("❌ كلمتا السر غير متطابقتين.", "❌ Passwords do not match.");
                return;
            }

            bool ok = (_vaultUiMode == 0) ? _vault.SetupNewVault(p1) : _vault.ChangePassword(p1);
            if (ok)
            {
                _vaultPassBox.Text = "";
                _vaultConfirmBox.Text = "";
                _vaultLockOverlay.Visible = false;
                UpdateCounts();
                RebuildFilterChips();
                RenderList();
                ShowFlashStatus(
                    _vaultUiMode == 0
                        ? L10n.T("🔐 تم إنشاء الخزنة وتأمينها بنجاح! ✓", "🔐 Vault created & secured! ✓")
                        : L10n.T("🔑 تم تغيير كلمة سر الخزنة بنجاح! ✓", "🔑 Vault password updated! ✓"),
                    Color.FromArgb(16, 185, 129));
                ProcessPendingVaultMove();
            }
            else
            {
                _vaultErrLbl.Text = L10n.T("تعذّر حفظ كلمة السر.", "Could not save password.");
            }
        }

        private void OnVaultForgotPasswordClick()
        {
            _collapseTimer.Stop();
            _vaultErrLbl.ForeColor = Color.FromArgb(148, 214, 255);
            _vaultErrLbl.Text = L10n.T("🔐 جاري فتح نافذة التحقق من ويندوز (PIN / كلمة المرور)...", "🔐 Opening Windows verification prompt...");
            _vaultErrLbl.Refresh();
            string err;
            bool verified = false;
            bool wasTop = TopMost;
            try
            {
                // Release TopMost temporarily so the native Windows Security prompt is always clearly in front
                TopMost = false;
                if (_eyeOverlay != null && !_eyeOverlay.IsDisposed) _eyeOverlay.TopMost = false;
                verified = _vault.VerifyCurrentWindowsPasswordAndUnlock(Handle, out err);
            }
            finally
            {
                TopMost = wasTop;
                if (_eyeOverlay != null && !_eyeOverlay.IsDisposed) _eyeOverlay.TopMost = true;
            }

            if (verified)
            {
                _vaultPassBox.Text = "";
                _vaultConfirmBox.Text = "";
                _vaultErrLbl.Text = "";
                _vaultLockOverlay.Visible = false;
                _expanded = true;
                _customizeOpen = false;
                _activeCategory = "vault";
                Opacity = 1.0;
                UpdateCounts();
                RebuildFilterChips();
                UpdateLayoutBounds();
                RenderList();
                Activate();
                ShowFlashStatus(
                    L10n.T("🔓 تم التحقق من كلمة مرور ويندوز وفتح الخزنة! ✓ (لتغيير كلمة السر اضغط 🔑)",
                           "🔓 Windows verified — Vault opened! ✓ (Change password anytime via 🔑)"),
                    Color.FromArgb(16, 185, 129));
                ProcessPendingVaultMove();
            }
            else if (!string.IsNullOrEmpty(err))
            {
                _vaultErrLbl.ForeColor = Color.FromArgb(255, 118, 112);
                _vaultErrLbl.Text = err;
            }
        }

        private void LockVaultAndRefresh()
        {
            _pendingVaultMovePaths = null;
            _vault.LockVault();
            ThumbnailProvider.ClearVaultCache();
            CloseQuickLook();
            UpdateCounts();
            if (_expanded && _activeCategory == "vault")
            {
                RebuildFilterChips();
                ShowVaultLockOverlay(_vault.IsConfigured ? 1 : 0);
            }
            ShowFlashStatus(L10n.T("🔒 تم قفل الخزنة ومسح الملفات المؤقتة", "🔒 Vault locked & temp files wiped"), Color.FromArgb(16, 185, 129));
        }

        private void OnWindowsSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock && _vault != null && _vault.IsUnlocked)
            {
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) LockVaultAndRefresh(); });
                    else
                        _vault.LockVault();
                }
                catch { _vault.LockVault(); }
            }
        }

        private void ProcessPendingVaultMove()
        {
            if (_pendingVaultMovePaths == null || _pendingVaultMovePaths.Length == 0 || !_vault.IsUnlocked) return;
            string[] toMove = _pendingVaultMovePaths;
            _pendingVaultMovePaths = null;
            AddPathsToVaultWithFeedback(toMove, true);
        }

        private void SendItemToVaultFromCard(IndexedItem target)
        {
            if (target == null || string.IsNullOrEmpty(target.Path)) return;
            if (!_vault.IsUnlocked)
            {
                _pendingVaultMovePaths = new string[] { target.Path };
                ExpandBar();
                ShowCategory("vault");
                ShowFlashStatus(L10n.T("🔐 افتح الخزنة لإتمام نقل الملف إليها!", "🔐 Unlock Vault to complete moving this item!"), Color.FromArgb(245, 158, 11));
                return;
            }
            string err;
            bool deleted;
            bool wasDir = Directory.Exists(target.Path);
            if (_vault.AddPath(target.Path, target.Name, true, out err, out deleted))
            {
                if (deleted)
                {
                    _store.PurgePathCompletely(target.Path, wasDir);
                }
                UpdateCounts();
                if (_activeCategory == "vault" || deleted) RenderList();
                ShowFlashStatus(
                    deleted
                        ? string.Format(L10n.T("🔐 تم نقل وتشفير «{0}» إلى الخزنة ✓", "🔐 Moved & encrypted \"{0}\" to Vault ✓"), target.Name)
                        : string.Format(L10n.T("🔐 حُفظ «{0}» في الخزنة ({1})", "🔐 Saved \"{0}\" in Vault ({1})"), target.Name, err),
                    deleted ? Color.FromArgb(16, 185, 129) : Color.FromArgb(245, 158, 11));
            }
            else
            {
                ShowFlashStatus(L10n.T("فشل النقل للخزنة: ", "Vault move failed: ") + err, ColDanger);
            }
        }

        private void AddPathsToVaultWithFeedback(string[] paths)
        {
            AddPathsToVaultWithFeedback(paths, _vault.MoveOriginalOnAdd);
        }

        private void AddPathsToVaultWithFeedback(string[] paths, bool forceMove)
        {
            if (paths == null || paths.Length == 0) return;
            int added = 0;
            int moved = 0;
            string lastWarn = "";
            string lastErr = "";
            for (int i = 0; i < paths.Length; i++)
            {
                string err;
                bool deleted;
                bool wasDir = Directory.Exists(paths[i]);
                if (_vault.AddPath(paths[i], null, forceMove, out err, out deleted))
                {
                    added++;
                    if (deleted)
                    {
                        moved++;
                        _store.PurgePathCompletely(paths[i], wasDir);
                    }
                    else if (!string.IsNullOrEmpty(err))
                    {
                        lastWarn = err;
                    }
                }
                else lastErr = err;
            }
            if (added > 0)
            {
                UpdateCounts();
                TriggerBlink();
                RenderList();
                if (forceMove && moved == added)
                    ShowFlashStatus(string.Format(L10n.T("🔐 تم نقل وتشفير {0} عنصر داخل الخزنة ✓", "🔐 Moved & encrypted {0} item(s) to Vault ✓"), moved), Color.FromArgb(16, 185, 129));
                else if (!string.IsNullOrEmpty(lastWarn))
                    ShowFlashStatus(lastWarn, Color.FromArgb(245, 158, 11));
                else
                    ShowFlashStatus(string.Format(L10n.T("🔐 تم تشفير وحفظ {0} عنصر داخل الخزنة ✓", "🔐 Encrypted & saved {0} item(s) to Vault ✓"), added), Color.FromArgb(16, 185, 129));
            }
            else if (lastErr.Length > 0)
            {
                ShowFlashStatus(lastErr, ColDanger);
            }
        }

        private void RestoreVaultItem(IndexedItem item, bool pickDestination)
        {
            VaultEntry ve = _vault.GetEntryById(item.Path);
            if (ve == null) return;
            string dest = ve.OriginalPath;

            if (pickDestination || string.IsNullOrEmpty(dest) || (ve.EntryKind == "APP" && string.IsNullOrEmpty(ve.BlobFileName)))
            {
                if (string.IsNullOrEmpty(ve.BlobFileName))
                {
                    _vault.DeleteEntry(ve.Id);
                    UpdateCounts();
                    RenderList();
                    return;
                }
                _collapseTimer.Stop();
                if (ve.EntryKind == "DIR_ZIP")
                {
                    using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                    {
                        fbd.Description = L10n.T("اختر مجلداً لاستعادة المجلد المشفّر إليه", "Choose a folder to restore into");
                        if (fbd.ShowDialog(this) != DialogResult.OK) return;
                        dest = Path.Combine(fbd.SelectedPath, ve.Name);
                    }
                }
                else
                {
                    using (SaveFileDialog sfd = new SaveFileDialog())
                    {
                        sfd.FileName = ve.Name;
                        sfd.Title = L10n.T("اختر مكان استعادة الملف", "Choose restore destination");
                        if (sfd.ShowDialog(this) != DialogResult.OK) return;
                        dest = sfd.FileName;
                    }
                }
            }

            string err;
            if (_vault.RestoreEntryToPath(ve.Id, dest, false, out err))
            {
                ShowFlashStatus(string.Format(L10n.T("↩ تمت استعادة «{0}» بنجاح ✓", "↩ Restored \"{0}\" ✓"), ve.Name), Color.FromArgb(16, 185, 129));
            }
            else
            {
                ShowFlashStatus(L10n.T("فشل الاستعادة: ", "Restore failed: ") + err, ColDanger);
            }
        }

        private void RestoreAllVaultItems()
        {
            if (!_vault.IsUnlocked) return;
            List<IndexedItem> all = _vault.QueryVaultItems("");
            if (all.Count == 0) return;

            _collapseTimer.Stop();
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = L10n.T("اختر مجلداً لاستعادة جميع ملفات الخزنة إليه", "Choose a folder to restore all Vault files into");
                if (fbd.ShowDialog(this) != DialogResult.OK) return;

                int okCount = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    VaultEntry ve = _vault.GetEntryById(all[i].Path);
                    if (ve == null || string.IsNullOrEmpty(ve.BlobFileName)) continue;
                    string dst = Path.Combine(fbd.SelectedPath, ve.Name);
                    string err;
                    if (_vault.RestoreEntryToPath(ve.Id, dst, false, out err)) okCount++;
                }
                ShowFlashStatus(string.Format(L10n.T("↩ تمت استعادة {0} ملف بنجاح ✓", "↩ Restored {0} file(s) ✓"), okCount), Color.FromArgb(16, 185, 129));
            }
        }

        // -- Customization Studio v6.2 (22 Ultra-HD Eyes + 1/2 Pair Mode + Macro Zoom + 6 Sizes + Dynamic CPU Guard) --

        private void BuildCustomizePanel()
        {
            _customizePanel = new SmoothPanel();
            _customizePanel.Size = new Size(DockW, CustomizeH);
            _customizePanel.BackColor = ColTransparent;
            _customizePanel.Visible = false;
            _customizePanel.Paint += delegate(object s, PaintEventArgs e)
            {
                GraphicsHelper.DrawGlassSheet(e.Graphics, _customizePanel.Width, _customizePanel.Height, 22f, Color.FromArgb(_eyeSettings.ColorArgb), Color.FromArgb(145, Color.FromArgb(_eyeSettings.ColorArgb)));
            };

            PillButton doneBtn = new PillButton();
            doneBtn.Text = L10n.T("تم ✓", "Done ✓");
            doneBtn.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            doneBtn.Size = new Size(58, 24);
            doneBtn.Location = new Point(14, 10);
            doneBtn.CornerRadius = 10;
            doneBtn.FillColor = Color.FromArgb(28, 56, 38);
            doneBtn.BorderColor = ColSuccess;
            doneBtn.TextColor = Color.White;
            doneBtn.Click += delegate { CloseCustomizePanel(); };
            _customizePanel.Controls.Add(doneBtn);

            _studioModeBtns.Clear();
            Font modeFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            string facesTabLbl = string.Format(L10n.T("👤 الوجوه ({0})", "👤 Faces ({0})"), _store.GetCustomFaces().Count);
            string headsTabLbl = L10n.T("🐾 الرؤوس (34)", "🐾 Heads (34)");
            string eyesTabLbl = L10n.T("👁 العيون (22)", "👁 Eyes (22)");
            int fTabW = TextRenderer.MeasureText(facesTabLbl, modeFont).Width + 14;
            int hTabW = TextRenderer.MeasureText(headsTabLbl, modeFont).Width + 14;
            int eTabW = TextRenderer.MeasureText(eyesTabLbl, modeFont).Width + 14;

            PillButton facesTabBtn = new PillButton();
            facesTabBtn.Text = facesTabLbl;
            facesTabBtn.Font = modeFont;
            facesTabBtn.Size = new Size(fTabW, 24);
            facesTabBtn.Location = new Point(78, 10);
            facesTabBtn.CornerRadius = 10;
            facesTabBtn.Tag = "faces";
            facesTabBtn.Click += delegate { ApplyAvatarMode("faces"); };
            _studioModeBtns.Add(facesTabBtn);
            _customizePanel.Controls.Add(facesTabBtn);

            PillButton headsTabBtn = new PillButton();
            headsTabBtn.Text = headsTabLbl;
            headsTabBtn.Font = modeFont;
            headsTabBtn.Size = new Size(hTabW, 24);
            headsTabBtn.Location = new Point(78 + fTabW + 5, 10);
            headsTabBtn.CornerRadius = 10;
            headsTabBtn.Tag = "heads";
            headsTabBtn.Click += delegate { ApplyAvatarMode("heads"); };
            _studioModeBtns.Add(headsTabBtn);
            _customizePanel.Controls.Add(headsTabBtn);

            PillButton eyesTabBtn = new PillButton();
            eyesTabBtn.Text = eyesTabLbl;
            eyesTabBtn.Font = modeFont;
            eyesTabBtn.Size = new Size(eTabW, 24);
            eyesTabBtn.Location = new Point(78 + fTabW + 5 + hTabW + 5, 10);
            eyesTabBtn.CornerRadius = 10;
            eyesTabBtn.Tag = "eyes";
            eyesTabBtn.Click += delegate { ApplyAvatarMode("eyes"); };
            _studioModeBtns.Add(eyesTabBtn);
            _customizePanel.Controls.Add(eyesTabBtn);

            Label head = new Label();
            head.Text = L10n.T("🎨 إعدادات الشكل — v8.2", "🎨 Appearance Settings — v8.2");
            head.Font = new Font("Segoe UI", 9.4f, FontStyle.Bold);
            head.ForeColor = ColText;
            head.BackColor = Color.Transparent;
            head.RightToLeft = L10n.Rtl;
            head.TextAlign = L10n.IsEn ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            head.Size = new Size(260, 22);
            head.Location = new Point(DockW - 274, 10);
            _customizePanel.Controls.Add(head);

            // Left Magnified Macro HD Live Preview Showcase Card (click 2+ times to laugh!)
            _studioMacroPreview = new SmoothPanel();
            _studioMacroPreview.Size = new Size(144, 128);
            _studioMacroPreview.Location = new Point(14, 40);
            _studioMacroPreview.BackColor = Color.Transparent;
            _studioMacroPreview.Cursor = Cursors.Hand;
            _studioMacroPreview.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) HandleDirectHeadSurfaceClick(false);
            };
            _studioMacroPreview.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.HighQuality;
                Color accent = IsHeadMode ? Color.FromArgb(245, 158, 11) : Color.FromArgb(_eyeSettings.ColorArgb);
                GraphicsHelper.FillAndStrokeRounded(g, 0.5f, 0.5f, _studioMacroPreview.Width - 1.5f, _studioMacroPreview.Height - 1.5f, 14f, Color.FromArgb(16, 18, 26), Color.FromArgb(120, accent), 1.2f);

                if (IsHeadMode)
                {
                    HeadRenderer.DrawHead(
                        g,
                        new RectangleF(6f, 4f, _studioMacroPreview.Width - 12f, _studioMacroPreview.Height - 24f),
                        _eyeSettings.HeadShape,
                        _lookX, _lookY, _blinkAmount, _headPhase, _sleepBlend,
                        _headClickBounce, _wakeBounce, _snakeTongueProg,
                        true, 0f, false, false,
                        _eyeSettings.HeadEyesEnabled, _eyeSettings.HeadMotionEnabled,
                        _headLaughBlend, _headLaughIntensity, _headShakeBlend,
                        null, null);
                }
                else
                {
                    float effBlink = Math.Max(_blinkAmount, _sleepBlend);
                    EyeRenderer.DrawEyeOrPair(
                        g,
                        new RectangleF(4f, 6f, _studioMacroPreview.Width - 8f, _studioMacroPreview.Height - 26f),
                        _eyeSettings.Shape,
                        accent,
                        _lookX, _lookY, effBlink, true, _eyeGlowPhase,
                        0f, false, false,
                        _eyeSettings.EyeCount);
                }

                using (Font tagF = new Font("Segoe UI", 7.2f, FontStyle.Bold))
                {
                    string pvText;
                    if (IsHeadMode)
                    {
                        pvText = string.Equals(_eyeSettings.HeadShape, "snake", StringComparison.OrdinalIgnoreCase)
                            ? L10n.T("انقر للسان / 3+ للضحك 😂", "Click: tongue / 3+ 😂")
                            : HeadRenderer.GetMeta(_eyeSettings.HeadShape).DisplayLabel;
                    }
                    else
                    {
                        pvText = _eyeSettings.EyeCount == 2
                            ? L10n.T("معاينة الزوج HD", "Pair Preview HD")
                            : L10n.T("معاينة مكبّرة HD", "Macro Preview HD");
                    }
                    TextRenderer.DrawText(g, pvText, tagF,
                        new Rectangle(0, _studioMacroPreview.Height - 20, _studioMacroPreview.Width, 18),
                        ColMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };
            _customizePanel.Controls.Add(_studioMacroPreview);

            // Row (Eyes mode): 10 Natural & Vibrant Color Swatches + Custom Color + Single/Paired Toggle
            FlowLayoutPanel colorsRow = new FlowLayoutPanel();
            colorsRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            colorsRow.WrapContents = false;
            colorsRow.BackColor = Color.Transparent;
            colorsRow.Size = new Size(DockW - 28, 34);
            colorsRow.Location = new Point(14, 174);
            _studioColorsRow = colorsRow;

            // Right Multi-Row Grid (Eyes mode): All 22 Ultra-HD Realistic, Anime & Fantasy Eyes
            FlowLayoutPanel shapesRow = new FlowLayoutPanel();
            shapesRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            shapesRow.WrapContents = true;
            shapesRow.BackColor = Color.Transparent;
            shapesRow.Size = new Size(DockW - 174, 132);
            shapesRow.Location = new Point(162, 38);
            _studioShapesRow = shapesRow;

            for (int i = 0; i < EyeRenderer.Shapes.Length; i++)
            {
                string shapeKey = EyeRenderer.Shapes[i].Key;
                string shapeLabel = EyeRenderer.GetShapeLabel(shapeKey, EyeRenderer.Shapes[i].Value);

                PillButton btn = new PillButton();
                btn.Text = shapeLabel;
                btn.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
                int pillW = Math.Max(64, TextRenderer.MeasureText(shapeLabel, btn.Font).Width + 13);
                btn.Size = new Size(pillW, 25);
                btn.Margin = new Padding(4, 3, 0, 1);
                btn.CornerRadius = 9;
                btn.Tag = shapeKey;
                btn.Click += delegate
                {
                    _eyeSettings.Shape = shapeKey;
                    Color sigCol;
                    if (EyeRenderer.TryGetSignatureColor(shapeKey, out sigCol))
                    {
                        _eyeSettings.ColorArgb = sigCol.ToArgb();
                        colorsRow.Invalidate(true);
                        _customizePanel.Invalidate();
                        _barPanel.Invalidate();
                    }
                    _store.SaveSettings(_eyeSettings);
                    RefreshCustomizeSelection(shapesRow);
                    TriggerBlink();
                    RefreshEyeOverlay();
                };
                shapesRow.Controls.Add(btn);
            }
            RefreshCustomizeSelection(shapesRow);
            _customizePanel.Controls.Add(shapesRow);

            Label colTitle = new Label();
            colTitle.Text = L10n.T("🎨 اللون:", "🎨 Color:");
            colTitle.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            colTitle.ForeColor = ColMuted;
            colTitle.BackColor = Color.Transparent;
            colTitle.AutoSize = true;
            colTitle.Margin = new Padding(4, 7, 4, 0);
            colorsRow.Controls.Add(colTitle);

            for (int i = 0; i < EyeRenderer.PresetColors.Length; i++)
            {
                Color presetCol = EyeRenderer.PresetColors[i].Value;
                SmoothPanel swatch = new SmoothPanel();
                swatch.Size = new Size(25, 25);
                swatch.Margin = new Padding(4, 4, 0, 0);
                swatch.BackColor = Color.Transparent;
                swatch.Cursor = Cursors.Hand;
                swatch.Paint += delegate(object s, PaintEventArgs e)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    bool sel = _eyeSettings.ColorArgb == presetCol.ToArgb();
                    using (SolidBrush br = new SolidBrush(presetCol))
                    {
                        e.Graphics.FillEllipse(br, 2.5f, 2.5f, 20f, 20f);
                    }
                    if (sel)
                    {
                        using (Pen p = new Pen(Color.White, 2.0f))
                        {
                            e.Graphics.DrawEllipse(p, 1.5f, 1.5f, 22f, 22f);
                        }
                    }
                };
                swatch.Click += delegate
                {
                    _eyeSettings.ColorArgb = presetCol.ToArgb();
                    _store.SaveSettings(_eyeSettings);
                    colorsRow.Invalidate(true);
                    _customizePanel.Invalidate();
                    _barPanel.Invalidate();
                    RefreshEyeOverlay();
                };
                colorsRow.Controls.Add(swatch);
            }

            PillButton customBtn = new PillButton();
            customBtn.Text = L10n.T("مخصص...", "Custom...");
            customBtn.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            customBtn.Size = new Size(68, 25);
            customBtn.Margin = new Padding(4, 4, 0, 0);
            customBtn.CornerRadius = 10;
            customBtn.Click += delegate
            {
                _collapseTimer.Stop();
                using (ColorDialog dlg = new ColorDialog())
                {
                    dlg.FullOpen = true;
                    dlg.Color = Color.FromArgb(_eyeSettings.ColorArgb);
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        _eyeSettings.ColorArgb = dlg.Color.ToArgb();
                        _store.SaveSettings(_eyeSettings);
                        colorsRow.Invalidate(true);
                        _customizePanel.Invalidate();
                        _barPanel.Invalidate();
                        RefreshEyeOverlay();
                    }
                }
            };
            colorsRow.Controls.Add(customBtn);

            _studioPairBtns.Clear();
            Font pairBtnFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            string oneLbl = L10n.T("👁 عين واحدة", "👁 Single");
            string twoLbl = L10n.T("👀 عينان", "👀 Paired");
            int oneW = TextRenderer.MeasureText(oneLbl, pairBtnFont).Width + 14;
            int twoW = TextRenderer.MeasureText(twoLbl, pairBtnFont).Width + 14;

            PillButton oneBtn = new PillButton();
            oneBtn.Text = oneLbl;
            oneBtn.Font = pairBtnFont;
            oneBtn.Size = new Size(oneW, 25);
            oneBtn.Margin = new Padding(8, 4, 0, 0);
            oneBtn.CornerRadius = 10;
            oneBtn.Tag = 1;
            oneBtn.Click += delegate { ApplyEyeCount(1); };
            _studioPairBtns.Add(oneBtn);
            colorsRow.Controls.Add(oneBtn);

            PillButton twoBtn = new PillButton();
            twoBtn.Text = twoLbl;
            twoBtn.Font = pairBtnFont;
            twoBtn.Size = new Size(twoW, 25);
            twoBtn.Margin = new Padding(4, 4, 0, 0);
            twoBtn.CornerRadius = 10;
            twoBtn.Tag = 2;
            twoBtn.Click += delegate { ApplyEyeCount(2); };
            _studioPairBtns.Add(twoBtn);
            colorsRow.Controls.Add(twoBtn);
            RefreshStudioPairButtons();

            _customizePanel.Controls.Add(colorsRow);

            // Right Scrollable Gallery (Heads mode): All 34 Interactive 3D Animal Heads!
            _studioHeadsGrid = new FlowLayoutPanel();
            _studioHeadsGrid.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            _studioHeadsGrid.WrapContents = true;
            _studioHeadsGrid.AutoScroll = true;
            _studioHeadsGrid.BackColor = Color.Transparent;
            _studioHeadsGrid.Size = new Size(DockW - 174, 132);
            _studioHeadsGrid.Location = new Point(162, 38);
            _customizePanel.Controls.Add(_studioHeadsGrid);
            RebuildStudioHeadsGrid();

            // Right Dedicated Faces Manager Panel (Faces mode): Explicit Add / Edit / Delete + Saved Faces List!
            _studioFacesPanel = new Panel();
            _studioFacesPanel.BackColor = Color.Transparent;
            _studioFacesPanel.Size = new Size(DockW - 174, 132);
            _studioFacesPanel.Location = new Point(162, 38);

            FlowLayoutPanel faceActionsBar = new FlowLayoutPanel();
            faceActionsBar.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            faceActionsBar.WrapContents = false;
            faceActionsBar.BackColor = Color.Transparent;
            faceActionsBar.Size = new Size(_studioFacesPanel.Width, 34);
            faceActionsBar.Location = new Point(0, 0);

            Font faFont = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            string addFaceLbl = L10n.T("➕ إضافة وجه", "➕ Add Face");
            PillButton addFaceBtn = new PillButton();
            addFaceBtn.Text = addFaceLbl;
            addFaceBtn.Font = faFont;
            addFaceBtn.Size = new Size(TextRenderer.MeasureText(addFaceLbl, faFont).Width + 18, 28);
            addFaceBtn.Margin = new Padding(4, 2, 0, 0);
            addFaceBtn.CornerRadius = 10;
            addFaceBtn.FillColor = Color.FromArgb(18, 60, 78);
            addFaceBtn.BorderColor = ColCyan;
            addFaceBtn.TextColor = Color.White;
            addFaceBtn.Click += delegate { OpenCustomFaceEditor(null); };
            faceActionsBar.Controls.Add(addFaceBtn);

            string editFaceLbl = L10n.T("✏️ تعديل الوجه", "✏️ Edit Face");
            _studioEditFaceBtn = new PillButton();
            _studioEditFaceBtn.Text = editFaceLbl;
            _studioEditFaceBtn.Font = faFont;
            _studioEditFaceBtn.Size = new Size(TextRenderer.MeasureText(editFaceLbl, faFont).Width + 18, 28);
            _studioEditFaceBtn.Margin = new Padding(4, 2, 0, 0);
            _studioEditFaceBtn.CornerRadius = 10;
            _studioEditFaceBtn.FillColor = Color.FromArgb(24, 42, 62);
            _studioEditFaceBtn.BorderColor = ColCyan;
            _studioEditFaceBtn.Click += delegate
            {
                CustomFaceProfile cp = _store.GetCustomFaceById(_eyeSettings.HeadShape);
                if (cp != null) OpenCustomFaceEditor(cp);
                else MessageBox.Show(this, L10n.T("اختر وجهاً من القائمة أولاً لتعديله.", "Select a face from the list first to edit it."), "EyeDock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            faceActionsBar.Controls.Add(_studioEditFaceBtn);

            string delFaceLbl = L10n.T("🗑 حذف الوجه", "🗑 Delete Face");
            _studioDelFaceBtn = new PillButton();
            _studioDelFaceBtn.Text = delFaceLbl;
            _studioDelFaceBtn.Font = faFont;
            _studioDelFaceBtn.Size = new Size(TextRenderer.MeasureText(delFaceLbl, faFont).Width + 18, 28);
            _studioDelFaceBtn.Margin = new Padding(4, 2, 0, 0);
            _studioDelFaceBtn.CornerRadius = 10;
            _studioDelFaceBtn.FillColor = Color.FromArgb(52, 24, 28);
            _studioDelFaceBtn.BorderColor = Color.FromArgb(180, ColDanger.R, ColDanger.G, ColDanger.B);
            _studioDelFaceBtn.TextColor = Color.FromArgb(255, 170, 165);
            _studioDelFaceBtn.Click += delegate { DeleteActiveCustomFace(); };
            faceActionsBar.Controls.Add(_studioDelFaceBtn);
            _studioFacesPanel.Controls.Add(faceActionsBar);

            _studioFacesList = new FlowLayoutPanel();
            _studioFacesList.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            _studioFacesList.WrapContents = true;
            _studioFacesList.AutoScroll = true;
            _studioFacesList.BackColor = Color.FromArgb(16, 18, 26);
            _studioFacesList.Size = new Size(_studioFacesPanel.Width, 92);
            _studioFacesList.Location = new Point(0, 38);
            _studioFacesPanel.Controls.Add(_studioFacesList);

            _studioFacesEmptyLbl = new Label();
            _studioFacesEmptyLbl.Text = L10n.T(
                "لا توجد وجوه مضافة بعد 👤\r\nاضغط «➕ إضافة وجه» بالأعلى لرفع صورتك (مقصوصة جاهزة أو عادية).",
                "No custom faces added yet 👤\r\nClick '➕ Add Face' above to upload your photo (transparent PNG or regular photo).");
            _studioFacesEmptyLbl.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _studioFacesEmptyLbl.ForeColor = ColMuted;
            _studioFacesEmptyLbl.BackColor = Color.FromArgb(16, 18, 26);
            _studioFacesEmptyLbl.RightToLeft = L10n.Rtl;
            _studioFacesEmptyLbl.TextAlign = ContentAlignment.MiddleCenter;
            _studioFacesEmptyLbl.Size = new Size(_studioFacesPanel.Width - 8, 84);
            _studioFacesEmptyLbl.Location = new Point(4, 42);
            _studioFacesPanel.Controls.Add(_studioFacesEmptyLbl);
            _studioFacesEmptyLbl.BringToFront();

            _customizePanel.Controls.Add(_studioFacesPanel);
            RebuildStudioFacesList();

            // Full-Width Behavior Controls Row (Heads & Faces modes, y=174): Clear Labeled Toggles + Quick Test Actions!
            _studioHeadControlsRow = new FlowLayoutPanel();
            _studioHeadControlsRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            _studioHeadControlsRow.WrapContents = false;
            _studioHeadControlsRow.BackColor = Color.Transparent;
            _studioHeadControlsRow.Size = new Size(DockW - 28, 34);
            _studioHeadControlsRow.Location = new Point(14, 174);

            Font hcFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            _studioHeadEyesBtn = CreateCompactHeadToggle(L10n.T("👁 حركة العيون", "👁 Eyes"), _eyeSettings.HeadEyesEnabled, ColAccent);
            _studioHeadEyesBtn.Click += delegate
            {
                _eyeSettings.HeadEyesEnabled = !_eyeSettings.HeadEyesEnabled;
                _eyeSettings.InitializedHeadControlsV72 = true;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
                RefreshEyeOverlay();
            };
            _studioHeadControlsRow.Controls.Add(_studioHeadEyesBtn);

            _studioHeadSleepBtn = CreateCompactHeadToggle(L10n.T("💤 النوم", "💤 Sleep"), _eyeSettings.HeadSleepEnabled, Color.FromArgb(148, 163, 255));
            _studioHeadSleepBtn.Click += delegate
            {
                _eyeSettings.HeadSleepEnabled = !_eyeSettings.HeadSleepEnabled;
                if (!_eyeSettings.HeadSleepEnabled) _forceSleepTest = false;
                _eyeSettings.InitializedHeadControlsV72 = true;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
                RefreshStudioTipLabel();
                RefreshEyeOverlay();
            };
            _studioHeadControlsRow.Controls.Add(_studioHeadSleepBtn);

            _studioHeadMotionBtn = CreateCompactHeadToggle(L10n.T("↔ هز الرأس", "↔ Shake"), _eyeSettings.HeadMotionEnabled, Color.FromArgb(245, 158, 11));
            _studioHeadMotionBtn.Click += delegate
            {
                _eyeSettings.HeadMotionEnabled = !_eyeSettings.HeadMotionEnabled;
                _eyeSettings.InitializedHeadControlsV72 = true;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
                RefreshEyeOverlay();
            };
            _studioHeadControlsRow.Controls.Add(_studioHeadMotionBtn);

            _studioHeadLaughBtn = CreateCompactHeadToggle(L10n.T("😂 الضحك", "😂 Laugh"), _eyeSettings.HeadLaughEnabled, ColSuccess);
            _studioHeadLaughBtn.Click += delegate
            {
                _eyeSettings.HeadLaughEnabled = !_eyeSettings.HeadLaughEnabled;
                _eyeSettings.InitializedHeadControlsV72 = true;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHeadControls();
            };
            _studioHeadControlsRow.Controls.Add(_studioHeadLaughBtn);

            string tLaughLbl = L10n.T("😂 جرّب الضحك", "😂 Test Laugh");
            PillButton testLaughMini = new PillButton();
            testLaughMini.Text = tLaughLbl;
            testLaughMini.Font = hcFont;
            testLaughMini.Size = new Size(TextRenderer.MeasureText(tLaughLbl, hcFont).Width + 12, 26);
            testLaughMini.Margin = new Padding(8, 3, 0, 0);
            testLaughMini.CornerRadius = 9;
            testLaughMini.BorderColor = Color.FromArgb(140, ColSuccess.R, ColSuccess.G, ColSuccess.B);
            testLaughMini.Click += delegate { TriggerHeadLaugh(3); };
            _studioHeadControlsRow.Controls.Add(testLaughMini);

            string tShakeLbl = L10n.T("↔ هزّ", "↔ Shake");
            PillButton testShakeMini = new PillButton();
            testShakeMini.Text = tShakeLbl;
            testShakeMini.Font = hcFont;
            testShakeMini.Size = new Size(TextRenderer.MeasureText(tShakeLbl, hcFont).Width + 12, 26);
            testShakeMini.Margin = new Padding(3, 3, 0, 0);
            testShakeMini.CornerRadius = 9;
            testShakeMini.BorderColor = Color.FromArgb(140, 245, 158, 11);
            testShakeMini.Click += delegate { TriggerHeadShake(); };
            _studioHeadControlsRow.Controls.Add(testShakeMini);

            string tSleepLbl = L10n.T("😴 نوم الآن", "😴 Sleep");
            PillButton testSleepMini = new PillButton();
            testSleepMini.Text = tSleepLbl;
            testSleepMini.Font = hcFont;
            testSleepMini.Size = new Size(TextRenderer.MeasureText(tSleepLbl, hcFont).Width + 12, 26);
            testSleepMini.Margin = new Padding(3, 3, 0, 0);
            testSleepMini.CornerRadius = 9;
            testSleepMini.BorderColor = Color.FromArgb(140, 148, 163, 255);
            testSleepMini.Click += delegate { TriggerSleepNow(); };
            _studioHeadControlsRow.Controls.Add(testSleepMini);

            _customizePanel.Controls.Add(_studioHeadControlsRow);
            RefreshStudioModeVisibility();

            // Dedicated Row: 6 Crisp Eye Size Presets (incl. 2x Smaller & 1x Smaller with 4x SSAA!) + Fine Step [-]/[+]
            FlowLayoutPanel sizesRow = new FlowLayoutPanel();
            sizesRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            sizesRow.WrapContents = false;
            sizesRow.BackColor = Color.Transparent;
            sizesRow.Size = new Size(DockW - 28, 34);
            sizesRow.Location = new Point(14, 212);

            Label szTitle = new Label();
            szTitle.Text = L10n.T("📏 حجم الشكل:", "📏 Shape Size:");
            szTitle.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            szTitle.ForeColor = ColMuted;
            szTitle.BackColor = Color.Transparent;
            szTitle.AutoSize = true;
            szTitle.Margin = new Padding(4, 6, 4, 0);
            sizesRow.Controls.Add(szTitle);

            _studioSizeBtns.Clear();
            for (int si = 0; si < EyeScalePresets.Length; si++)
            {
                float targetScale = EyeScalePresets[si].Value;
                string sLbl = GetScaleLabel(targetScale, EyeScalePresets[si].Key);
                PillButton sb = new PillButton();
                sb.Text = sLbl;
                sb.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
                int sw = TextRenderer.MeasureText(sLbl, sb.Font).Width + 16;
                sb.Size = new Size(sw, 26);
                sb.Margin = new Padding(4, 3, 0, 0);
                sb.CornerRadius = 10;
                sb.Tag = targetScale;
                sb.Click += delegate { ApplyEyeScale(targetScale); };
                _studioSizeBtns.Add(sb);
                sizesRow.Controls.Add(sb);
            }

            PillButton minusBtn = new PillButton();
            minusBtn.Text = "−";
            minusBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            minusBtn.Size = new Size(28, 26);
            minusBtn.Margin = new Padding(8, 3, 0, 0);
            minusBtn.CornerRadius = 10;
            minusBtn.Click += delegate { ApplyEyeScale(_eyeSettings.EyeScale - 0.08f); };
            sizesRow.Controls.Add(minusBtn);

            PillButton plusBtn = new PillButton();
            plusBtn.Text = "+";
            plusBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            plusBtn.Size = new Size(28, 26);
            plusBtn.Margin = new Padding(3, 3, 0, 0);
            plusBtn.CornerRadius = 10;
            plusBtn.Click += delegate { ApplyEyeScale(_eyeSettings.EyeScale + 0.08f); };
            sizesRow.Controls.Add(plusBtn);

            RefreshStudioSizeButtons();
            _customizePanel.Controls.Add(sizesRow);

            // Dedicated Row: Configurable CPU Auto-Pause Threshold (10%-95% or Disabled) + Fine Step [-]/[+] + Language Toggle
            FlowLayoutPanel cpuRow = new FlowLayoutPanel();
            cpuRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            cpuRow.WrapContents = false;
            cpuRow.BackColor = Color.Transparent;
            cpuRow.Size = new Size(DockW - 28, 34);
            cpuRow.Location = new Point(14, 250);

            Label cpuTitle = new Label();
            cpuTitle.Text = L10n.T("⚙ توقف CPU:", "⚙ CPU Limit:");
            cpuTitle.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            cpuTitle.ForeColor = ColMuted;
            cpuTitle.BackColor = Color.Transparent;
            cpuTitle.AutoSize = true;
            cpuTitle.Margin = new Padding(4, 6, 4, 0);
            cpuRow.Controls.Add(cpuTitle);

            _studioCpuBtns.Clear();
            for (int ci = 0; ci < CpuThresholdPresets.Length; ci++)
            {
                int cVal = CpuThresholdPresets[ci].Value;
                string cLabel = GetCpuPresetLabel(cVal, CpuThresholdPresets[ci].Key);
                PillButton cb = new PillButton();
                cb.Text = cLabel;
                cb.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
                int cw = TextRenderer.MeasureText(cLabel, cb.Font).Width + 16;
                cb.Size = new Size(cw, 26);
                cb.Margin = new Padding(4, 3, 0, 0);
                cb.CornerRadius = 10;
                cb.Tag = cVal;
                cb.Click += delegate { ApplyCpuThreshold(cVal); };
                _studioCpuBtns.Add(cb);
                cpuRow.Controls.Add(cb);
            }

            PillButton cpuMinusBtn = new PillButton();
            cpuMinusBtn.Text = "−";
            cpuMinusBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            cpuMinusBtn.Size = new Size(28, 26);
            cpuMinusBtn.Margin = new Padding(8, 3, 0, 0);
            cpuMinusBtn.CornerRadius = 10;
            cpuMinusBtn.Click += delegate { AdjustCpuThreshold(-5); };
            cpuRow.Controls.Add(cpuMinusBtn);

            _studioCpuBadge = new Label();
            _studioCpuBadge.Font = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            _studioCpuBadge.ForeColor = ColCyan;
            _studioCpuBadge.BackColor = Color.Transparent;
            _studioCpuBadge.TextAlign = ContentAlignment.MiddleCenter;
            _studioCpuBadge.AutoSize = false;
            _studioCpuBadge.Size = new Size(52, 26);
            _studioCpuBadge.Margin = new Padding(2, 3, 2, 0);
            cpuRow.Controls.Add(_studioCpuBadge);

            PillButton cpuPlusBtn = new PillButton();
            cpuPlusBtn.Text = "+";
            cpuPlusBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            cpuPlusBtn.Size = new Size(28, 26);
            cpuPlusBtn.Margin = new Padding(2, 3, 0, 0);
            cpuPlusBtn.CornerRadius = 10;
            cpuPlusBtn.Click += delegate { AdjustCpuThreshold(5); };
            cpuRow.Controls.Add(cpuPlusBtn);

            RefreshStudioCpuButtons();

            PillButton studioLangBtn = new PillButton();
            studioLangBtn.Text = L10n.T("🌐 English", "🌐 العربية");
            studioLangBtn.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            studioLangBtn.Size = new Size(88, 26);
            studioLangBtn.Margin = new Padding(10, 3, 2, 0);
            studioLangBtn.CornerRadius = 10;
            studioLangBtn.FillColor = Color.FromArgb(20, 48, 62);
            studioLangBtn.BorderColor = ColCyan;
            studioLangBtn.TextColor = Color.White;
            studioLangBtn.Click += delegate { SwitchLanguage(L10n.IsEn ? "ar" : "en"); };
            cpuRow.Controls.Add(studioLangBtn);

            _customizePanel.Controls.Add(cpuRow);

            // Row: Exclusive Power Toggles (Ghost Stealth, 20-20-20 Eye Care, Clipboard Vault, Run at Windows Startup)
            FlowLayoutPanel togglesRow = new FlowLayoutPanel();
            togglesRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            togglesRow.WrapContents = false;
            togglesRow.BackColor = Color.Transparent;
            togglesRow.Size = new Size(DockW - 28, 34);
            togglesRow.Location = new Point(14, 290);

            PillButton stealthBtn = CreateTogglePill(
                L10n.T("👻 شفافية الهدوء", "👻 Stealth Fade"),
                _eyeSettings.StealthIdle,
                ColCyan);
            stealthBtn.Click += delegate
            {
                _eyeSettings.StealthIdle = !_eyeSettings.StealthIdle;
                _store.SaveSettings(_eyeSettings);
                StyleTogglePill(stealthBtn, _eyeSettings.StealthIdle, ColCyan);
                if (!_eyeSettings.StealthIdle)
                {
                    _eyeMasterAlpha = 1.0;
                    RefreshEyeOverlay();
                }
            };
            togglesRow.Controls.Add(stealthBtn);

            PillButton eyeCareBtn = CreateTogglePill(
                L10n.T("👁 حارس راحة العين (20د)", "👁 Eye Care (20m)"),
                _eyeSettings.EyeCareEnabled,
                ColSuccess);
            eyeCareBtn.Click += delegate
            {
                _eyeSettings.EyeCareEnabled = !_eyeSettings.EyeCareEnabled;
                _eyeCareElapsedSeconds = 0;
                _store.SaveSettings(_eyeSettings);
                StyleTogglePill(eyeCareBtn, _eyeSettings.EyeCareEnabled, ColSuccess);
            };
            togglesRow.Controls.Add(eyeCareBtn);

            PillButton clipToggleBtn = CreateTogglePill(
                L10n.T("📋 الحافظة الذكية", "📋 Smart Clipboard"),
                _eyeSettings.ClipboardEnabled,
                Color.FromArgb(244, 63, 94));
            clipToggleBtn.Click += delegate
            {
                _eyeSettings.ClipboardEnabled = !_eyeSettings.ClipboardEnabled;
                _store.SaveSettings(_eyeSettings);
                StyleTogglePill(clipToggleBtn, _eyeSettings.ClipboardEnabled, Color.FromArgb(244, 63, 94));
            };
            togglesRow.Controls.Add(clipToggleBtn);

            PillButton startupBtn = CreateTogglePill(
                L10n.T("🚀 تشغيل مع ويندوز", "🚀 Start w/ Windows"),
                StartupManager.IsStartupEnabled(),
                Color.FromArgb(245, 158, 11));
            startupBtn.Click += delegate
            {
                bool next = !StartupManager.IsStartupEnabled();
                if (StartupManager.SetStartupEnabled(next))
                {
                    StyleTogglePill(startupBtn, next, Color.FromArgb(245, 158, 11));
                }
            };
            togglesRow.Controls.Add(startupBtn);

            _customizePanel.Controls.Add(togglesRow);

            // Dedicated Row: Double-Click Temporary Hide Duration (in seconds!) + 3+ Click Laugh hint
            FlowLayoutPanel hideRow = new FlowLayoutPanel();
            hideRow.FlowDirection = L10n.IsEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            hideRow.WrapContents = false;
            hideRow.BackColor = Color.Transparent;
            hideRow.Size = new Size(DockW - 28, 34);
            hideRow.Location = new Point(14, 330);

            Color hidePurple = Color.FromArgb(168, 85, 247);
            _studioHideToggleBtn = CreateCompactHeadToggle(
                L10n.T("🙈 ضغطتين = إخفاء", "🙈 2x Click Hide"),
                _eyeSettings.DoubleClickHideEnabled,
                hidePurple);
            _studioHideToggleBtn.Click += delegate
            {
                _eyeSettings.DoubleClickHideEnabled = !_eyeSettings.DoubleClickHideEnabled;
                _eyeSettings.InitializedHideV73 = true;
                _store.SaveSettings(_eyeSettings);
                RefreshStudioHideControls();
                RefreshStudioTipLabel();
            };
            hideRow.Controls.Add(_studioHideToggleBtn);

            int[] hidePresets = new int[] { 3, 5, 10, 30, 60 };
            _studioHideSecBtns.Clear();
            Font hsFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            for (int hi = 0; hi < hidePresets.Length; hi++)
            {
                int secVal = hidePresets[hi];
                string hLbl = string.Format(L10n.T("{0}ث", "{0}s"), secVal);
                PillButton hb = new PillButton();
                hb.Text = hLbl;
                hb.Font = hsFont;
                hb.Size = new Size(Math.Max(40, TextRenderer.MeasureText(hLbl, hsFont).Width + 14), 26);
                hb.Margin = new Padding(4, 3, 0, 0);
                hb.CornerRadius = 10;
                hb.Tag = secVal;
                hb.Click += delegate { ApplyDoubleClickHideSeconds(secVal); };
                _studioHideSecBtns.Add(hb);
                hideRow.Controls.Add(hb);
            }

            PillButton hideMinusBtn = new PillButton();
            hideMinusBtn.Text = "−";
            hideMinusBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            hideMinusBtn.Size = new Size(28, 26);
            hideMinusBtn.Margin = new Padding(8, 3, 0, 0);
            hideMinusBtn.CornerRadius = 10;
            hideMinusBtn.Click += delegate { ApplyDoubleClickHideSeconds(_eyeSettings.DoubleClickHideSeconds - 1); };
            hideRow.Controls.Add(hideMinusBtn);

            _studioHideSecBadge = new Label();
            _studioHideSecBadge.Font = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            _studioHideSecBadge.ForeColor = Color.FromArgb(216, 180, 254);
            _studioHideSecBadge.BackColor = Color.Transparent;
            _studioHideSecBadge.TextAlign = ContentAlignment.MiddleCenter;
            _studioHideSecBadge.AutoSize = false;
            _studioHideSecBadge.Size = new Size(46, 26);
            _studioHideSecBadge.Margin = new Padding(2, 3, 2, 0);
            hideRow.Controls.Add(_studioHideSecBadge);

            PillButton hidePlusBtn = new PillButton();
            hidePlusBtn.Text = "+";
            hidePlusBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            hidePlusBtn.Size = new Size(28, 26);
            hidePlusBtn.Margin = new Padding(2, 3, 0, 0);
            hidePlusBtn.CornerRadius = 10;
            hidePlusBtn.Click += delegate { ApplyDoubleClickHideSeconds(_eyeSettings.DoubleClickHideSeconds + 1); };
            hideRow.Controls.Add(hidePlusBtn);

            string hideNowLbl = L10n.T("🙈 إخفاء الآن", "🙈 Hide Now");
            PillButton hideNowBtn = new PillButton();
            hideNowBtn.Text = hideNowLbl;
            hideNowBtn.Font = hsFont;
            hideNowBtn.Size = new Size(TextRenderer.MeasureText(hideNowLbl, hsFont).Width + 14, 26);
            hideNowBtn.Margin = new Padding(8, 3, 0, 0);
            hideNowBtn.CornerRadius = 10;
            hideNowBtn.BorderColor = Color.FromArgb(140, hidePurple.R, hidePurple.G, hidePurple.B);
            hideNowBtn.Click += delegate { TriggerTemporaryHide(_eyeSettings.DoubleClickHideSeconds); };
            hideRow.Controls.Add(hideNowBtn);

            RefreshStudioHideControls();
            _customizePanel.Controls.Add(hideRow);

            _studioTipLabel = new Label();
            _studioTipLabel.Font = new Font("Segoe UI", 7.9f, FontStyle.Regular);
            _studioTipLabel.ForeColor = ColMuted;
            _studioTipLabel.BackColor = Color.Transparent;
            _studioTipLabel.RightToLeft = L10n.Rtl;
            _studioTipLabel.TextAlign = ContentAlignment.MiddleLeft;
            _studioTipLabel.Size = new Size(DockW - 28, 20);
            _studioTipLabel.Location = new Point(14, CustomizeH - 26);
            _customizePanel.Controls.Add(_studioTipLabel);
            RefreshStudioTipLabel();

            AttachHoverRecursive(_customizePanel);
            Controls.Add(_customizePanel);
        }

        private PillButton CreateCompactHeadToggle(string label, bool enabled, Color accent)
        {
            PillButton btn = new PillButton();
            btn.Font = new Font("Segoe UI", 7.7f, FontStyle.Bold);
            int w = TextRenderer.MeasureText(label + " ✓", btn.Font).Width + 14;
            btn.Size = new Size(w, 26);
            btn.Margin = new Padding(4, 3, 0, 0);
            btn.CornerRadius = 10;
            btn.Tag = label;
            StyleTogglePill(btn, enabled, accent);
            return btn;
        }

        private PillButton CreateTogglePill(string label, bool enabled, Color accent)
        {
            PillButton btn = new PillButton();
            btn.Font = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            int w = TextRenderer.MeasureText(label + " ✓", btn.Font).Width + 20;
            btn.Size = new Size(w, 27);
            btn.Margin = new Padding(6, 3, 0, 0);
            btn.CornerRadius = 11;
            btn.Tag = label;
            StyleTogglePill(btn, enabled, accent);
            return btn;
        }

        private void StyleTogglePill(PillButton btn, bool enabled, Color accent)
        {
            string baseText = (btn.Tag as string) ?? btn.Text;
            btn.Text = enabled ? (baseText + " ✓") : baseText;
            btn.FillColor = enabled ? Color.FromArgb(44, accent.R, accent.G, accent.B) : ColPill;
            btn.HoverFillColor = enabled ? Color.FromArgb(64, accent.R, accent.G, accent.B) : Color.FromArgb(48, 48, 60);
            btn.BorderColor = enabled ? accent : ColBorder;
            btn.TextColor = enabled ? Color.White : ColMuted;
            btn.Invalidate();
        }

        private void RefreshCustomizeSelection(FlowLayoutPanel shapesRow)
        {
            for (int i = 0; i < shapesRow.Controls.Count; i++)
            {
                PillButton btn = shapesRow.Controls[i] as PillButton;
                if (btn == null) continue;
                bool active = (btn.Tag as string) == _eyeSettings.Shape;
                btn.FillColor = active ? Color.FromArgb(24, 48, 82) : ColPill;
                btn.BorderColor = active ? ColAccent : ColBorder;
                btn.TextColor = active ? Color.White : ColMuted;
                btn.Invalidate();
            }
        }

        private void RebuildFilterChips()
        {
            _filterBar.SuspendLayout();
            _filterBar.Controls.Clear();

            if (_activeCategory == "shelf" && !_searchAllCategories)
            {
                PillButton addFilesBtn = CreateChip(L10n.T("➕ إضافة ملفات للرف...", "➕ Add Files..."), true, ColCyan);
                addFilesBtn.Click += delegate
                {
                    _collapseTimer.Stop();
                    using (OpenFileDialog ofd = new OpenFileDialog())
                    {
                        ofd.Multiselect = true;
                        ofd.Title = L10n.T("اختر ملفات لإضافتها إلى الرف السريع في EyeDock", "Select files to add to the EyeDock Drop Shelf");
                        if (ofd.ShowDialog() == DialogResult.OK)
                        {
                            int n = _store.AddPathsToShelf(ofd.FileNames);
                            if (n > 0)
                            {
                                UpdateCounts();
                                RenderList();
                                ShowFlashStatus(string.Format(L10n.T("🧲 أُضيف {0} ملف إلى الرف ✓", "🧲 Added {0} file(s) to Shelf ✓"), n), ColCyan);
                            }
                        }
                    }
                };
                _filterBar.Controls.Add(addFilesBtn);

                PillButton clearShelfBtn = CreateChip(L10n.T("🗑 تفريغ الرف", "🗑 Clear Shelf"), false, ColDanger);
                clearShelfBtn.Click += delegate
                {
                    _store.ClearShelf();
                    UpdateCounts();
                    RenderList();
                    ShowFlashStatus(L10n.T("تم تفريغ الرف السريع", "Drop Shelf cleared"), ColMuted);
                };
                _filterBar.Controls.Add(clearShelfBtn);
            }
            else if (_activeCategory == "clipboard" && !_searchAllCategories)
            {
                Color rose = Color.FromArgb(244, 63, 94);
                string capText = _eyeSettings.ClipboardEnabled
                    ? L10n.T("● الالتقاط مفعّل", "● Capture On")
                    : L10n.T("⏸ الالتقاط متوقف", "⏸ Capture Paused");
                PillButton toggleCap = CreateChip(capText, _eyeSettings.ClipboardEnabled, _eyeSettings.ClipboardEnabled ? ColSuccess : ColDanger);
                toggleCap.Click += delegate
                {
                    _eyeSettings.ClipboardEnabled = !_eyeSettings.ClipboardEnabled;
                    _store.SaveSettings(_eyeSettings);
                    RebuildFilterChips();
                };
                _filterBar.Controls.Add(toggleCap);

                PillButton clearClip = CreateChip(L10n.T("🗑 مسح غير المثبّت", "🗑 Clear Unpinned"), false, rose);
                clearClip.Click += delegate
                {
                    _store.ClearUnpinnedClipboard();
                    UpdateCounts();
                    RenderList();
                    ShowFlashStatus(L10n.T("تم مسح الحافظة (مع بقاء المثبّت 📌)", "Clipboard cleared (pinned kept 📌)"), ColSuccess);
                };
                _filterBar.Controls.Add(clearClip);
            }
            else if (_activeCategory == "vault" && !_searchAllCategories)
            {
                Color vaultEmerald = Color.FromArgb(16, 185, 129);
                if (_vault.IsUnlocked)
                {
                    PillButton addVaultFileBtn = CreateChip(L10n.T("➕ إضافة ملف", "➕ Add File"), true, vaultEmerald);
                    addVaultFileBtn.Click += delegate
                    {
                        _collapseTimer.Stop();
                        using (OpenFileDialog ofd = new OpenFileDialog())
                        {
                            ofd.Multiselect = true;
                            ofd.Title = L10n.T("اختر ملفات أو صور أو تطبيقات لإضافتها إلى الخزنة", "Select files, images or apps to add to Vault");
                            if (ofd.ShowDialog(this) == DialogResult.OK)
                            {
                                AddPathsToVaultWithFeedback(ofd.FileNames);
                            }
                        }
                    };
                    _filterBar.Controls.Add(addVaultFileBtn);

                    PillButton addVaultDirBtn = CreateChip(L10n.T("📁 مجلد", "📁 Folder"), false, vaultEmerald);
                    addVaultDirBtn.Click += delegate
                    {
                        _collapseTimer.Stop();
                        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                        {
                            fbd.Description = L10n.T("اختر مجلداً لتشفيره وحفظه في الخزنة", "Choose a folder to encrypt & save in Vault");
                            if (fbd.ShowDialog(this) == DialogResult.OK)
                            {
                                AddPathsToVaultWithFeedback(new string[] { fbd.SelectedPath });
                            }
                        }
                    };
                    _filterBar.Controls.Add(addVaultDirBtn);

                    PillButton moveToggleBtn = CreateChip(
                        _vault.MoveOriginalOnAdd ? L10n.T("✂ نقل (حذف الأصل)", "✂ Move (Delete Orig)") : L10n.T("نسخ فقط", "Copy Only"),
                        _vault.MoveOriginalOnAdd,
                        _vault.MoveOriginalOnAdd ? Color.FromArgb(16, 185, 129) : ColMuted);
                    moveToggleBtn.Click += delegate
                    {
                        _vault.MoveOriginalOnAdd = !_vault.MoveOriginalOnAdd;
                        RebuildFilterChips();
                    };
                    _filterBar.Controls.Add(moveToggleBtn);

                    PillButton chgPwdBtn = CreateChip(L10n.T("🔑 كلمة السر", "🔑 Password"), false, ColAccent);
                    chgPwdBtn.Click += delegate { ShowVaultLockOverlay(2); };
                    _filterBar.Controls.Add(chgPwdBtn);

                    PillButton restoreAllBtn = CreateChip(L10n.T("↩ استعادة الكل", "↩ Restore All"), false, ColCyan);
                    restoreAllBtn.Click += delegate { RestoreAllVaultItems(); };
                    _filterBar.Controls.Add(restoreAllBtn);

                    PillButton lockBtn = CreateChip(L10n.T("🔒 قفل", "🔒 Lock"), false, Color.FromArgb(245, 158, 11));
                    lockBtn.Click += delegate { LockVaultAndRefresh(); };
                    _filterBar.Controls.Add(lockBtn);
                }
            }
            else if (_activeCategory == "notes" && !_searchAllCategories)
            {
                Color noteGold = Color.FromArgb(234, 179, 8);
                PillButton newNoteBtn = CreateChip(L10n.T("➕ ملاحظة جديدة", "➕ New Note"), true, noteGold);
                newNoteBtn.Click += delegate { OpenNoteEditor(null); };
                _filterBar.Controls.Add(newNoteBtn);

                PillButton clearNotes = CreateChip(L10n.T("🗑 مسح غير المثبّت", "🗑 Clear Unpinned"), false, ColDanger);
                clearNotes.Click += delegate
                {
                    _store.ClearUnpinnedNotes();
                    UpdateCounts();
                    RenderList();
                    ShowFlashStatus(L10n.T("تم مسح الملاحظات غير المثبّتة", "Cleared unpinned notes"), ColMuted);
                };
                _filterBar.Controls.Add(clearNotes);
            }
            else
            {
                AddSortChip(L10n.T("الأكثر استخداماً", "Most Used"), SortMode.MostUsed);
                AddSortChip(L10n.T("الأحدث", "Newest"), SortMode.Newest);
                AddSortChip(L10n.T("الأكبر", "Largest"), SortMode.Largest);
                AddSortChip(L10n.T("أ - ي", "A - Z"), SortMode.Name);

                List<string> drives = _store.GetIndexedDrives();
                if (drives.Count > 1)
                {
                    AddDriveChip(L10n.T("كل الأقراص", "All Drives"), "ALL");
                    for (int i = 0; i < Math.Min(drives.Count, 4); i++)
                    {
                        AddDriveChip(drives[i], drives[i]);
                    }
                }
            }

            _filterBar.ResumeLayout();
            RebuildExtChips();
        }

        private void RebuildExtChips()
        {
            if (_extFilterBar == null || _cardList == null) return;
            bool showExt = (_activeCategory == "docs") && !_searchAllCategories;
            _extFilterBar.Visible = showExt;
            _cardList.Location = new Point(14, showExt ? 138 : 114);
            _cardList.Size = new Size(DockW - 28, showExt ? (4 * VirtualCardList.ItemStride + 2) : (4 * VirtualCardList.ItemStride + 26));

            if (!showExt) return;

            _extFilterBar.SuspendLayout();
            _extFilterBar.Controls.Clear();

            Color docAmber = Color.FromArgb(255, 159, 10);
            PillButton allBtn = CreateChip(L10n.T("كل الصيغ", "All Types"), _activeExtFilter == "ALL", docAmber);
            allBtn.Click += delegate
            {
                _activeExtFilter = "ALL";
                RebuildExtChips();
                RenderList();
            };
            _extFilterBar.Controls.Add(allBtn);

            List<string> exts = _store.GetDocExtensions();
            for (int i = 0; i < exts.Count; i++)
            {
                string extVal = exts[i];
                string label = extVal.TrimStart('.').ToUpperInvariant();
                bool active = string.Equals(_activeExtFilter, extVal, StringComparison.OrdinalIgnoreCase);
                PillButton btn = CreateChip(label, active, docAmber);
                btn.Click += delegate
                {
                    _activeExtFilter = extVal;
                    RebuildExtChips();
                    RenderList();
                };
                _extFilterBar.Controls.Add(btn);
            }
            _extFilterBar.ResumeLayout();
        }

        private void AddSortChip(string label, SortMode mode)
        {
            bool active = _activeSortMode == mode;
            PillButton chip = CreateChip(label, active, ColAccent);
            chip.Click += delegate
            {
                _activeSortMode = mode;
                RebuildFilterChips();
                RenderList();
            };
            _filterBar.Controls.Add(chip);
        }

        private void AddDriveChip(string label, string driveCode)
        {
            bool active = string.Equals(_activeDriveFilter, driveCode, StringComparison.OrdinalIgnoreCase);
            PillButton chip = CreateChip(label, active, ColSuccess);
            chip.Click += delegate
            {
                _activeDriveFilter = driveCode;
                RebuildFilterChips();
                RenderList();
            };
            _filterBar.Controls.Add(chip);
        }

        private PillButton CreateChip(string text, bool active, Color accent)
        {
            PillButton btn = new PillButton();
            btn.Text = text;
            btn.Font = new Font("Segoe UI", 8f, active ? FontStyle.Bold : FontStyle.Regular);
            int w = TextRenderer.MeasureText(text, btn.Font).Width + 18;
            btn.Size = new Size(w, 23);
            btn.Margin = new Padding(4, 2, 0, 0);
            btn.CornerRadius = 11;
            btn.FillColor = active ? Color.FromArgb(42, accent.R, accent.G, accent.B) : ColPill;
            btn.HoverFillColor = active ? Color.FromArgb(62, accent.R, accent.G, accent.B) : Color.FromArgb(48, 48, 60);
            btn.BorderColor = active ? accent : ColBorder;
            btn.TextColor = active ? Color.White : ColMuted;
            btn.MouseEnter += delegate { _collapseTimer.Stop(); };
            btn.MouseLeave += delegate { _collapseTimer.Start(); };
            return btn;
        }

        private void AttachHoverRecursive(Control ctrl)
        {
            ctrl.MouseEnter += delegate { _collapseTimer.Stop(); };
            ctrl.MouseLeave += delegate { _collapseTimer.Start(); };
            for (int i = 0; i < ctrl.Controls.Count; i++)
            {
                AttachHoverRecursive(ctrl.Controls[i]);
            }
        }

        // -- Adaptive 60fps / 0% Idle CPU Living Eye Loop --

        private void TriggerBlink()
        {
            if (_blinkDir == 0) _blinkDir = 1;
            if (_tickTimer != null && _tickTimer.Interval != 16) _tickTimer.Interval = 16;
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            if (_autoPaused || _eyeOverlay == null || _eyeOverlay.IsDisposed) return;

            if (_tempHidden)
            {
                if (DateTime.UtcNow.Ticks >= _tempHideUntilTicks)
                {
                    RestoreFromTemporaryHide();
                }
                return;
            }

            int ew = CurrentEyeW;
            int eh = CurrentEyeH;

            bool leftHeld = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            if (_eyeMouseDown || _isDraggingEye)
            {
                if (_tickTimer.Interval != 16) _tickTimer.Interval = 16;
                if (!leftHeld)
                {
                    bool wasDragging = _isDraggingEye;
                    _eyeMouseDown = false;
                    _isDraggingEye = false;
                    _eyeHoldProgress = 0f;
                    _eyeOverlay.Cursor = Cursors.Hand;
                    if (wasDragging)
                    {
                        Rectangle pri = Screen.PrimaryScreen.Bounds;
                        int topCenterX = pri.Left + (pri.Width - ew) / 2;
                        if (Math.Abs(_eyeSettings.CustomX - topCenterX) <= 32 && Math.Abs(_eyeSettings.CustomY - (pri.Top + 2)) <= 24)
                        {
                            _eyeSettings.HasCustomPos = false;
                            _eyeSettings.CustomX = -1;
                            _eyeSettings.CustomY = -1;
                        }
                        _store.SaveSettings(_eyeSettings);
                        UpdateLayoutBounds();
                        TriggerBlink();
                    }
                    RefreshEyeOverlay();
                }
                else if (!_isDraggingEye)
                {
                    double elapsedMs = (DateTime.UtcNow.Ticks - _eyePressStartTicks) / 10000.0;
                    _eyeHoldProgress = (float)Math.Min(1.0, elapsedMs / 350.0);
                    if (elapsedMs >= 350.0)
                    {
                        _isDraggingEye = true;
                        _eyeHoldProgress = 1f;
                        _eyeOverlay.Cursor = Cursors.SizeAll;
                        _expanded = false;
                        _customizeOpen = false;
                        _activeCategory = null;
                        CloseQuickLook();
                        _dropdownPanel.Visible = false;
                        _customizePanel.Visible = false;
                        _barPanel.Visible = false;
                        UpdateLayoutBounds();
                        Point cur0 = Cursor.Position;
                        Rectangle wa0 = Screen.FromPoint(cur0).Bounds;
                        int sx = Math.Max(wa0.Left + 2, Math.Min(wa0.Right - ew - 2, cur0.X - _dragGrabOffset.X));
                        int sy = Math.Max(wa0.Top + 1, Math.Min(wa0.Bottom - eh - 2, cur0.Y - _dragGrabOffset.Y));
                        _eyeSettings.HasCustomPos = true;
                        _eyeSettings.CustomX = sx;
                        _eyeSettings.CustomY = sy;
                        TriggerBlink();
                    }
                    RefreshEyeOverlay();
                }
                else
                {
                    Point cur = Cursor.Position;
                    Rectangle wa = Screen.FromPoint(cur).Bounds;
                    int nx = Math.Max(wa.Left + 2, Math.Min(wa.Right - ew - 2, cur.X - _dragGrabOffset.X));
                    int ny = Math.Max(wa.Top + 1, Math.Min(wa.Bottom - eh - 2, cur.Y - _dragGrabOffset.Y));
                    _eyeSettings.HasCustomPos = true;
                    _eyeSettings.CustomX = nx;
                    _eyeSettings.CustomY = ny;
                    RefreshEyeOverlay();
                    return;
                }
            }

            bool eyeNeedsRedraw = false;
            bool mouseDown = leftHeld || ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0);
            if (mouseDown && !_prevMouseDown)
            {
                TriggerBlink();
                TriggerHeadClickReaction();
                eyeNeedsRedraw = true;
            }
            _prevMouseDown = mouseDown;

            _idleBlinkCounter--;
            if (_idleBlinkCounter <= 0)
            {
                TriggerBlink();
                _idleBlinkCounter = _tickTimer.Interval > 40 ? _rng.Next(60, 120) : _rng.Next(260, 520);
            }

            if (_blinkDir == 1)
            {
                _blinkAmount += 0.24f;
                if (_blinkAmount >= 1f) { _blinkAmount = 1f; _blinkDir = -1; }
                eyeNeedsRedraw = true;
            }
            else if (_blinkDir == -1)
            {
                _blinkAmount -= 0.18f;
                if (_blinkAmount <= 0f) { _blinkAmount = 0f; _blinkDir = 0; }
                eyeNeedsRedraw = true;
            }

            Point cursor = Cursor.Position;
            if (cursor != _prevCursorPos)
            {
                int dxMove = cursor.X - _prevCursorPos.X;
                _prevCursorPos = cursor;
                _stationaryFrames = 0;
                ResetIdleActivity();
                if (_tickTimer.Interval != 16) _tickTimer.Interval = 16;

                // Playful horizontal mouse-wiggle -> triggers interactive Head Shake!
                if (IsHeadMode && _eyeSettings.HeadMotionEnabled && !_isDraggingEye && Math.Abs(dxMove) >= 14)
                {
                    int dir = dxMove > 0 ? 1 : -1;
                    long nowW = DateTime.UtcNow.Ticks;
                    if (_wiggleStartTicks == 0 || (nowW - _wiggleStartTicks) / 10000.0 > 620.0)
                    {
                        _wiggleStartTicks = nowW;
                        _wiggleLastDir = dir;
                        _wiggleFlips = 1;
                    }
                    else if (dir != _wiggleLastDir)
                    {
                        _wiggleLastDir = dir;
                        _wiggleFlips++;
                        if (_wiggleFlips >= 4)
                        {
                            _wiggleFlips = 0;
                            _wiggleStartTicks = 0;
                            TriggerHeadShake();
                        }
                    }
                }
            }
            else
            {
                _stationaryFrames++;
            }

            // Configurable Inactivity Sleep Mode transition (+ instant Sleep Now preview!)
            double idleSec = (DateTime.UtcNow.Ticks - _lastActivityTicks) / 10000000.0;
            bool sleepAllowed = IsHeadMode ? _eyeSettings.HeadSleepEnabled : true;
            double sleepLimit = IsHeadMode ? Math.Max(5.0, (double)_eyeSettings.HeadSleepSeconds) : 15.0;
            bool shouldSleep = _forceSleepTest || (sleepAllowed && idleSec >= sleepLimit && !_expanded && !_isDraggingEye && !_isDropHovering && _headLaughTicks == 0);
            float targetSleep = shouldSleep ? 1.0f : 0.0f;
            if (Math.Abs(_sleepBlend - targetSleep) > 0.01f)
            {
                _sleepBlend += (targetSleep - _sleepBlend) * (shouldSleep ? 0.08f : 0.22f);
                eyeNeedsRedraw = true;
            }
            else if (_sleepBlend != targetSleep)
            {
                _sleepBlend = targetSleep;
            }

            // Joyful Double/Multi-Click Laugh envelope decay
            if (_headLaughTicks > 0)
            {
                double lSec = (DateTime.UtcNow.Ticks - _headLaughTicks) / 10000000.0;
                if (lSec >= _headLaughDuration)
                {
                    _headLaughTicks = 0;
                    _headLaughBlend = 0f;
                }
                else
                {
                    float fadeIn = (float)Math.Min(1.0, lSec / 0.14);
                    float fadeOut = (float)Math.Min(1.0, Math.Max(0.0, (_headLaughDuration - lSec) / 0.32));
                    _headLaughBlend = Math.Min(fadeIn, fadeOut);
                }
                eyeNeedsRedraw = true;
            }

            // Interactive Head-Shake envelope decay (0.78s smooth wobble)
            if (_headShakeTicks > 0)
            {
                double sSec = (DateTime.UtcNow.Ticks - _headShakeTicks) / 10000000.0;
                if (sSec >= 0.78)
                {
                    _headShakeTicks = 0;
                    _headShakeBlend = 0f;
                }
                else
                {
                    _headShakeBlend = (float)Math.Sin((sSec / 0.78) * Math.PI);
                }
                eyeNeedsRedraw = true;
            }

            // Click & wake-up spring decay
            if (_headClickBounce > 0.01f)
            {
                _headClickBounce = Math.Max(0f, _headClickBounce - (_tickTimer.Interval > 40 ? 0.16f : 0.075f));
                eyeNeedsRedraw = true;
            }
            if (_wakeBounce > 0.01f)
            {
                _wakeBounce = Math.Max(0f, _wakeBounce - 0.07f);
                eyeNeedsRedraw = true;
            }

            // Snake forked tongue animation (1.15s total duration on mouse click!)
            if (_snakeTongueTicks > 0)
            {
                double tongueSec = (DateTime.UtcNow.Ticks - _snakeTongueTicks) / 10000000.0;
                if (tongueSec >= 1.15)
                {
                    _snakeTongueTicks = 0;
                    _snakeTongueProg = 0f;
                }
                else
                {
                    _snakeTongueProg = (float)(tongueSec / 1.15);
                }
                eyeNeedsRedraw = true;
            }

            Rectangle eyeRect = GetEyeScreenRect();
            float eyeCenterX = eyeRect.X + eyeRect.Width / 2f;
            float eyeCenterY = eyeRect.Y + eyeRect.Height / 2f;
            float dx = cursor.X - eyeCenterX;
            float dy = cursor.Y - eyeCenterY;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float normDist = Math.Min(1f, dist / 260f);
            float targetLX = dist > 1f ? (dx / dist) * normDist : 0f;
            float targetLY = dist > 1f ? (dy / dist) * normDist : 0f;

            if (Math.Abs(targetLX - _lookX) > 0.008f || Math.Abs(targetLY - _lookY) > 0.008f)
            {
                _lookX += (targetLX - _lookX) * 0.25f;
                _lookY += (targetLY - _lookY) * 0.25f;
                eyeNeedsRedraw = true;
            }

            float dtSec = (_tickTimer.Interval > 40) ? 0.075f : 0.016f;
            _headPhase += dtSec * 1.9f;
            if (_headPhase > 10000f) _headPhase -= 10000f;

            float prevPhase = _eyeGlowPhase;
            _eyeGlowPhase += (_tickTimer.Interval > 40) ? 0.14f : 0.055f;
            if (_eyeGlowPhase > 6.28318f) _eyeGlowPhase -= 6.28318f;
            if (IsHeadMode || _sleepBlend > 0.05f || (EyeRenderer.HasAmbientAnimation(_eyeSettings.Shape) && Math.Abs(_eyeGlowPhase - prevPhase) > 0.01f))
            {
                eyeNeedsRedraw = true;
            }

            // Ghost Stealth Per-Pixel Alpha Fade when collapsed & idle
            if (!_isDraggingOutCard)
            {
                double desiredAlpha = 1.0;
                if (_eyeSettings.StealthIdle && !_expanded && !_isDropHovering && !_eyeCareBreakActive && dist > 165f)
                {
                    desiredAlpha = 0.45;
                }
                if (Math.Abs(_eyeMasterAlpha - desiredAlpha) > 0.02)
                {
                    _eyeMasterAlpha += (desiredAlpha - _eyeMasterAlpha) * 0.22;
                    eyeNeedsRedraw = true;
                }
                else if (_eyeMasterAlpha != desiredAlpha)
                {
                    _eyeMasterAlpha = desiredAlpha;
                    eyeNeedsRedraw = true;
                }
            }

            if (eyeNeedsRedraw) RefreshEyeOverlay();
            if (_dropdownPanel.Visible) _cardList.StepAnimation();

            bool canSleep = !_expanded &&
                            _blinkDir == 0 &&
                            _snakeTongueTicks == 0 &&
                            _headLaughTicks == 0 &&
                            _headShakeTicks == 0 &&
                            _headClickBounce < 0.02f &&
                            !_eyeMouseDown &&
                            !_isDraggingEye &&
                            !_isDropHovering &&
                            _stationaryFrames > 25 &&
                            (!_dropdownPanel.Visible || !_cardList.IsAnimating());
            int targetInterval = canSleep ? 75 : 16;
            if (_tickTimer.Interval != targetInterval) _tickTimer.Interval = targetInterval;
        }

        // -- Multi-Monitor Safe Vertical Stack Layout (32-Bit Layered Eye + Glass Dock) --

        private void UpdateLayoutBounds()
        {
            Rectangle eyeRect = GetEyeScreenRect();
            RefreshEyeOverlay();

            if (!_expanded && !_eyeCareBreakActive)
            {
                _customizePanel.Visible = false;
                _barPanel.Visible = false;
                _dropdownPanel.Visible = false;
                _eyeCareBanner.Visible = false;
                // Park dock offscreen while keeping Win32 Handle alive for Global Hotkey & Clipboard Listener!
                SetBounds(-32000, -32000, 1, 1);
                return;
            }

            Rectangle screen = Screen.FromPoint(new Point(eyeRect.X + eyeRect.Width / 2, eyeRect.Y + eyeRect.Height / 2)).Bounds;
            int width = _expanded ? DockW : EyeCareBannerW;
            int formX = Math.Max(screen.Left + 4, Math.Min(screen.Right - width - 4, eyeRect.X + (eyeRect.Width - width) / 2));
            int yCursor = 0;

            SuspendLayout();

            if (_eyeCareBreakActive)
            {
                _eyeCareBanner.Location = new Point((width - EyeCareBannerW) / 2, yCursor);
                _eyeCareBanner.Visible = true;
                yCursor += EyeCareBannerH;
            }
            else
            {
                _eyeCareBanner.Visible = false;
            }

            if (_expanded)
            {
                if (_customizeOpen)
                {
                    if (yCursor > 0) yCursor += 6;
                    _customizePanel.Location = new Point(0, yCursor);
                    _customizePanel.Visible = true;
                    yCursor += CustomizeH;
                }
                else
                {
                    _customizePanel.Visible = false;
                }

                if (yCursor > 0) yCursor += 6;
                _barPanel.Location = new Point(0, yCursor);
                _barPanel.Visible = true;
                yCursor += BarH;

                if (!_customizeOpen && !string.IsNullOrEmpty(_activeCategory))
                {
                    yCursor += 6;
                    _dropdownPanel.Location = new Point(0, yCursor);
                    _dropdownPanel.Visible = true;
                    yCursor += PanelH;
                }
                else
                {
                    _dropdownPanel.Visible = false;
                }

                yCursor += 2;
            }
            else
            {
                _customizePanel.Visible = false;
                _barPanel.Visible = false;
                _dropdownPanel.Visible = false;
            }

            int formY = eyeRect.Bottom + 4;
            if (formY + yCursor > screen.Bottom - 4)
            {
                // If Eye was dragged near bottom of screen, open Dock gracefully ABOVE the Eye!
                int aboveY = eyeRect.Top - yCursor - 4;
                formY = aboveY >= screen.Top + 4 ? aboveY : Math.Max(screen.Top + 4, screen.Bottom - yCursor - 4);
            }

            SetBounds(formX, formY, width, Math.Max(1, yCursor));
            ResumeLayout(true);
        }

        private void ExpandBar()
        {
            if (_autoPaused) return;
            _collapseTimer.Stop();
            _eyeMasterAlpha = 1.0;
            Opacity = 1.0;
            if (_tickTimer.Interval != 16) _tickTimer.Interval = 16;
            if (!_expanded)
            {
                _expanded = true;
                UpdateLayoutBounds();
            }
        }

        private void OpenCustomizePanel()
        {
            if (_autoPaused) return;
            _collapseTimer.Stop();
            _eyeMasterAlpha = 1.0;
            Opacity = 1.0;
            _expanded = true;
            _customizeOpen = true;
            _activeCategory = null;
            CloseQuickLook();
            InvalidateCategoryPills(); _barPanel.Invalidate(); _dropdownPanel.Invalidate();
            UpdateLayoutBounds();
        }

        private void CloseCustomizePanel()
        {
            _customizeOpen = false;
            UpdateLayoutBounds();
        }

        private void ToggleCustomizePanel()
        {
            if (_customizeOpen) CloseCustomizePanel();
            else OpenCustomizePanel();
        }

        private void Collapse()
        {
            _collapseTimer.Stop();
            if (!_expanded) return;
            CloseQuickLook();
            _expanded = false;
            _customizeOpen = false;
            _activeCategory = null;
            _eyeHovered = false;
            _pendingVaultMovePaths = null;
            _searchBox.Text = "";
            InvalidateCategoryPills(); _barPanel.Invalidate(); _dropdownPanel.Invalidate();
            UpdateLayoutBounds();
            RefreshEyeOverlay();
        }

        private void OnCollapseTimerTick(object sender, EventArgs e)
        {
            _collapseTimer.Stop();
            if (_isDraggingOutCard || _isDropHovering) return;
            if (_itemMenu.Visible || _eyeMenu.Visible) return;
            Point cur = Cursor.Position;
            Rectangle eyeBridge = GetEyeScreenRect();
            eyeBridge.Inflate(10, 10);
            if (eyeBridge.Contains(cur)) return;
            if ((_expanded || _eyeCareBreakActive) && Bounds.Contains(cur)) return;
            if (_searchBox.Focused && _searchBox.Text.Trim().Length > 0) return;
            if (_previewOverlay != null && _previewOverlay.Visible) return;
            if (_noteEditorOverlay != null && _noteEditorOverlay.Visible) return;
            if (_vaultLockOverlay != null && _vaultLockOverlay.Visible && (_vaultPassBox.Focused || _vaultConfirmBox.Focused)) return;
            Collapse();
        }

        private void OnGuardTimerTick(object sender, EventArgs e)
        {
            ApplyGuardEvaluation(_monitor.Evaluate());
        }

        private void ApplyGuardEvaluation(bool shouldPause)
        {
            int cpu = (int)Math.Round(_monitor.LastCpuPercent);
            int ram = _monitor.LastRamPercent;

            if (shouldPause && !_autoPaused)
            {
                _autoPaused = true;
                _store.SetPaused(true);
                Collapse();
                if (_eyeOverlay != null) _eyeOverlay.Hide();
                Hide();
                _guardTimer.Interval = 3000;
            }
            else if (!shouldPause && _autoPaused)
            {
                _autoPaused = false;
                _store.SetPaused(false);
                _guardTimer.Interval = 2500;
                Show();
                if (_eyeOverlay != null)
                {
                    _eyeOverlay.Show();
                    _eyeOverlay.TopMost = true;
                }
                TopMost = true;
                UpdateLayoutBounds();
            }

            UpdateStatusAndTrayText(cpu, ram);
        }

        private void ShowFlashStatus(string message, Color color)
        {
            if (_statusLabel == null) return;
            _statusLabel.Text = message;
            _statusLabel.ForeColor = color;
        }

        private void InvalidateCategoryPills()
        {
            foreach (KeyValuePair<string, SmoothPanel> kv in _catBoxes)
            {
                kv.Value.Invalidate();
            }
        }

        private void ShowCategory(string key)
        {
            if (_autoPaused) return;
            _collapseTimer.Stop();
            Opacity = 1.0;
            if (!_expanded) _expanded = true;

            bool changed = (_activeCategory != key) || _customizeOpen || !_dropdownPanel.Visible;
            if (!changed) return;

            CloseQuickLook();
            CloseNoteEditor();
            if (_vaultLockOverlay != null) _vaultLockOverlay.Visible = false;
            _customizeOpen = false;
            _activeCategory = key;
            _searchBox.Text = "";
            InvalidateCategoryPills(); _barPanel.Invalidate(); _dropdownPanel.Invalidate();

            CategoryMeta meta = FileIndexStore.GetCategoryMeta(key);
            _panelTitleLabel.Text = string.Format("{0} {1}", meta.Icon, meta.DisplayLabel);
            _panelTitleLabel.ForeColor = meta.Accent;

            _activeExtFilter = "ALL";
            RebuildFilterChips();
            UpdateLayoutBounds();

            if (key == "vault" && !_vault.IsUnlocked)
            {
                ShowVaultLockOverlay(_vault.IsConfigured ? 1 : 0);
                return;
            }
            RenderList();
        }

        private void RenderList()
        {
            if (string.IsNullOrEmpty(_activeCategory)) return;

            if (_activeCategory == "vault" && !_searchAllCategories)
            {
                if (!_vault.IsUnlocked)
                {
                    _panelHintLabel.Text = L10n.T("الخزنة مقفلة • مشفّرة بـ AES-256", "Vault locked • AES-256 encrypted");
                    ShowVaultLockOverlay(_vault.IsConfigured ? 1 : 0);
                    return;
                }
                List<IndexedItem> vItems = _vault.QueryVaultItems(_searchBox.Text);
                _panelHintLabel.Text = string.Format(
                    L10n.T("الخزنة ({0}) • اسحب أي ملف هنا لتشفيره • نقرة للفتح • يمين للاستعادة أو الحذف",
                           "Vault ({0}) • Drop files to encrypt • Click to open • Right-click to restore"),
                    vItems.Count);
                string vEmpty = L10n.T(
                    "🔐 الخزنة فارغة حالياً\r\nاضغط «➕ إضافة ملف» أو اسحب ملفاتك وصورك وتطبيقاتك وأفلتها هنا لتشفيرها وحمايتها بكلمة سر!",
                    "🔐 Vault is empty\r\nClick '➕ Add File' or drag files, photos & apps here to encrypt and lock them!");
                _cardList.SetData(vItems, new HashSet<string>(), vEmpty, false);
                return;
            }

            List<IndexedItem> items = _store.QueryItems(
                _activeCategory, _searchAllCategories, _searchBox.Text, _activeDriveFilter, _activeExtFilter, _activeSortMode);

            int total = items.Count;
            int shown = Math.Min(4, total);
            if (_activeCategory == "shelf" && !_searchAllCategories && _searchBox.Text.Length == 0)
            {
                _panelHintLabel.Text = total > 0
                    ? string.Format(L10n.T("الرف السريع ({0}) • اسحب أي ملف للخارج لإرساله لأي نافذة", "Drop Shelf ({0}) • Drag any item out to any window"), total)
                    : L10n.T("اسحب ملفاتك من سطح المكتب أو المتصفح وأفلتها فوق العين", "Drag files from Desktop or Browser and drop onto the Eye");
            }
            else if (_activeCategory == "clipboard" && !_searchAllCategories && _searchBox.Text.Length == 0)
            {
                _panelHintLabel.Text = string.Format(L10n.T("الحافظة ({0}) • نقرة لنسخ أي نص أو لون أو ملف مجدداً", "Clipboard ({0}) • Click to copy any text, color, or file"), total);
            }
            else if (_activeCategory == "notes" && !_searchAllCategories && _searchBox.Text.Length == 0)
            {
                _panelHintLabel.Text = string.Format(L10n.T("ملاحظات ({0}) • نقرة لتعديل أي ملاحظة أو ➕ لكتابة جديدة", "Notes ({0}) • Click to edit or ➕ to write a new note"), total);
            }
            else
            {
                _panelHintLabel.Text = total > 4
                    ? string.Format(L10n.T("عرض {0} من {1} • مرّر أو استخدم ↑↓", "Showing {0} of {1} • Scroll or use ↑↓"), shown, total)
                    : string.Format(L10n.T("الإجمالي: {0}", "Total: {0}"), total);
            }

            string emptyMsg;
            if (_store.IsScanning)
                emptyMsg = L10n.T("جاري فحص الأقراص وتجهيز الفهرس...", "Scanning drives and building index...");
            else if (_activeCategory == "shelf" && _searchBox.Text.Length == 0)
                emptyMsg = L10n.T("🧲 الرف السريع فارغ حالياً\r\nاسحب أي ملف أو صورة أو مجلد وأفلته فوق العين للاحتفاظ به هنا ونقله بين البرامج!", "🧲 Drop Shelf is empty\r\nDrag and drop any file, image, or folder onto the Eye to hold and move it between apps!");
            else if (_activeCategory == "clipboard" && _searchBox.Text.Length == 0)
                emptyMsg = L10n.T("📋 الحافظة الذكية جاهزة\r\nانسخ أي نص أو رابط أو لون (#HEX) أو ملف ليظهر هنا تلقائياً!", "📋 Smart Clipboard is ready\r\nCopy any text, link, #HEX color, or file to capture it here automatically!");
            else if (_activeCategory == "notes" && _searchBox.Text.Length == 0)
                emptyMsg = L10n.T("📝 لا توجد ملاحظات بعد\r\nاضغط على (➕ ملاحظة جديدة) بالأعلى لكتابة ملاحظتك الأولى!", "📝 No notes yet\r\nClick (➕ New Note) above to write your first quick note!");
            else
                emptyMsg = L10n.T("لا توجد نتائج مطابقة للبحث", "No matching results found");

            bool autoSelect = _searchBox.Text.Trim().Length > 0;
            _cardList.SetData(items, _store.GetPinnedSnapshot(), emptyMsg, autoSelect);
        }

        // -- Smart Card & File Action Execution --

        private void SafeSetClipboardText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _suppressClipboardUntilTicks = DateTime.UtcNow.Ticks + TimeSpan.FromMilliseconds(500).Ticks;
            try { Clipboard.SetText(text); } catch { }
        }

        private void CopyItemDirectlyToClipboard(IndexedItem item)
        {
            if (item == null) return;
            _suppressClipboardUntilTicks = DateTime.UtcNow.Ticks + TimeSpan.FromMilliseconds(500).Ticks;
            if (item.ActionKind == CardActionKind.VaultItem)
            {
                VaultEntry ve = _vault.GetEntryById(item.Path);
                if (ve == null) return;
                try
                {
                    if (ve.EntryKind == "IMAGE")
                    {
                        byte[] imgBytes = _vault.DecryptEntryToMemory(ve.Id, 20 * 1024 * 1024);
                        if (imgBytes != null)
                        {
                            using (MemoryStream ms = new MemoryStream(imgBytes))
                            using (Image img = Image.FromStream(ms))
                            {
                                Clipboard.SetImage(img);
                            }
                            Array.Clear(imgBytes, 0, imgBytes.Length);
                            ShowFlashStatus(L10n.T("📋 تم نسخ الصورة المشفّرة للحافظة ✓", "📋 Decrypted image copied ✓"), ColSuccess);
                            return;
                        }
                    }
                    else if (FileIndexStore.PreviewableTextExts.Contains((Path.GetExtension(ve.Name) ?? "").ToLowerInvariant()))
                    {
                        byte[] txtBytes = _vault.DecryptEntryToMemory(ve.Id, 4 * 1024 * 1024);
                        if (txtBytes != null)
                        {
                            Clipboard.SetText(DecodeBytesSmart(txtBytes));
                            Array.Clear(txtBytes, 0, txtBytes.Length);
                            ShowFlashStatus(L10n.T("📋 تم نسخ النص المشفّر للحافظة ✓", "📋 Decrypted text copied ✓"), ColSuccess);
                            return;
                        }
                    }
                    string tmpCopy = _vault.DecryptEntryToTempFile(ve.Id);
                    if (!string.IsNullOrEmpty(tmpCopy) && (File.Exists(tmpCopy) || Directory.Exists(tmpCopy)))
                    {
                        StringCollection sc = new StringCollection();
                        sc.Add(tmpCopy);
                        Clipboard.SetFileDropList(sc);
                        ShowFlashStatus(L10n.T("📎 تم نسخ الملف (جاهز للصق Ctrl+V) ✓", "📎 Decrypted file copied (Ctrl+V ready) ✓"), ColSuccess);
                    }
                }
                catch { }
                return;
            }

            try
            {
                if (item.ActionKind == CardActionKind.ClipboardText ||
                    item.ActionKind == CardActionKind.ClipboardColor ||
                    item.ActionKind == CardActionKind.ClipboardLink ||
                    item.ActionKind == CardActionKind.CalcResult ||
                    item.ActionKind == CardActionKind.NoteItem)
                {
                    Clipboard.SetText(item.ExtraPayload ?? item.Name ?? "");
                    ShowFlashStatus(L10n.T("📋 تم النسخ إلى الحافظة ✓", "📋 Copied to clipboard ✓"), ColSuccess);
                }
                else if (!string.IsNullOrEmpty(item.Path) && (File.Exists(item.Path) || Directory.Exists(item.Path)))
                {
                    StringCollection sc = new StringCollection();
                    sc.Add(item.Path);
                    Clipboard.SetFileDropList(sc);
                    ShowFlashStatus(L10n.T("📎 تم نسخ الملف (جاهز للصق Ctrl+V في أي برنامج) ✓", "📎 File copied (ready to paste with Ctrl+V) ✓"), ColSuccess);
                }
                else if (!string.IsNullOrEmpty(item.Path))
                {
                    Clipboard.SetText(item.Path);
                    ShowFlashStatus(L10n.T("📋 تم نسخ المسار ✓", "📋 Path copied ✓"), ColSuccess);
                }
            }
            catch { }
        }

        private void ActivateCardItem(IndexedItem item)
        {
            if (item == null) return;

            if (item.ActionKind == CardActionKind.VaultItem)
            {
                VaultEntry ve = _vault.GetEntryById(item.Path);
                if (ve == null) return;
                string ext = (Path.GetExtension(ve.Name) ?? "").ToLowerInvariant();
                if ((ve.EntryKind == "IMAGE" && ve.OriginalSize <= 50 * 1024 * 1024) ||
                    FileIndexStore.PreviewableTextExts.Contains(ext) ||
                    ve.EntryKind == "DIR_ZIP" ||
                    ext == ".zip" || ext == ".docx" || ext == ".xlsx" || ext == ".pptx")
                {
                    OpenQuickLook(item);
                    return;
                }
                OpenVaultItemExternal(item);
                return;
            }

            if (item.ActionKind == CardActionKind.NoteItem)
            {
                OpenNoteEditor(item);
                return;
            }

            if (item.ActionKind == CardActionKind.CalcResult)
            {
                SafeSetClipboardText(item.ExtraPayload ?? "");
                ShowFlashStatus(string.Format(L10n.T("🧮 تم نسخ النتيجة ({0}) ✓", "🧮 Copied result ({0}) ✓"), item.ExtraPayload), ColSuccess);
                TriggerBlink();
                return;
            }

            if (item.ActionKind == CardActionKind.ClipboardText ||
                item.ActionKind == CardActionKind.ClipboardColor ||
                item.ActionKind == CardActionKind.ClipboardLink)
            {
                SafeSetClipboardText(item.ExtraPayload ?? "");
                ShowFlashStatus(L10n.T("📋 تم النسخ للحافظة (جاهز للصق Ctrl+V) ✓", "📋 Copied to clipboard (Ctrl+V ready) ✓"), ColSuccess);
                TriggerBlink();
                return;
            }

            if (item.ActionKind == CardActionKind.ClipboardFile)
            {
                CopyItemDirectlyToClipboard(item);
                TriggerBlink();
                return;
            }

            if (item.ActionKind == CardActionKind.WebUrl)
            {
                OpenPath(item.ExtraPayload ?? item.Path);
                Collapse();
                return;
            }

            if (item.ActionKind == CardActionKind.SystemCommand)
            {
                ExecuteSystemCommand(item.ExtraPayload ?? item.Path);
                return;
            }

            LaunchItem(item.Path);
        }

        private void ExecuteSystemCommand(string cmd)
        {
            try
            {
                if (cmd == "cmd:lock")
                {
                    Collapse();
                    NativeMethods.LockWorkStation();
                }
                else if (cmd == "cmd:snip")
                {
                    Collapse();
                    Process.Start("explorer.exe", "ms-screenclip:");
                }
                else if (cmd == "cmd:recycle")
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try { NativeMethods.SHEmptyRecycleBin(IntPtr.Zero, null, NativeMethods.SHERB_NOCONFIRMATION | NativeMethods.SHERB_NOPROGRESSUI); }
                        catch { }
                    });
                    ShowFlashStatus(L10n.T("🗑️ تم إفراغ سلة المحذوفات ✓", "🗑️ Recycle Bin emptied ✓"), ColSuccess);
                }
                else if (cmd == "cmd:taskmgr")
                {
                    Collapse();
                    Process.Start("taskmgr.exe");
                }
                else if (cmd == "cmd:settings")
                {
                    Collapse();
                    Process.Start("explorer.exe", "ms-settings:");
                }
                else if (cmd == "cmd:eyecare")
                {
                    Collapse();
                    StartEyeCareBreak();
                }
            }
            catch { }
        }

        private void LaunchItem(string path)
        {
            if (!OpenPath(path))
            {
                _store.RemoveMissing(path);
                UpdateCounts();
                _statusLabel.Text = L10n.T("الملف غير موجود (تمت إزالته)", "File missing (removed)");
                _statusLabel.ForeColor = ColDanger;
                RenderList();
                return;
            }
            _store.RecordUsage(path);
            RenderList();
        }

        private static bool OpenPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    ProcessStartInfo wpsi = new ProcessStartInfo();
                    wpsi.FileName = path;
                    wpsi.UseShellExecute = true;
                    Process.Start(wpsi);
                    return true;
                }
                catch { return false; }
            }
            if (path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Process.Start("explorer.exe", path);
                    return true;
                }
                catch { return false; }
            }
            if (!File.Exists(path) && !Directory.Exists(path)) return false;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = path;
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }

        private static void RevealInExplorer(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) ||
                    path.StartsWith("clip://", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("note://", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("vault://", StringComparison.OrdinalIgnoreCase))
                    return;
                if (path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
                {
                    Process.Start("explorer.exe", "shell:AppsFolder");
                }
                else if (File.Exists(path))
                    Process.Start("explorer.exe", string.Format("/select,\"{0}\"", path));
                else if (Directory.Exists(path))
                    Process.Start("explorer.exe", string.Format("\"{0}\"", path));
                else
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                        Process.Start("explorer.exe", string.Format("\"{0}\"", dir));
                }
            }
            catch { }
        }

        private void TriggerScan()
        {
            if (_store.IsScanning) return;
            _statusLabel.Text = L10n.T("جاري الفحص...", "Scanning...");
            _statusLabel.ForeColor = ColAccent;

            _store.StartScan(
                delegate(string msg)
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (IsDisposed) return;
                            _statusLabel.Text = msg;
                            _statusLabel.ForeColor = ColAccent;
                        });
                    }
                    catch { }
                },
                delegate
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (IsDisposed) return;
                            UpdateCounts();
                            RebuildFilterChips();
                            _statusLabel.Text = L10n.T("تم التحديث ✓", "Index updated ✓");
                            _statusLabel.ForeColor = ColSuccess;
                            if (!string.IsNullOrEmpty(_activeCategory)) RenderList();
                        });
                    }
                    catch { }
                });
        }

        private void UpdateCounts()
        {
            Dictionary<string, int> counts = _store.GetCounts();
            foreach (KeyValuePair<string, Label> kv in _catCountLabels)
            {
                if (kv.Key == "vault")
                {
                    kv.Value.Text = (_vault != null && _vault.IsUnlocked) ? _vault.ItemCount.ToString() : "🔒";
                    continue;
                }
                int val;
                counts.TryGetValue(kv.Key, out val);
                kv.Value.Text = val.ToString();
            }
        }

        private void CleanupNativeHandles()
        {
            if (_cleanedUp) return;
            _cleanedUp = true;
            _tickTimer.Stop();
            _guardTimer.Stop();
            _collapseTimer.Stop();
            _clipDebounceTimer.Stop();
            _eyeCareTimer.Stop();
            if (_multiClickResolveTimer != null) _multiClickResolveTimer.Stop();
            try { SystemEvents.SessionSwitch -= OnWindowsSessionSwitch; } catch { }
            if (_vault != null) _vault.LockVault();
            ThumbnailProvider.ClearVaultCache();
            _store.StopRealtimeWatchers();
            DisposePreviewBitmap();
            if (_eyeOverlay != null && !_eyeOverlay.IsDisposed)
            {
                try { _eyeOverlay.Close(); _eyeOverlay.Dispose(); } catch { }
            }
            try { NativeMethods.UnregisterHotKey(Handle, HotkeyIdPrimary); } catch { }
            try { NativeMethods.UnregisterHotKey(Handle, HotkeyIdFallback); } catch { }
            try { NativeMethods.RemoveClipboardFormatListener(Handle); } catch { }
            _store.Save();
            _store.SaveShelf();
            _store.SaveClipboard();
            _store.SaveNotes();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }

        private void ExitApp()
        {
            RestartForLanguage = false;
            CleanupNativeHandles();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            CleanupNativeHandles();
            base.OnFormClosing(e);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\EyeDock_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew) return;
                try { NativeMethods.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try
                {
                    bool keepRunning = true;
                    bool reopenStudio = false;
                    string reopenCat = null;
                    while (keepRunning)
                    {
                        using (EyeDockForm form = new EyeDockForm(reopenStudio, reopenCat))
                        {
                            Application.Run(form);
                            keepRunning = form.RestartForLanguage;
                            reopenStudio = form.ReopenStudioAfterRestart;
                            reopenCat = form.ReopenCategoryAfterRestart;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("EyeDock Startup Error:" + Environment.NewLine + ex.Message, "EyeDock v8.2", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
