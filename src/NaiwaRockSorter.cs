using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Point = System.Windows.Point;

namespace NaiwaRockSorter
{
    internal enum AppState
    {
        RockIdle,
        RockOpening,
        NaiwaPopOut,
        AskConfirm,
        RefuseReturn,
        SnakeEating,
        ReturnToRock,
        RockClosing,
        SortReveal
    }

    internal enum AudioLaughMode
    {
        Burst02s = 0,
        ContinuousLaugh = 1,
        Muted = 2
    }

    internal static class Native
    {
        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int SM_XVIRTUALSCREEN = 76;
        public const int SM_YVIRTUALSCREEN = 77;
        public const int SM_CXVIRTUALSCREEN = 78;
        public const int SM_CYVIRTUALSCREEN = 79;

        public const uint PROCESS_VM_OPERATION = 0x0008;
        public const uint PROCESS_VM_READ = 0x0010;
        public const uint PROCESS_VM_WRITE = 0x0020;
        public const uint MEM_COMMIT = 0x1000;
        public const uint MEM_RELEASE = 0x8000;
        public const uint PAGE_READWRITE = 0x04;

        public const int LVM_FIRST = 0x1000;
        public const int LVM_GETITEMCOUNT = LVM_FIRST + 4;
        public const int LVM_GETITEMPOSITION = LVM_FIRST + 16;
        public const int LVM_SETITEMPOSITION32 = LVM_FIRST + 49;
        public const int LVM_SETEXTENDEDLISTVIEWSTYLE = LVM_FIRST + 54;
        public const int LVM_GETEXTENDEDLISTVIEWSTYLE = LVM_FIRST + 55;
        public const int LVM_GETITEMTEXTW = LVM_FIRST + 115;

        public const int LVS_AUTOARRANGE = 0x0100;
        public const int LVS_EX_SNAPTOGRID = 0x00080000;
        public const int LVIF_TEXT = 0x0001;
        public const int WM_COMMAND = 0x0111;
        public const int IDM_VIEW_AUTOARRANGE = 0x7071;

        public const uint SHGFI_ICON = 0x000000100;
        public const uint SHGFI_LARGEICON = 0x000000000;
        public const uint SHGFI_PIDL = 0x000000008;
        public const int CSIDL_DRIVES = 0x0011;
        public const int CSIDL_BITBUCKET = 0x000A;
        public const int CSIDL_CONTROLS = 0x0003;
        public const int CSIDL_NETWORK = 0x0012;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LVITEM
        {
            public uint mask;
            public int iItem;
            public int iSubItem;
            public uint state;
            public uint stateMask;
            public IntPtr pszText;
            public int cchTextMax;
            public int iImage;
            public IntPtr lParam;
            public int iIndent;
            public int iGroupId;
            public uint cColumns;
            public IntPtr puColumns;
            public IntPtr piColFmt;
            public int iGroup;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("shcore.dll")]
        public static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out IntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out IntPtr lpNumberOfBytesRead);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SHGetFileInfo(IntPtr pidl, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll")]
        public static extern int SHGetSpecialFolderLocation(IntPtr hwndOwner, int nFolder, out IntPtr ppidl);

        [DllImport("ole32.dll")]
        public static extern void CoTaskMemFree(IntPtr pv);
    }

    internal class DesktopIconItem
    {
        public int Index;
        public string Name;
        public string FullPath;
        public int Category; // 0=System, 1=Folder, 2=App/Shortcut, 3=Doc, 4=Media/Img, 5=Other
        public Native.POINT OrigClientPos;
        public Native.POINT ScreenPos;
        public Native.POINT SortedClientPos;
        public Native.POINT SortedScreenPos;
        public BitmapSource IconBitmap;
        public bool IsDemo;
        public bool Eaten;
        public bool SwallowedIntoPit;
        public UIElement SnakeVisual;
        public TranslateTransform SnakeTranslate;
        public ScaleTransform SnakeScale;
        public RotateTransform SnakeRotate;
        public int SnakeSlot; // 1..N behind Naiwa
    }

    internal static class DesktopIconBridge
    {
        public static bool FindDesktopHandles(out IntPtr defView, out IntPtr listView)
        {
            defView = IntPtr.Zero;
            listView = IntPtr.Zero;

            IntPtr progman = Native.FindWindow("Progman", null);
            if (progman != IntPtr.Zero)
            {
                IntPtr dv = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv != IntPtr.Zero)
                {
                    IntPtr lv = Native.FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
                    if (lv != IntPtr.Zero)
                    {
                        defView = dv;
                        listView = lv;
                        return true;
                    }
                }
            }

            IntPtr foundDv = IntPtr.Zero;
            IntPtr foundLv = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                IntPtr dv = Native.FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv != IntPtr.Zero)
                {
                    IntPtr lv = Native.FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
                    if (lv != IntPtr.Zero)
                    {
                        foundDv = dv;
                        foundLv = lv;
                        return false;
                    }
                }
                return true;
            }, IntPtr.Zero);

            defView = foundDv;
            listView = foundLv;
            return listView != IntPtr.Zero;
        }

        public static bool IsAutoArrangeOn(IntPtr listView)
        {
            if (listView == IntPtr.Zero) return false;
            int style = Native.GetWindowLong(listView, Native.GWL_STYLE);
            return (style & Native.LVS_AUTOARRANGE) != 0;
        }

        public static bool IsSnapToGridOn(IntPtr listView)
        {
            if (listView == IntPtr.Zero) return false;
            int ex = Native.SendMessage(listView, Native.LVM_GETEXTENDEDLISTVIEWSTYLE, IntPtr.Zero, IntPtr.Zero).ToInt32();
            return (ex & Native.LVS_EX_SNAPTOGRID) != 0;
        }

        public static void SetSnapToGrid(IntPtr listView, bool enabled)
        {
            if (listView == IntPtr.Zero) return;
            Native.SendMessage(listView, Native.LVM_SETEXTENDEDLISTVIEWSTYLE,
                new IntPtr(Native.LVS_EX_SNAPTOGRID),
                enabled ? new IntPtr(Native.LVS_EX_SNAPTOGRID) : IntPtr.Zero);
        }

        public static void DisableAutoArrangeIfNeeded(IntPtr defView, IntPtr listView)
        {
            if (defView == IntPtr.Zero || listView == IntPtr.Zero) return;
            if (IsAutoArrangeOn(listView))
            {
                Native.PostMessage(defView, Native.WM_COMMAND, new IntPtr(Native.IDM_VIEW_AUTOARRANGE), IntPtr.Zero);
                System.Threading.Thread.Sleep(80);
            }
        }

        public static void SetIconClientPosition(IntPtr listView, int index, int cx, int cy)
        {
            if (listView == IntPtr.Zero || index < 0) return;
            uint pid;
            Native.GetWindowThreadProcessId(listView, out pid);
            IntPtr hProc = Native.OpenProcess(Native.PROCESS_VM_OPERATION | Native.PROCESS_VM_WRITE, false, pid);
            if (hProc == IntPtr.Zero) return;
            IntPtr remotePt = IntPtr.Zero;
            try
            {
                int ptSize = Marshal.SizeOf(typeof(Native.POINT));
                remotePt = Native.VirtualAllocEx(hProc, IntPtr.Zero, (uint)ptSize, Native.MEM_COMMIT, Native.PAGE_READWRITE);
                if (remotePt == IntPtr.Zero) return;

                byte[] buf = new byte[ptSize];
                Buffer.BlockCopy(BitConverter.GetBytes(cx), 0, buf, 0, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(cy), 0, buf, 4, 4);
                IntPtr written;
                Native.WriteProcessMemory(hProc, remotePt, buf, (uint)ptSize, out written);
                Native.SendMessage(listView, Native.LVM_SETITEMPOSITION32, new IntPtr(index), remotePt);
            }
            finally
            {
                if (remotePt != IntPtr.Zero) Native.VirtualFreeEx(hProc, remotePt, 0, Native.MEM_RELEASE);
                Native.CloseHandle(hProc);
            }
        }

        public static void BatchSetIconClientPositions(IntPtr listView, List<DesktopIconItem> items, bool useOrig)
        {
            if (listView == IntPtr.Zero || items == null || items.Count == 0) return;
            uint pid;
            Native.GetWindowThreadProcessId(listView, out pid);
            IntPtr hProc = Native.OpenProcess(Native.PROCESS_VM_OPERATION | Native.PROCESS_VM_WRITE, false, pid);
            if (hProc == IntPtr.Zero) return;
            IntPtr remotePt = IntPtr.Zero;
            try
            {
                int ptSize = Marshal.SizeOf(typeof(Native.POINT));
                remotePt = Native.VirtualAllocEx(hProc, IntPtr.Zero, (uint)ptSize, Native.MEM_COMMIT, Native.PAGE_READWRITE);
                if (remotePt == IntPtr.Zero) return;
                byte[] buf = new byte[ptSize];
                IntPtr written;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].IsDemo) continue;
                    Native.POINT pt = useOrig ? items[i].OrigClientPos : items[i].SortedClientPos;
                    Buffer.BlockCopy(BitConverter.GetBytes(pt.X), 0, buf, 0, 4);
                    Buffer.BlockCopy(BitConverter.GetBytes(pt.Y), 0, buf, 4, 4);
                    Native.WriteProcessMemory(hProc, remotePt, buf, (uint)ptSize, out written);
                    Native.SendMessage(listView, Native.LVM_SETITEMPOSITION32, new IntPtr(items[i].Index), remotePt);
                }
            }
            finally
            {
                if (remotePt != IntPtr.Zero) Native.VirtualFreeEx(hProc, remotePt, 0, Native.MEM_RELEASE);
                Native.CloseHandle(hProc);
            }
        }

        public static List<DesktopIconItem> ReadAllRealIcons(IntPtr listView)
        {
            List<DesktopIconItem> list = new List<DesktopIconItem>();
            if (listView == IntPtr.Zero) return list;

            int count = Native.SendMessage(listView, Native.LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero).ToInt32();
            if (count <= 0) return list;

            Dictionary<string, string> fsMap = BuildDesktopFileMap();

            uint pid;
            Native.GetWindowThreadProcessId(listView, out pid);
            IntPtr hProc = Native.OpenProcess(Native.PROCESS_VM_OPERATION | Native.PROCESS_VM_READ | Native.PROCESS_VM_WRITE, false, pid);
            if (hProc == IntPtr.Zero) return list;

            IntPtr remotePt = IntPtr.Zero;
            IntPtr remoteLv = IntPtr.Zero;
            IntPtr remoteTxt = IntPtr.Zero;

            try
            {
                int ptSize = Marshal.SizeOf(typeof(Native.POINT));
                int lvSize = Marshal.SizeOf(typeof(Native.LVITEM));
                const int maxChars = 260;
                uint txtBytes = maxChars * 2;

                remotePt = Native.VirtualAllocEx(hProc, IntPtr.Zero, (uint)ptSize, Native.MEM_COMMIT, Native.PAGE_READWRITE);
                remoteLv = Native.VirtualAllocEx(hProc, IntPtr.Zero, (uint)lvSize, Native.MEM_COMMIT, Native.PAGE_READWRITE);
                remoteTxt = Native.VirtualAllocEx(hProc, IntPtr.Zero, txtBytes, Native.MEM_COMMIT, Native.PAGE_READWRITE);
                if (remotePt == IntPtr.Zero || remoteLv == IntPtr.Zero || remoteTxt == IntPtr.Zero) return list;

                byte[] ptBuf = new byte[ptSize];
                byte[] txtBuf = new byte[txtBytes];
                IntPtr bytesRW;

                for (int i = 0; i < count; i++)
                {
                    // Get icon client coordinates
                    Native.SendMessage(listView, Native.LVM_GETITEMPOSITION, new IntPtr(i), remotePt);
                    Native.ReadProcessMemory(hProc, remotePt, ptBuf, (uint)ptSize, out bytesRW);
                    int cx = BitConverter.ToInt32(ptBuf, 0);
                    int cy = BitConverter.ToInt32(ptBuf, 4);

                    Native.POINT scr = new Native.POINT(cx, cy);
                    Native.ClientToScreen(listView, ref scr);

                    // Get icon label text
                    Native.LVITEM lvi = new Native.LVITEM();
                    lvi.mask = Native.LVIF_TEXT;
                    lvi.iItem = i;
                    lvi.iSubItem = 0;
                    lvi.pszText = remoteTxt;
                    lvi.cchTextMax = maxChars;

                    byte[] lvBuf = StructToBytes(lvi);
                    Native.WriteProcessMemory(hProc, remoteLv, lvBuf, (uint)lvSize, out bytesRW);
                    int len = Native.SendMessage(listView, Native.LVM_GETITEMTEXTW, new IntPtr(i), remoteLv).ToInt32();
                    string label = "";
                    if (len > 0)
                    {
                        Native.ReadProcessMemory(hProc, remoteTxt, txtBuf, (uint)(Math.Min(len, maxChars - 1) * 2), out bytesRW);
                        label = Encoding.Unicode.GetString(txtBuf, 0, Math.Min(len, maxChars - 1) * 2);
                    }

                    string fullPath = LookupDesktopPath(fsMap, label);
                    int cat = ClassifyItem(label, fullPath);
                    BitmapSource ico = ExtractIconBitmap(label, fullPath, cat);

                    list.Add(new DesktopIconItem
                    {
                        Index = i,
                        Name = label,
                        FullPath = fullPath,
                        Category = cat,
                        OrigClientPos = new Native.POINT(cx, cy),
                        ScreenPos = scr,
                        IconBitmap = ico,
                        IsDemo = false
                    });
                }
            }
            finally
            {
                if (remotePt != IntPtr.Zero) Native.VirtualFreeEx(hProc, remotePt, 0, Native.MEM_RELEASE);
                if (remoteLv != IntPtr.Zero) Native.VirtualFreeEx(hProc, remoteLv, 0, Native.MEM_RELEASE);
                if (remoteTxt != IntPtr.Zero) Native.VirtualFreeEx(hProc, remoteTxt, 0, Native.MEM_RELEASE);
                Native.CloseHandle(hProc);
            }
            return list;
        }

        private static byte[] StructToBytes<T>(T obj)
        {
            int sz = Marshal.SizeOf(typeof(T));
            byte[] arr = new byte[sz];
            IntPtr ptr = Marshal.AllocHGlobal(sz);
            try
            {
                Marshal.StructureToPtr(obj, ptr, true);
                Marshal.Copy(ptr, arr, 0, sz);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
            return arr;
        }

        private static Dictionary<string, string> BuildDesktopFileMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] dirs = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };

            for (int d = 0; d < dirs.Length; d++)
            {
                if (string.IsNullOrEmpty(dirs[d]) || !Directory.Exists(dirs[d])) continue;
                try
                {
                    string[] entries = Directory.GetFileSystemEntries(dirs[d]);
                    for (int i = 0; i < entries.Length; i++)
                    {
                        string p = entries[i];
                        string name = System.IO.Path.GetFileName(p);
                        if (!map.ContainsKey(name)) map[name] = p;
                        string noExt = System.IO.Path.GetFileNameWithoutExtension(p);
                        if (!string.IsNullOrEmpty(noExt) && !map.ContainsKey(noExt)) map[noExt] = p;
                    }
                }
                catch { }
            }
            return map;
        }

        private static string LookupDesktopPath(Dictionary<string, string> map, string label)
        {
            if (string.IsNullOrEmpty(label)) return null;
            string p;
            if (map.TryGetValue(label, out p)) return p;
            if (map.TryGetValue(label + ".lnk", out p)) return p;
            return null;
        }

        public static int ClassifyItem(string label, string fullPath)
        {
            string lower = (label ?? "").ToLowerInvariant();
            if (lower == "此电脑" || lower == "this pc" || lower == "计算机" || lower == "我的电脑" ||
                lower == "回收站" || lower == "recycle bin" ||
                lower == "控制面板" || lower == "control panel" ||
                lower == "网络" || lower == "network" ||
                lower == Environment.UserName.ToLowerInvariant())
            {
                return 0; // System icons first
            }

            if (!string.IsNullOrEmpty(fullPath))
            {
                if (Directory.Exists(fullPath)) return 1; // Folders
                string ext = System.IO.Path.GetExtension(fullPath).ToLowerInvariant();
                if (ext == ".lnk" || ext == ".exe" || ext == ".url" || ext == ".msi" || ext == ".bat" || ext == ".cmd" || ext == ".appref-ms")
                    return 2; // Apps / Games / Shortcuts
                if (ext == ".doc" || ext == ".docx" || ext == ".xls" || ext == ".xlsx" || ext == ".ppt" || ext == ".pptx" ||
                    ext == ".pdf" || ext == ".txt" || ext == ".md" || ext == ".csv" || ext == ".wps" || ext == ".et" || ext == ".dps")
                    return 3; // Documents
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".gif" || ext == ".webp" || ext == ".bmp" ||
                    ext == ".svg" || ext == ".psd" || ext == ".mp4" || ext == ".mov" || ext == ".mkv" || ext == ".avi" ||
                    ext == ".mp3" || ext == ".wav" || ext == ".flac")
                    return 4; // Images / Video / Audio
            }
            return 5; // Archives & Others
        }

        private static BitmapSource ExtractIconBitmap(string label, string fullPath, int category)
        {
            IntPtr hIcon = IntPtr.Zero;
            try
            {
                Native.SHFILEINFO shfi = new Native.SHFILEINFO();
                if (!string.IsNullOrEmpty(fullPath))
                {
                    Native.SHGetFileInfo(fullPath, 0, ref shfi, (uint)Marshal.SizeOf(shfi), Native.SHGFI_ICON | Native.SHGFI_LARGEICON);
                    hIcon = shfi.hIcon;
                }
                else if (category == 0)
                {
                    string lower = (label ?? "").ToLowerInvariant();
                    int csidl = Native.CSIDL_DRIVES;
                    if (lower.Contains("回收站") || lower.Contains("recycle")) csidl = Native.CSIDL_BITBUCKET;
                    else if (lower.Contains("控制面板") || lower.Contains("control")) csidl = Native.CSIDL_CONTROLS;
                    else if (lower.Contains("网络") || lower.Contains("network")) csidl = Native.CSIDL_NETWORK;

                    IntPtr pidl;
                    if (Native.SHGetSpecialFolderLocation(IntPtr.Zero, csidl, out pidl) == 0 && pidl != IntPtr.Zero)
                    {
                        try
                        {
                            Native.SHGetFileInfo(pidl, 0, ref shfi, (uint)Marshal.SizeOf(shfi), Native.SHGFI_PIDL | Native.SHGFI_ICON | Native.SHGFI_LARGEICON);
                            hIcon = shfi.hIcon;
                        }
                        finally { Native.CoTaskMemFree(pidl); }
                    }
                }

                if (hIcon != IntPtr.Zero)
                {
                    BitmapSource bs = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    bs.Freeze();
                    return bs;
                }
            }
            catch { }
            finally
            {
                if (hIcon != IntPtr.Zero) Native.DestroyIcon(hIcon);
            }
            return null;
        }
    }

    internal class AudioEngine
    {
        private readonly string _sfxDir;
        private readonly List<MediaPlayer> _oneShots = new List<MediaPlayer>();
        private MediaPlayer _loopPlayer;
        private int _burstCursor = 0;
        private DateTime _lastBurstTime = DateTime.MinValue;

        public AudioEngine(string baseDir)
        {
            _sfxDir = System.IO.Path.Combine(baseDir, "sfx");
        }

        public void PlayFile(string fileName, double volume)
        {
            string path = System.IO.Path.Combine(_sfxDir, fileName);
            if (!File.Exists(path)) return;
            try
            {
                MediaPlayer mp = new MediaPlayer();
                mp.Volume = volume;
                mp.Open(new Uri(path, UriKind.Absolute));
                mp.MediaEnded += delegate { mp.Close(); _oneShots.Remove(mp); };
                mp.MediaFailed += delegate { mp.Close(); _oneShots.Remove(mp); };
                _oneShots.Add(mp);
                mp.Play();
            }
            catch { }
        }

        public void PlayEatBurst(AudioLaughMode mode)
        {
            if (mode == AudioLaughMode.Muted) return;
            if (mode == AudioLaughMode.ContinuousLaugh) return; // Continuous loop handles laugh

            DateTime now = DateTime.UtcNow;
            if ((now - _lastBurstTime).TotalMilliseconds < 155) return;
            _lastBurstTime = now;

            string[] clips = new string[]
            {
                "real_eat_plus_02s_laugh.wav",
                "real_laugh_02s_a.wav",
                "real_laugh_02s_b.wav",
                "real_laugh_02s_c.wav"
            };
            string pick = clips[_burstCursor % clips.Length];
            _burstCursor++;
            PlayFile(pick, 0.92);
        }

        public void StartContinuousLaugh()
        {
            StopContinuousLaugh();
            string path = System.IO.Path.Combine(_sfxDir, "real_laugh_full.wav");
            if (!File.Exists(path)) return;
            try
            {
                _loopPlayer = new MediaPlayer();
                _loopPlayer.Volume = 0.88;
                _loopPlayer.Open(new Uri(path, UriKind.Absolute));
                _loopPlayer.MediaEnded += delegate
                {
                    if (_loopPlayer != null)
                    {
                        _loopPlayer.Position = TimeSpan.Zero;
                        _loopPlayer.Play();
                    }
                };
                _loopPlayer.Play();
            }
            catch { }
        }

        public void StopContinuousLaugh()
        {
            if (_loopPlayer != null)
            {
                try { _loopPlayer.Stop(); _loopPlayer.Close(); } catch { }
                _loopPlayer = null;
            }
        }
    }

    public class ActionOverlayWindow : Window
    {
        public Canvas RootCanvas { get; private set; }
        public Canvas SnakeCanvas { get; private set; }
        public Canvas NaiwaCanvas { get; private set; }
        public Canvas FxCanvas { get; private set; }

        public ActionOverlayWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;

            RootCanvas = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            SnakeCanvas = new Canvas { IsHitTestVisible = false };
            NaiwaCanvas = new Canvas { IsHitTestVisible = false };
            FxCanvas = new Canvas { IsHitTestVisible = false };
            RootCanvas.Children.Add(SnakeCanvas);
            RootCanvas.Children.Add(NaiwaCanvas);
            RootCanvas.Children.Add(FxCanvas);
            Content = RootCanvas;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE,
                ex | Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
        }
    }

    public class MainController
    {
        private readonly string _baseDir;
        private readonly AudioEngine _audio;
        private readonly Random _rng = new Random();

        private ActionOverlayWindow _overlay;
        private Window _rockWindow;
        private System.Windows.Controls.Image _rockImg;
        private System.Windows.Controls.Image _bubbleNaiwaImg;
        private Border _dialogBubble;
        private TextBlock _bubbleTextBlock;
        private StackPanel _bubbleBtnsPanel;
        private System.Windows.Forms.NotifyIcon _trayIcon;

        // Preloaded lossless RGBA PNG frame sequences
        private List<BitmapImage> _fRockIdle;
        private List<BitmapImage> _fRockOpen;
        private List<BitmapImage> _fRockClose;
        private List<BitmapImage> _fPopOut;
        private List<BitmapImage> _fCrawlR;
        private List<BitmapImage> _fCrawlL;
        private List<BitmapImage> _fLaugh02R;
        private List<BitmapImage> _fLaugh02L;
        private List<BitmapImage> _fLaughFull;
        private List<BitmapImage> _fLaughFullL;
        private BitmapImage _imgChompR;
        private BitmapImage _imgChompL;
        private BitmapImage _imgAskIdle;
        private BitmapImage _imgRockOpened;

        // Virtual screen & DPI mapping
        private double _dpiInvX = 1.0, _dpiInvY = 1.0;
        private int _virtLeftPx, _virtTopPx, _virtWidthPx, _virtHeightPx;

        // State machine
        private AppState _state = AppState.RockIdle;
        private double _stateTime = 0;
        private double _idleClock = 0;
        private DateTime _lastRender = DateTime.UtcNow;

        // Settings
        private AudioLaughMode _audioMode = AudioLaughMode.Burst02s;
        private double _crawlSpeedDip = 940.0; // Fast & funny!

        // Desktop icons state
        private IntPtr _defView = IntPtr.Zero;
        private IntPtr _listView = IntPtr.Zero;
        private bool _origSnapToGrid = false;
        private List<DesktopIconItem> _icons = new List<DesktopIconItem>();
        private List<DesktopIconItem> _lastRunBackup = new List<DesktopIconItem>();
        private List<DesktopIconItem> _sortedOrder = new List<DesktopIconItem>();
        private List<DesktopIconItem> _eatenSnake = new List<DesktopIconItem>();
        private int _revealIndex = 0;
        private double _revealAccum = 0;

        // Naiwa live actor during SnakeEating / ReturnToRock
        private System.Windows.Controls.Image _naiwaActor;
        private TranslateTransform _naiwaTrans;
        private ScaleTransform _naiwaScale;
        private Point _naiwaPosDip;
        private bool _facingRight = true;
        private double _crawlAnimClock = 0;
        private double _chompFlashTimer = 0;
        private double _laughFlashTimer = 0; // 0.20s stand-up real laugh while STILL MOVING!
        private int _laughFrameIdx = 0;
        private double _laughFrameClock = 0;
        private double _victoryLaughClock = 0;
        private double _postSwallowTimer = 0;
        private bool _returnLaughStarted = false;
        private DesktopIconItem _currentTarget = null;
        private bool _naiwaEnteredPit = false;

        // Snake polyline path history
        private readonly List<Point> _pathHistory = new List<Point>();

        public MainController(string baseDir)
        {
            _baseDir = baseDir;
            _audio = new AudioEngine(baseDir);
        }

        public void Start()
        {
            LoadAllFrames();
            SetupOverlayWindow();
            SetupRockWindow();
            SetupTrayIcon();
            CompositionTarget.Rendering += OnRenderFrame;
        }

        private List<BitmapImage> LoadFrameFolder(string folderName)
        {
            List<BitmapImage> list = new List<BitmapImage>();
            string dir = System.IO.Path.Combine(_baseDir, "frames", folderName);
            if (!Directory.Exists(dir)) return list;
            string[] files = Directory.GetFiles(dir, "*.png");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                list.Add(LoadFrozenBitmap(files[i]));
            }
            return list;
        }

        private BitmapImage LoadFrozenBitmap(string path)
        {
            BitmapImage bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.UriSource = new Uri(path, UriKind.Absolute);
            bi.EndInit();
            bi.Freeze();
            return bi;
        }

        private void LoadAllFrames()
        {
            _fRockIdle = LoadFrameFolder("01_rock_idle");
            _fRockOpen = LoadFrameFolder("02_rock_open");
            _fRockClose = LoadFrameFolder("03_rock_close");
            _fPopOut = LoadFrameFolder("04_naiwa_popout_real_laugh");
            _fCrawlR = LoadFrameFolder("05_naiwa_crawl_fast_right");
            _fCrawlL = LoadFrameFolder("06_naiwa_crawl_fast_left");
            _fLaugh02R = LoadFrameFolder("09_naiwa_real_laugh_02s");
            _fLaugh02L = LoadFrameFolder("09_naiwa_real_laugh_02s_left");
            _fLaughFull = LoadFrameFolder("10_naiwa_real_laugh_full");
            _fLaughFullL = LoadFrameFolder("10_naiwa_real_laugh_full_left");

            string chompR = System.IO.Path.Combine(_baseDir, "frames", "eat_chomp_right", "frame_01.png");
            string chompL = System.IO.Path.Combine(_baseDir, "frames", "eat_chomp_left", "frame_01.png");
            if (File.Exists(chompR)) _imgChompR = LoadFrozenBitmap(chompR);
            if (File.Exists(chompL)) _imgChompL = LoadFrozenBitmap(chompL);

            string askPath = System.IO.Path.Combine(_baseDir, "gifs", "04b_naiwa_ask_idle.png");
            if (File.Exists(askPath)) _imgAskIdle = LoadFrozenBitmap(askPath);
            string openPath = System.IO.Path.Combine(_baseDir, "gifs", "02b_rock_opened_static.png");
            if (File.Exists(openPath)) _imgRockOpened = LoadFrozenBitmap(openPath);
        }

        private void SetupOverlayWindow()
        {
            _virtLeftPx = Native.GetSystemMetrics(Native.SM_XVIRTUALSCREEN);
            _virtTopPx = Native.GetSystemMetrics(Native.SM_YVIRTUALSCREEN);
            _virtWidthPx = Native.GetSystemMetrics(Native.SM_CXVIRTUALSCREEN);
            _virtHeightPx = Native.GetSystemMetrics(Native.SM_CYVIRTUALSCREEN);
            if (_virtWidthPx <= 0) _virtWidthPx = 1920;
            if (_virtHeightPx <= 0) _virtHeightPx = 1080;

            _overlay = new ActionOverlayWindow();
            _overlay.Left = 0;
            _overlay.Top = 0;
            _overlay.Width = 100;
            _overlay.Height = 100;
            _overlay.Show();

            PresentationSource src = PresentationSource.FromVisual(_overlay);
            if (src != null && src.CompositionTarget != null)
            {
                Matrix m = src.CompositionTarget.TransformFromDevice;
                _dpiInvX = m.M11;
                _dpiInvY = m.M22;
            }

            _overlay.Left = _virtLeftPx * _dpiInvX;
            _overlay.Top = _virtTopPx * _dpiInvY;
            _overlay.Width = _virtWidthPx * _dpiInvX;
            _overlay.Height = _virtHeightPx * _dpiInvY;
        }

        private Point ScreenPxToOverlayDip(int px, int py)
        {
            return new Point((px - _virtLeftPx) * _dpiInvX, (py - _virtTopPx) * _dpiInvY);
        }

        private void SetupRockWindow()
        {
            // Interactive window holding Patrick's Rock + Naiwa PopOut + Benchmark Green-Border Dialog Bubble
            _rockWindow = new Window
            {
                Title = "派大星奶蛙整理桌面",
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                Topmost = true,
                ShowInTaskbar = false,
                ResizeMode = ResizeMode.NoResize,
                Width = 360,
                Height = 440
            };

            Canvas c = new Canvas { Width = 360, Height = 440, Background = Brushes.Transparent };

            // Patrick's Rock at bottom of interactive window
            _rockImg = new System.Windows.Controls.Image
            {
                Width = 285,
                Height = 218,
                Stretch = Stretch.Uniform,
                Source = _fRockIdle.Count > 0 ? _fRockIdle[0] : null,
                Cursor = Cursors.Hand
            };
            Canvas.SetLeft(_rockImg, 40);
            Canvas.SetTop(_rockImg, 215);
            c.Children.Add(_rockImg);

            // Naiwa popping out / standing right in the open pit
            _bubbleNaiwaImg = new System.Windows.Controls.Image
            {
                Width = 155,
                Height = 155,
                Stretch = Stretch.Uniform,
                Visibility = Visibility.Hidden,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(_bubbleNaiwaImg, 148);
            Canvas.SetTop(_bubbleNaiwaImg, 222);
            c.Children.Add(_bubbleNaiwaImg);

            // Benchmark-style clean white rounded dialog bubble with grass-green border (#7FA65A)
            _dialogBubble = BuildDialogBubble();
            Canvas.SetLeft(_dialogBubble, 76);
            Canvas.SetTop(_dialogBubble, 70);
            _dialogBubble.Visibility = Visibility.Hidden;
            c.Children.Add(_dialogBubble);

            // Mouse interactions on Patrick's Rock
            _rockImg.MouseLeftButtonDown += OnRockMouseDown;
            _rockImg.MouseRightButtonUp += OnRockRightClick;

            _rockWindow.Content = c;
            _rockWindow.Show();

            Rect wa = SystemParameters.WorkArea;
            _rockWindow.Left = wa.Right - _rockWindow.Width - 18;
            _rockWindow.Top = wa.Bottom - _rockWindow.Height - 4;
        }

        private Border BuildDialogBubble()
        {
            Border bubble = new Border
            {
                Width = 248,
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(127, 166, 90)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(14, 12, 14, 12),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 3, Opacity = 0.25 }
            };

            StackPanel sp = new StackPanel();
            _bubbleTextBlock = new TextBlock
            {
                Text = "是不是要整理桌面呀？\n让我把图标全吃掉排整齐～",
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(40, 51, 31)),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 21
            };
            sp.Children.Add(_bubbleTextBlock);

            _bubbleBtnsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0)
            };

            Button btnYes = MakePillButton("是的，开吃！", Color.FromRgb(134, 188, 92), Colors.White, delegate { StartSnakeEatRun(); });
            Button btnNo = MakePillButton("算了", Color.FromRgb(205, 209, 200), Color.FromRgb(85, 92, 78), delegate { RefuseAndClose(); });
            btnNo.Margin = new Thickness(10, 0, 0, 0);

            _bubbleBtnsPanel.Children.Add(btnYes);
            _bubbleBtnsPanel.Children.Add(btnNo);
            sp.Children.Add(_bubbleBtnsPanel);

            bubble.Child = sp;
            return bubble;
        }

        private Button MakePillButton(string label, Color bg, Color fg, Action onClick)
        {
            Border contentBorder = new Border
            {
                Background = new SolidColorBrush(bg),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14, 6, 14, 6),
                Child = new TextBlock
                {
                    Text = label,
                    FontFamily = new FontFamily("Microsoft YaHei UI"),
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(fg)
                }
            };

            Button btn = new Button
            {
                Content = contentBorder,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand
            };
            // Clean minimal template so WPF hover chrome doesn't override rounded pill
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            tpl.VisualTree = cp;
            btn.Template = tpl;
            btn.Click += delegate { onClick(); };
            return btn;
        }

        private void OnRockMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount >= 2)
            {
                if (_state == AppState.RockIdle)
                {
                    TriggerRockOpen();
                }
                return;
            }

            if (_state == AppState.RockIdle)
            {
                try { _rockWindow.DragMove(); } catch { }
            }
        }

        private void OnRockRightClick(object sender, MouseButtonEventArgs e)
        {
            ContextMenu menu = BuildContextMenu();
            menu.IsOpen = true;
        }

        private ContextMenu BuildContextMenu()
        {
            ContextMenu cm = new ContextMenu();

            MenuItem miStart = new MenuItem { Header = "🪨 打开派大星的家 · 开始整理桌面" };
            miStart.Click += delegate { if (_state == AppState.RockIdle) TriggerRockOpen(); };
            cm.Items.Add(miStart);

            cm.Items.Add(new Separator());

            MenuItem miScatter = new MenuItem { Header = "🎲 一键打乱桌面图标（拍视频重拍神器）" };
            miScatter.Click += delegate { ScatterRealDesktopIcons(); };
            cm.Items.Add(miScatter);

            MenuItem miUndo = new MenuItem { Header = "↩️ 恢复整理前图标位置" };
            miUndo.Click += delegate { RestoreLastBackup(); };
            cm.Items.Add(miUndo);

            cm.Items.Add(new Separator());

            MenuItem miAudio1 = new MenuItem { Header = (_audioMode == AudioLaughMode.Burst02s ? "✓ " : "   ") + "🔊 音效：吃一个 0.2s 魔性爆笑" };
            miAudio1.Click += delegate { _audioMode = AudioLaughMode.Burst02s; };
            cm.Items.Add(miAudio1);

            MenuItem miAudio2 = new MenuItem { Header = (_audioMode == AudioLaughMode.ContinuousLaugh ? "✓ " : "   ") + "🔊 音效：全程边笑边吃不断档" };
            miAudio2.Click += delegate { _audioMode = AudioLaughMode.ContinuousLaugh; };
            cm.Items.Add(miAudio2);

            MenuItem miAudio3 = new MenuItem { Header = (_audioMode == AudioLaughMode.Muted ? "✓ " : "   ") + "🔇 静音" };
            miAudio3.Click += delegate { _audioMode = AudioLaughMode.Muted; _audio.StopContinuousLaugh(); };
            cm.Items.Add(miAudio3);

            MenuItem miSpeed = new MenuItem { Header = _crawlSpeedDip > 800 ? "⚡ 速度：超快鬼畜（点此切标准）" : "🐢 速度：标准（点此切超快鬼畜）" };
            miSpeed.Click += delegate { _crawlSpeedDip = _crawlSpeedDip > 800 ? 600.0 : 940.0; };
            cm.Items.Add(miSpeed);

            cm.Items.Add(new Separator());

            MenuItem miExit = new MenuItem { Header = "❌ 退出程序" };
            miExit.Click += delegate { ShutdownClean(); };
            cm.Items.Add(miExit);

            return cm;
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new System.Windows.Forms.NotifyIcon
            {
                Text = "派大星奶蛙整理桌面（双击石头开始）",
                Icon = System.Drawing.SystemIcons.Application,
                Visible = true
            };
            System.Windows.Forms.ContextMenuStrip m = new System.Windows.Forms.ContextMenuStrip();
            m.Items.Add("开始吃桌面整理", null, delegate { _rockWindow.Dispatcher.BeginInvoke(new Action(delegate { if (_state == AppState.RockIdle) TriggerRockOpen(); })); });
            m.Items.Add("一键打乱桌面图标（拍视频用）", null, delegate { _rockWindow.Dispatcher.BeginInvoke(new Action(ScatterRealDesktopIcons)); });
            m.Items.Add("恢复整理前图标位置", null, delegate { _rockWindow.Dispatcher.BeginInvoke(new Action(RestoreLastBackup)); });
            m.Items.Add("退出", null, delegate { _rockWindow.Dispatcher.BeginInvoke(new Action(ShutdownClean)); });
            _trayIcon.ContextMenuStrip = m;
            _trayIcon.DoubleClick += delegate { _rockWindow.Dispatcher.BeginInvoke(new Action(delegate { if (_state == AppState.RockIdle) TriggerRockOpen(); })); };
        }

        private Point GetRockPitCenterOverlayDip()
        {
            // Center of the sandy burrow pit inside _rockWindow -> converted to _overlay canvas coords
            double pitX = _rockWindow.Left + 224 - _overlay.Left;
            double pitY = _rockWindow.Top + 372 - _overlay.Top;
            return new Point(pitX, pitY);
        }

        private Native.POINT GetRockPitClientPos(IntPtr listView)
        {
            Point pitDip = GetRockPitCenterOverlayDip();
            int screenPx = (int)Math.Round((pitDip.X + _overlay.Left) / _dpiInvX);
            int screenPy = (int)Math.Round((pitDip.Y + _overlay.Top) / _dpiInvY);
            Native.POINT pt = new Native.POINT(screenPx, screenPy);
            if (listView != IntPtr.Zero) Native.ScreenToClient(listView, ref pt);
            return pt;
        }

        private void TriggerRockOpen()
        {
            _state = AppState.RockOpening;
            _stateTime = 0;
            _dialogBubble.Visibility = Visibility.Hidden;
            _bubbleNaiwaImg.Visibility = Visibility.Hidden;
            if (_audioMode != AudioLaughMode.Muted) _audio.PlayFile("rock_open.wav", 0.85);
        }

        private void RefuseAndClose()
        {
            _bubbleTextBlock.Text = "哼，那我回石头里睡觉了～";
            _bubbleBtnsPanel.Visibility = Visibility.Collapsed;
            _state = AppState.RefuseReturn;
            _stateTime = 0;
        }

        private void StartSnakeEatRun()
        {
            _dialogBubble.Visibility = Visibility.Hidden;
            _bubbleNaiwaImg.Visibility = Visibility.Hidden;
            _bubbleBtnsPanel.Visibility = Visibility.Visible;
            _bubbleTextBlock.Text = "是不是要整理桌面呀？\n让我把图标全吃掉排整齐～";

            // 1. Discover real desktop icons
            DesktopIconBridge.FindDesktopHandles(out _defView, out _listView);
            _icons.Clear();
            _eatenSnake.Clear();
            _pathHistory.Clear();
            _overlay.SnakeCanvas.Children.Clear();
            _overlay.NaiwaCanvas.Children.Clear();
            _overlay.FxCanvas.Children.Clear();

            if (_listView != IntPtr.Zero)
            {
                _origSnapToGrid = DesktopIconBridge.IsSnapToGridOn(_listView);
                DesktopIconBridge.DisableAutoArrangeIfNeeded(_defView, _listView);
                DesktopIconBridge.SetSnapToGrid(_listView, false);
                _icons = DesktopIconBridge.ReadAllRealIcons(_listView);
            }

            // Fallback demo icons ONLY if desktop literally has 0 icons
            if (_icons.Count == 0)
            {
                SpawnDemoIconsFallback();
            }
            else
            {
                // Save clean backup for instant undo!
                _lastRunBackup = new List<DesktopIconItem>();
                for (int i = 0; i < _icons.Count; i++)
                {
                    _lastRunBackup.Add(new DesktopIconItem
                    {
                        Index = _icons[i].Index,
                        Name = _icons[i].Name,
                        OrigClientPos = _icons[i].OrigClientPos,
                        IsDemo = false
                    });
                }
            }

            ComputeSortedPositions();

            // 2. Spawn live Naiwa sprite on full-screen overlay starting right at the open pit!
            _naiwaPosDip = GetRockPitCenterOverlayDip();
            _naiwaTrans = new TranslateTransform(_naiwaPosDip.X - 75, _naiwaPosDip.Y - 125);
            _naiwaScale = new ScaleTransform(1.0, 1.0, 75, 125);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_naiwaScale);
            tg.Children.Add(_naiwaTrans);

            _naiwaActor = new System.Windows.Controls.Image
            {
                Width = 150,
                Height = 150,
                Stretch = Stretch.Uniform,
                Source = _fCrawlL.Count > 0 ? _fCrawlL[0] : null,
                RenderTransform = tg
            };
            _overlay.NaiwaCanvas.Children.Add(_naiwaActor);

            _facingRight = false;
            _crawlAnimClock = 0;
            _chompFlashTimer = 0;
            _laughFlashTimer = 0;
            _victoryLaughClock = 0;
            _postSwallowTimer = 0;
            _returnLaughStarted = false;
            _naiwaEnteredPit = false;
            _pathHistory.Add(_naiwaPosDip);
            _currentTarget = FindNearestUneaten(_naiwaPosDip);

            if (_audioMode == AudioLaughMode.ContinuousLaugh)
            {
                _audio.StartContinuousLaugh();
            }

            _state = AppState.SnakeEating;
            _stateTime = 0;
        }

        private void SpawnDemoIconsFallback()
        {
            string[] names = new string[]
            {
                "此电脑", "回收站", "工作资料", "秘密文件夹",
                "微信", "钉钉", "Steam", "抖音",
                "年终总结.xlsx", "毕业论文.docx", "老板画的饼.pptx",
                "前任1.jpg", "摸鱼照片.png", "备份.zip"
            };
            int[] cats = new int[] { 0, 0, 1, 1, 2, 2, 2, 2, 3, 3, 3, 4, 4, 5 };
            Rect wa = SystemParameters.WorkArea;
            for (int i = 0; i < names.Length; i++)
            {
                double dx = wa.Left + 80 + _rng.NextDouble() * Math.Max(200, wa.Width - 420);
                double dy = wa.Top + 60 + _rng.NextDouble() * Math.Max(200, wa.Height - 200);
                int px = (int)(dx / _dpiInvX);
                int py = (int)(dy / _dpiInvY);
                DesktopIconItem item = new DesktopIconItem
                {
                    Index = i,
                    Name = names[i],
                    Category = cats[i],
                    OrigClientPos = new Native.POINT(px, py),
                    ScreenPos = new Native.POINT(px, py),
                    IsDemo = true
                };
                // Draw demo icons visibly on overlay so user sees them before eating
                CreateSnakeIconVisual(item, ScreenPxToOverlayDip(px, py));
                _icons.Add(item);
            }
        }

        private void ComputeSortedPositions()
        {
            _sortedOrder = new List<DesktopIconItem>(_icons);
            _sortedOrder.Sort(delegate(DesktopIconItem a, DesktopIconItem b)
            {
                int c = a.Category.CompareTo(b.Category);
                if (c != 0) return c;
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });

            Rect waDip = SystemParameters.WorkArea;
            double dpiScaleX = 1.0 / _dpiInvX;
            double dpiScaleY = 1.0 / _dpiInvY;

            int cellW = (int)Math.Round(86 * dpiScaleX);
            int cellH = (int)Math.Round(100 * dpiScaleY);
            int startX = (int)Math.Round((waDip.Left + 20) * dpiScaleX);
            int startY = (int)Math.Round((waDip.Top + 18) * dpiScaleY);
            int availH = (int)Math.Round((waDip.Height - 36) * dpiScaleY);
            int maxRows = Math.Max(4, availH / cellH);

            for (int i = 0; i < _sortedOrder.Count; i++)
            {
                int col = i / maxRows;
                int row = i % maxRows;
                int sx = startX + col * cellW;
                int sy = startY + row * cellH;
                Native.POINT scr = new Native.POINT(sx, sy);
                Native.POINT cli = scr;
                if (_listView != IntPtr.Zero) Native.ScreenToClient(_listView, ref cli);
                _sortedOrder[i].SortedScreenPos = scr;
                _sortedOrder[i].SortedClientPos = cli;
            }
        }

        private DesktopIconItem FindNearestUneaten(Point fromDip)
        {
            DesktopIconItem best = null;
            double bestDist2 = double.MaxValue;
            for (int i = 0; i < _icons.Count; i++)
            {
                if (_icons[i].Eaten) continue;
                Point p = ScreenPxToOverlayDip(_icons[i].ScreenPos.X, _icons[i].ScreenPos.Y);
                double dx = p.X - fromDip.X;
                double dy = p.Y - fromDip.Y;
                double d2 = dx * dx + dy * dy;
                if (d2 < bestDist2)
                {
                    bestDist2 = d2;
                    best = _icons[i];
                }
            }
            return best;
        }

        private void CreateSnakeIconVisual(DesktopIconItem item, Point posDip)
        {
            if (item.SnakeVisual != null) return;

            StackPanel card = new StackPanel
            {
                Width = 74,
                HorizontalAlignment = HorizontalAlignment.Center,
                IsHitTestVisible = false
            };

            if (item.IconBitmap != null)
            {
                card.Children.Add(new System.Windows.Controls.Image
                {
                    Source = item.IconBitmap,
                    Width = 44,
                    Height = 44,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
            }
            else
            {
                Color[] badgeColors = new Color[]
                {
                    Color.FromRgb(65, 155, 245),
                    Color.FromRgb(245, 190, 55),
                    Color.FromRgb(95, 195, 115),
                    Color.FromRgb(60, 125, 225),
                    Color.FromRgb(235, 105, 140),
                    Color.FromRgb(155, 130, 220)
                };
                Color c = badgeColors[Math.Max(0, Math.Min(5, item.Category))];
                card.Children.Add(new Border
                {
                    Width = 42,
                    Height = 42,
                    CornerRadius = new CornerRadius(9),
                    Background = new SolidColorBrush(c),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(1.5),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = string.IsNullOrEmpty(item.Name) ? "📄" : item.Name.Substring(0, 1),
                        FontFamily = new FontFamily("Microsoft YaHei UI"),
                        FontSize = 18,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
            }

            string shortLabel = item.Name ?? "";
            if (shortLabel.Length > 7) shortLabel = shortLabel.Substring(0, 6) + "…";
            card.Children.Add(new TextBlock
            {
                Text = shortLabel,
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 11,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 1 }
            });

            TranslateTransform tt = new TranslateTransform(posDip.X - 37, posDip.Y - 30);
            ScaleTransform st = new ScaleTransform(1.0, 1.0, 37, 30);
            RotateTransform rt = new RotateTransform(0, 37, 30);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(st);
            tg.Children.Add(rt);
            tg.Children.Add(tt);
            card.RenderTransform = tg;

            item.SnakeVisual = card;
            item.SnakeTranslate = tt;
            item.SnakeScale = st;
            item.SnakeRotate = rt;
            _overlay.SnakeCanvas.Children.Add(card);
        }

        private void EatIcon(DesktopIconItem item)
        {
            item.Eaten = true;
            _eatenSnake.Add(item);
            item.SnakeSlot = _eatenSnake.Count;

            Point iconDip = ScreenPxToOverlayDip(item.ScreenPos.X, item.ScreenPos.Y);

            // Hide real icon cleanly behind Patrick's Rock while it joins Naiwa's 60fps snake tail!
            if (!item.IsDemo && _listView != IntPtr.Zero)
            {
                Native.POINT hidePt = GetRockPitClientPos(_listView);
                DesktopIconBridge.SetIconClientPosition(_listView, item.Index, hidePt.X, hidePt.Y);
            }

            CreateSnakeIconVisual(item, iconDip);
            SpawnMiniPopSparkle(iconDip, Color.FromRgb(255, 225, 85));

            // Trigger 0.04s Chomp + 0.20s REAL STAND-UP BELLY LAUGH WITHOUT STOPPING MOVEMENT!
            _chompFlashTimer = 0.045;
            _laughFlashTimer = 0.245; // 0.045 chomp + 0.20s real video belly laugh!
            _laughFrameIdx = 0;
            _laughFrameClock = 0;

            _audio.PlayEatBurst(_audioMode);
        }

        private void SpawnMiniPopSparkle(Point center, Color color)
        {
            Ellipse ring = new Ellipse
            {
                Width = 18,
                Height = 18,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = 3,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            Canvas.SetLeft(ring, center.X - 9);
            Canvas.SetTop(ring, center.Y - 9);
            _overlay.FxCanvas.Children.Add(ring);

            ScaleTransform st = new ScaleTransform(1, 1);
            ring.RenderTransform = st;
            DoubleAnimation ex = new DoubleAnimation(1, 3.6, TimeSpan.FromMilliseconds(220));
            DoubleAnimation fa = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(220));
            fa.Completed += delegate { _overlay.FxCanvas.Children.Remove(ring); };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, ex);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, ex);
            ring.BeginAnimation(UIElement.OpacityProperty, fa);
        }

        private Point SamplePathAtDistance(double distBack)
        {
            if (_pathHistory.Count == 0) return _naiwaPosDip;
            double accum = 0;
            for (int i = _pathHistory.Count - 1; i > 0; i--)
            {
                Point a = _pathHistory[i];
                Point b = _pathHistory[i - 1];
                double seg = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
                if (accum + seg >= distBack && seg > 1e-4)
                {
                    double t = (distBack - accum) / seg;
                    return new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
                }
                accum += seg;
            }
            return _pathHistory[0];
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            double dt = (now - _lastRender).TotalSeconds;
            _lastRender = now;
            if (dt <= 0) return;
            if (dt > 0.05) dt = 0.05;

            _stateTime += dt;

            switch (_state)
            {
                case AppState.RockIdle:
                    UpdateRockIdle(dt);
                    break;
                case AppState.RockOpening:
                    UpdateRockOpening();
                    break;
                case AppState.NaiwaPopOut:
                    UpdateNaiwaPopOut();
                    break;
                case AppState.AskConfirm:
                    UpdateAskConfirm();
                    break;
                case AppState.RefuseReturn:
                    if (_stateTime >= 0.85)
                    {
                        _dialogBubble.Visibility = Visibility.Hidden;
                        _bubbleNaiwaImg.Visibility = Visibility.Hidden;
                        _bubbleBtnsPanel.Visibility = Visibility.Visible;
                        _bubbleTextBlock.Text = "是不是要整理桌面呀？\n让我把图标全吃掉排整齐～";
                        _state = AppState.RockClosing;
                        _stateTime = 0;
                        if (_audioMode != AudioLaughMode.Muted) _audio.PlayFile("rock_close_done.wav", 0.65);
                    }
                    break;
                case AppState.SnakeEating:
                    UpdateSnakeEating(dt);
                    break;
                case AppState.ReturnToRock:
                    UpdateReturnToRock(dt);
                    break;
                case AppState.RockClosing:
                    UpdateRockClosing();
                    break;
                case AppState.SortReveal:
                    UpdateSortReveal(dt);
                    break;
            }
        }

        private void UpdateRockIdle(double dt)
        {
            if (_fRockIdle.Count < 5) return;
            _idleClock = (_idleClock + dt) % 3.6;
            // Sneaky eyes peek out from rock crack briefly between 2.4s and 3.0s!
            if (_idleClock >= 2.4 && _idleClock < 3.0)
                _rockImg.Source = _fRockIdle[2];
            else
                _rockImg.Source = _fRockIdle[0];
        }

        private void UpdateRockOpening()
        {
            if (_fRockOpen.Count == 0) { EnterPopOut(); return; }
            int idx = (int)(_stateTime / 0.068);
            if (idx >= _fRockOpen.Count)
            {
                _rockImg.Source = _imgRockOpened ?? _fRockOpen[_fRockOpen.Count - 1];
                EnterPopOut();
            }
            else
            {
                _rockImg.Source = _fRockOpen[idx];
            }
        }

        private void EnterPopOut()
        {
            _state = AppState.NaiwaPopOut;
            _stateTime = 0;
            _bubbleNaiwaImg.Visibility = Visibility.Visible;
            if (_audioMode != AudioLaughMode.Muted)
            {
                _audio.PlayFile("real_laugh_full.wav", 0.90);
            }
        }

        private void UpdateNaiwaPopOut()
        {
            if (_fPopOut.Count == 0) { EnterAskConfirm(); return; }
            int idx = (int)(_stateTime / 0.085);
            if (idx >= _fPopOut.Count)
            {
                EnterAskConfirm();
            }
            else
            {
                _bubbleNaiwaImg.Source = _fPopOut[idx];
            }
        }

        private void EnterAskConfirm()
        {
            _state = AppState.AskConfirm;
            _stateTime = 0;
            _bubbleNaiwaImg.Source = _imgAskIdle;
            _dialogBubble.Visibility = Visibility.Visible;
        }

        private void UpdateAskConfirm()
        {
            // Gentle breathing bob while waiting for user click
            double bob = Math.Sin(_stateTime * 4.2) * 3.0;
            Canvas.SetTop(_bubbleNaiwaImg, 222 + bob);
        }

        private void UpdateSnakeEating(double dt)
        {
            if (_currentTarget == null || _currentTarget.Eaten)
            {
                _currentTarget = FindNearestUneaten(_naiwaPosDip);
                if (_currentTarget == null)
                {
                    // All icons eaten! Start manic victory laugh all the way back to Patrick's open rock pit!
                    _state = AppState.ReturnToRock;
                    _stateTime = 0;
                    _victoryLaughClock = 0;
                    _returnLaughStarted = true;
                    if (_audioMode == AudioLaughMode.Burst02s)
                    {
                        _audio.StartContinuousLaugh();
                    }
                    return;
                }
            }

            Point targetDip = ScreenPxToOverlayDip(_currentTarget.ScreenPos.X, _currentTarget.ScreenPos.Y);
            double dx = targetDip.X - _naiwaPosDip.X;
            double dy = targetDip.Y - _naiwaPosDip.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (Math.Abs(dx) > 4) _facingRight = dx >= 0;

            // Speed ramps up slightly as snake gets longer (pure guichu energy!)
            double speed = _crawlSpeedDip + Math.Min(320.0, _eatenSnake.Count * 16.0);
            double step = speed * dt;

            if (dist <= Math.Max(34.0, step))
            {
                _naiwaPosDip = targetDip;
                RecordPathPoint(_naiwaPosDip);
                EatIcon(_currentTarget);
                _currentTarget = FindNearestUneaten(_naiwaPosDip);
            }
            else
            {
                _naiwaPosDip = new Point(_naiwaPosDip.X + (dx / dist) * step, _naiwaPosDip.Y + (dy / dist) * step);
                RecordPathPoint(_naiwaPosDip);
            }

            UpdateNaiwaVisualAndLaughFlash(dt);
            UpdateSnakeTailPositions(dt, false);
        }

        private void UpdateReturnToRock(double dt)
        {
            Point pitDip = GetRockPitCenterOverlayDip();
            _victoryLaughClock += dt;

            if (!_returnLaughStarted)
            {
                _returnLaughStarted = true;
                if (_audioMode == AudioLaughMode.Burst02s)
                {
                    _audio.StartContinuousLaugh();
                }
            }

            if (!_naiwaEnteredPit)
            {
                double dx = pitDip.X - _naiwaPosDip.X;
                double dy = pitDip.Y - _naiwaPosDip.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (Math.Abs(dx) > 4) _facingRight = dx >= 0;

                double speed = _crawlSpeedDip * 1.12;
                double step = speed * dt;
                if (dist <= Math.Max(24.0, step))
                {
                    _naiwaPosDip = pitDip;
                    RecordPathPoint(_naiwaPosDip);
                    _naiwaEnteredPit = true;
                    SpawnMiniPopSparkle(pitDip, Color.FromRgb(255, 220, 80));
                }
                else
                {
                    _naiwaPosDip = new Point(_naiwaPosDip.X + (dx / dist) * step, _naiwaPosDip.Y + (dy / dist) * step);
                    RecordPathPoint(_naiwaPosDip);
                }
            }

            // Keep Naiwa standing and laughing hysterically (real 22-frame video laugh!) BOTH while running back AND while watching the snake dive into the pit!
            List<BitmapImage> laughFrames = _facingRight ? _fLaughFull : _fLaughFullL;
            if (laughFrames != null && laughFrames.Count > 0)
            {
                int lIdx = (int)(_victoryLaughClock / 0.055) % laughFrames.Count;
                _naiwaActor.Source = laughFrames[lIdx];
            }
            double bounce = 1.06 + 0.06 * Math.Sin(_victoryLaughClock * 20.0);
            _naiwaScale.ScaleX = bounce;
            _naiwaScale.ScaleY = bounce;
            _naiwaTrans.X = _naiwaPosDip.X - 75;
            _naiwaTrans.Y = _naiwaPosDip.Y - 122 + Math.Sin(_victoryLaughClock * 22.0) * 5.0;

            UpdateSnakeTailPositions(dt, _naiwaEnteredPit);

            // Check if all trailing icons have entered the sandy pit!
            bool allSwallowed = _naiwaEnteredPit;
            for (int i = 0; i < _eatenSnake.Count; i++)
            {
                if (!_eatenSnake[i].SwallowedIntoPit) { allSwallowed = false; break; }
            }

            if (allSwallowed)
            {
                _postSwallowTimer += dt;
                // Dive-in shrink during the final 0.16s after laughing triumphantly at the pit rim!
                if (_postSwallowTimer > 0.35)
                {
                    double shrinkT = Math.Min(1.0, (_postSwallowTimer - 0.35) / 0.16);
                    double sc = Math.Max(0.08, 1.0 - shrinkT);
                    _naiwaScale.ScaleX = sc;
                    _naiwaScale.ScaleY = sc;
                    _naiwaTrans.Y = _naiwaPosDip.Y - 122 + shrinkT * 52.0;
                }

                if (_postSwallowTimer >= 0.52)
                {
                    _audio.StopContinuousLaugh();
                    _overlay.SnakeCanvas.Children.Clear();
                    _overlay.NaiwaCanvas.Children.Clear();
                    _state = AppState.RockClosing;
                    _stateTime = 0;
                    if (_audioMode != AudioLaughMode.Muted) _audio.PlayFile("rock_close_done.wav", 0.90);
                }
            }
        }

        private double _pitPullOffset = 0;

        private void RecordPathPoint(Point pt)
        {
            if (_pathHistory.Count == 0) { _pathHistory.Add(pt); return; }
            Point last = _pathHistory[_pathHistory.Count - 1];
            double d = Math.Sqrt((pt.X - last.X) * (pt.X - last.X) + (pt.Y - last.Y) * (pt.Y - last.Y));
            if (d >= 4.0)
            {
                _pathHistory.Add(pt);
                if (_pathHistory.Count > 2400) _pathHistory.RemoveAt(0);
            }
        }

        private void UpdateNaiwaVisualAndLaughFlash(double dt)
        {
            _crawlAnimClock += dt;

            if (_chompFlashTimer > 0) _chompFlashTimer -= dt;
            if (_laughFlashTimer > 0) _laughFlashTimer -= dt;

            if (_chompFlashTimer > 0 && _imgChompR != null)
            {
                _naiwaActor.Source = _facingRight ? _imgChompR : _imgChompL;
                _naiwaScale.ScaleX = 1.08;
                _naiwaScale.ScaleY = 0.96;
            }
            else if (_laughFlashTimer > 0 && _fLaugh02R.Count > 0)
            {
                // 0.20s REAL STAND-UP BELLY LAUGH FLASH WHILE STILL MOVING AT FULL SPEED!
                _laughFrameClock += dt;
                if (_laughFrameClock >= 0.048)
                {
                    _laughFrameClock = 0;
                    _laughFrameIdx = (_laughFrameIdx + 1) % _fLaugh02R.Count;
                }
                _naiwaActor.Source = _facingRight ? _fLaugh02R[_laughFrameIdx] : _fLaugh02L[_laughFrameIdx];
                // Subtle bouncy pop when standing up to laugh
                double pop = 1.08 + 0.06 * Math.Sin(_laughFrameIdx * 1.8);
                _naiwaScale.ScaleX = pop;
                _naiwaScale.ScaleY = pop;
            }
            else
            {
                // Fast manic belly crawling!
                List<BitmapImage> crawl = _facingRight ? _fCrawlR : _fCrawlL;
                if (crawl.Count > 0)
                {
                    int idx = (int)(_crawlAnimClock / 0.052) % crawl.Count;
                    _naiwaActor.Source = crawl[idx];
                }
                _naiwaScale.ScaleX = 1.0;
                _naiwaScale.ScaleY = 1.0;
            }

            _naiwaTrans.X = _naiwaPosDip.X - 75;
            _naiwaTrans.Y = _naiwaPosDip.Y - 115;
        }

        private void UpdateSnakeTailPositions(double dt, bool pullingIntoPit)
        {
            if (pullingIntoPit)
            {
                _pitPullOffset += _crawlSpeedDip * 1.35 * dt;
            }
            else
            {
                _pitPullOffset = 0;
            }

            Point pitDip = GetRockPitCenterOverlayDip();
            const double slotSpacing = 54.0;

            for (int i = 0; i < _eatenSnake.Count; i++)
            {
                DesktopIconItem item = _eatenSnake[i];
                if (item.SwallowedIntoPit || item.SnakeVisual == null) continue;

                double targetDist = item.SnakeSlot * slotSpacing - _pitPullOffset;
                if (pullingIntoPit && targetDist <= 10.0)
                {
                    item.SwallowedIntoPit = true;
                    item.SnakeVisual.Visibility = Visibility.Hidden;
                    SpawnMiniPopSparkle(pitDip, Color.FromRgb(255, 235, 130));
                    continue;
                }

                Point pos = SamplePathAtDistance(Math.Max(0, targetDist));
                double wiggle = Math.Sin(_crawlAnimClock * 16.0 - i * 0.7) * 5.0;
                item.SnakeTranslate.X = pos.X - 37;
                item.SnakeTranslate.Y = pos.Y - 30 + wiggle;
                item.SnakeRotate.Angle = Math.Sin(_crawlAnimClock * 14.0 - i * 0.8) * 10.0;

                if (pullingIntoPit && targetDist < 55.0)
                {
                    double s = Math.Max(0.2, targetDist / 55.0);
                    item.SnakeScale.ScaleX = s;
                    item.SnakeScale.ScaleY = s;
                }
            }
        }

        private void UpdateRockClosing()
        {
            if (_fRockClose.Count == 0) { BeginSortReveal(); return; }
            int idx = (int)(_stateTime / 0.065);
            if (idx >= _fRockClose.Count)
            {
                _rockImg.Source = _fRockIdle.Count > 0 ? _fRockIdle[0] : null;
                BeginSortReveal();
            }
            else
            {
                _rockImg.Source = _fRockClose[idx];
            }
        }

        private void BeginSortReveal()
        {
            if (_sortedOrder.Count == 0)
            {
                _state = AppState.RockIdle;
                _stateTime = 0;
                return;
            }
            _revealIndex = 0;
            _revealAccum = 0;
            _state = AppState.SortReveal;
            _stateTime = 0;
        }

        private void UpdateSortReveal(double dt)
        {
            _revealAccum += dt;
            // Cascade reveal real sorted desktop icons neatly wave by wave!
            while (_revealAccum >= 0.024 && _revealIndex < _sortedOrder.Count)
            {
                _revealAccum -= 0.024;
                DesktopIconItem item = _sortedOrder[_revealIndex];
                _revealIndex++;

                Point sortedDip = ScreenPxToOverlayDip(item.SortedScreenPos.X, item.SortedScreenPos.Y);
                if (!item.IsDemo && _listView != IntPtr.Zero)
                {
                    DesktopIconBridge.SetIconClientPosition(_listView, item.Index, item.SortedClientPos.X, item.SortedClientPos.Y);
                }
                else if (item.IsDemo)
                {
                    item.SnakeVisual = null;
                    CreateSnakeIconVisual(item, new Point(sortedDip.X + 37, sortedDip.Y + 30));
                }
                SpawnMiniPopSparkle(new Point(sortedDip.X + 26, sortedDip.Y + 26), Color.FromRgb(160, 245, 165));
            }

            bool hasDemo = _sortedOrder.Count > 0 && _sortedOrder[0].IsDemo;
            double waitDone = hasDemo ? 2.6 : 0.35;
            if (_revealIndex >= _sortedOrder.Count && _stateTime > waitDone)
            {
                if (hasDemo) _overlay.SnakeCanvas.Children.Clear();
                if (_listView != IntPtr.Zero && _origSnapToGrid)
                {
                    DesktopIconBridge.SetSnapToGrid(_listView, true);
                }
                _sortedOrder.Clear();
                _icons.Clear();
                _eatenSnake.Clear();
                _state = AppState.RockIdle;
                _stateTime = 0;
            }
        }

        private void ScatterRealDesktopIcons()
        {
            if (_state != AppState.RockIdle) return;
            IntPtr dv, lv;
            if (!DesktopIconBridge.FindDesktopHandles(out dv, out lv)) return;
            DesktopIconBridge.DisableAutoArrangeIfNeeded(dv, lv);
            DesktopIconBridge.SetSnapToGrid(lv, false);
            List<DesktopIconItem> cur = DesktopIconBridge.ReadAllRealIcons(lv);
            if (cur.Count == 0) return;

            // Save original layout once if we don't have a backup yet
            if (_lastRunBackup.Count == 0) _lastRunBackup = cur;

            Rect waDip = SystemParameters.WorkArea;
            double sx = 1.0 / _dpiInvX;
            double sy = 1.0 / _dpiInvY;
            int minX = (int)((waDip.Left + 30) * sx);
            int maxX = (int)((waDip.Right - 360) * sx); // Keep away from Patrick's Rock!
            int minY = (int)((waDip.Top + 30) * sy);
            int maxY = (int)((waDip.Bottom - 130) * sy);
            if (maxX <= minX + 100) maxX = minX + 300;

            for (int i = 0; i < cur.Count; i++)
            {
                Native.POINT p = new Native.POINT(_rng.Next(minX, maxX), _rng.Next(minY, maxY));
                Native.ScreenToClient(lv, ref p);
                DesktopIconBridge.SetIconClientPosition(lv, cur[i].Index, p.X, p.Y);
            }
        }

        private void RestoreLastBackup()
        {
            if (_lastRunBackup.Count == 0) return;
            IntPtr dv, lv;
            if (!DesktopIconBridge.FindDesktopHandles(out dv, out lv)) return;
            DesktopIconBridge.SetSnapToGrid(lv, false);
            DesktopIconBridge.BatchSetIconClientPositions(lv, _lastRunBackup, true);
        }

        private void ShutdownClean()
        {
            CompositionTarget.Rendering -= OnRenderFrame;
            _audio.StopContinuousLaugh();
            // Safety: if exiting mid-snake run, restore ALL real desktop icons immediately so none stay hidden!
            if ((_state == AppState.SnakeEating || _state == AppState.ReturnToRock || _state == AppState.RockClosing) &&
                _listView != IntPtr.Zero && _lastRunBackup.Count > 0)
            {
                DesktopIconBridge.BatchSetIconClientPositions(_listView, _lastRunBackup, true);
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            Application.Current.Shutdown();
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            try { Native.SetProcessDpiAwareness(1); }
            catch { try { Native.SetProcessDPIAware(); } catch { } }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            MainController ctrl = new MainController(baseDir);
            app.Startup += delegate { ctrl.Start(); };
            app.Run();
        }
    }
}
