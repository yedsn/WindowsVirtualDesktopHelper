using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace WindowsVirtualDesktopHelper.Util {
	public enum WindowCloseRequestResult {
		Sent,
		WindowUnavailable,
		AccessDenied,
		Failed
	}

	public sealed class ApplicationWindow {
		public IntPtr Handle { get; private set; }
		public int ProcessId { get; private set; }
		public string ProcessName { get; private set; }
		public string ProcessPath { get; private set; }
		public DateTime? ProcessStartTimeUtc { get; private set; }
		public string ClassName { get; private set; }
		public string AppUserModelId { get; private set; }
		public string Title { get; private set; }
		public Icon Icon { get; private set; }

		internal ApplicationWindow(IntPtr handle, int processId, string processName, string processPath, DateTime? processStartTimeUtc, string className, string appUserModelId, string title, Icon icon) {
			Handle = handle;
			ProcessId = processId;
			ProcessName = processName;
			ProcessPath = processPath;
			ProcessStartTimeUtc = processStartTimeUtc;
			ClassName = className;
			AppUserModelId = appUserModelId;
			Title = title;
			Icon = icon;
		}
	}

	public static class WindowEnumerator {
		private const int GWL_EXSTYLE = -20;
		private const long WS_EX_TOOLWINDOW = 0x00000080L;
		private const long WS_EX_APPWINDOW = 0x00040000L;
		private const uint GW_OWNER = 4;
		private const uint FLASHW_STOP = 0;
		private const uint FLASHW_TRAY = 2;
		private const int DWMWA_CLOAKED = 14;
		private const int DWM_CLOAKED_SHELL = 2;
		private const int SW_RESTORE = 9;
		private const uint WM_CLOSE = 0x0010;
		private const uint WM_GETICON = 0x007F;
		private const int ICON_SMALL2 = 2;
		private const int GCLP_HICONSM = -34;
		private const uint SMTO_ABORTIFHUNG = 0x0002;

		[ComImport, Guid("56FDF342-FD6D-11D0-958A-006097C9A090"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface ITaskbarList {
			void HrInit();
			void AddTab(IntPtr hWnd);
			void DeleteTab(IntPtr hWnd);
			[PreserveSig] int ActivateTab(IntPtr hWnd);
		}

		[ComImport, Guid("56FDF344-FD6D-11D0-958A-006097C9A090")]
		private class TaskbarList { }

		[StructLayout(LayoutKind.Sequential)]
		private struct FLASHWINFO {
			public uint cbSize;
			public IntPtr hwnd;
			public uint dwFlags;
			public uint uCount;
			public uint dwTimeout;
		}

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool FlashWindowEx(ref FLASHWINFO info);

		[DllImport("dwmapi.dll")]
		private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out int value, int size);

		private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool IsWindowVisible(IntPtr hWnd);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool IsWindow(IntPtr hWnd);

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindow(IntPtr hWnd, uint command);

		[DllImport("user32.dll", CharSet = CharSet.Auto)]
		private static extern int GetWindowTextLength(IntPtr hWnd);

		[DllImport("user32.dll", CharSet = CharSet.Auto)]
		private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

		[DllImport("user32.dll", CharSet = CharSet.Auto)]
		private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetApplicationUserModelId(IntPtr processHandle, ref uint applicationUserModelIdLength, StringBuilder applicationUserModelId);

		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

		[DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
		private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int index);

		[DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
		private static extern int GetWindowLong32(IntPtr hWnd, int index);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool ShowWindow(IntPtr hWnd, int command);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static extern bool IsIconic(IntPtr hWnd);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool SetForegroundWindow(IntPtr hWnd);

		[DllImport("user32.dll", SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool PostMessage(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

		[DllImport("user32.dll", EntryPoint = "GetClassLongPtr", SetLastError = true)]
		private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int index);

		[DllImport("user32.dll", EntryPoint = "GetClassLong", SetLastError = true)]
		private static extern uint GetClassLong32(IntPtr hWnd, int index);

		public static List<ApplicationWindow> GetApplicationWindows() {
			var windows = new List<ApplicationWindow>();
			EnumWindows((hWnd, lParam) => {
				ApplicationWindow window;
				if(TryGetApplicationWindow(hWnd, true, out window)) windows.Add(window);
				return true;
			}, IntPtr.Zero);
			return windows;
		}

		private sealed class OverviewProcess {
			internal string Name = "Unknown application";
			internal DateTime? StartTimeUtc;

			internal void Read(Process process) {
				Name = process.ProcessName;
				try { StartTimeUtc = process.StartTime.ToUniversalTime(); } catch { }
			}
		}

		internal static List<ApplicationWindow> GetOverviewWindows() {
			var handles = new List<Tuple<IntPtr, int>>();
			var processes = new Dictionary<int, OverviewProcess>();
			int ownId;
			using(var current = Process.GetCurrentProcess()) ownId = current.Id;
			EnumWindows((handle, state) => {
				if(!IsApplicationWindow(handle, requireVisible: true, includeOwnedAppWindows: false)) return true;
				var id = GetProcessId(handle);
				if(id == 0 || id == ownId) return true;
				handles.Add(Tuple.Create(handle, id));
				processes[id] = null;
				return true;
			}, IntPtr.Zero);

			ReadOverviewProcesses(processes);
			var windows = new List<ApplicationWindow>();
			foreach(var entry in handles) {
				var handle = entry.Item1;
				var id = entry.Item2;
				var process = processes[id];
				if(process == null) {
					// A process may have started after the system snapshot was taken.
					process = new OverviewProcess();
					processes[id] = process;
					try {
						using(var current = Process.GetProcessById(id)) process.Read(current);
					} catch { }
				}
				var title = GetTitle(handle);
				if(GetProcessId(handle) != id) continue;
				windows.Add(new ApplicationWindow(handle, id, process.Name, null, process.StartTimeUtc, null, null, title, null));
			}
			return windows;
		}

		private static void ReadOverviewProcesses(Dictionary<int, OverviewProcess> processes) {
			// GetProcesses supplies names in one system snapshot on .NET Framework.
			Process[] snapshot;
			try { snapshot = Process.GetProcesses(); } catch { return; }
			foreach(var process in snapshot) using(process) {
				try {
					if(!processes.ContainsKey(process.Id)) continue;
					var info = new OverviewProcess();
					info.Read(process);
					processes[process.Id] = info;
				} catch { }
			}
		}

		internal static int GetProcessId(IntPtr handle) {
			uint id;
			return GetWindowThreadProcessId(handle, out id) == 0 ? 0 : (int)id;
		}

		// A confirmed cleanup target can be cloaked while it lives on another virtual
		// desktop. Validate it directly instead of relying on the visible-window snapshot.
		public static bool TryGetCurrentApplicationWindow(IntPtr hWnd, out ApplicationWindow window) {
			return TryGetApplicationWindow(hWnd, false, out window);
		}

		public static void ClearTaskbarHighlights() {
			var size = (uint)Marshal.SizeOf(typeof(FLASHWINFO));
			var showAllDesktops = Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "VirtualDesktopTaskbarFilter", 1), 0);
			ITaskbarList taskbar = null;
			try {
				try {
					taskbar = (ITaskbarList)new TaskbarList();
					taskbar.HrInit();
				} catch(COMException) {
					// Explorer may be restarting. Local flash cancellation still works.
					if(taskbar != null) Marshal.ReleaseComObject(taskbar);
					taskbar = null;
				}
				EnumWindows((hWnd, lParam) => {
					if(!IsApplicationWindow(hWnd, requireVisible: true, includeOwnedAppWindows: true)) return true;
					int cloaked = 0;
					if(!showAllDesktops && DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int)) != 0) return true;
					var stop = new FLASHWINFO { cbSize = size, hwnd = hWnd, dwFlags = FLASHW_STOP };
					if(cloaked == 0 && taskbar == null) {
						// A completed flash can leave a highlighted button. Reset and immediately cancel it.
						var flash = new FLASHWINFO { cbSize = size, hwnd = hWnd, dwFlags = FLASHW_TRAY, uCount = 1, dwTimeout = 150 };
						FlashWindowEx(ref flash);
					} else if(cloaked != 0 && (cloaked & DWM_CLOAKED_SHELL) == 0) {
						return true;
					}
					FlashWindowEx(ref stop);
					// Acknowledge on the taskbar only. This also withdraws the temporary
					// cross-desktop button created by a flash without focusing the window.
					taskbar?.ActivateTab(hWnd);
					return true;
				}, IntPtr.Zero);
				// Leave the active taskbar indication on the actual foreground window.
				var foreground = OS.GetForegroundWindow();
				if(foreground != IntPtr.Zero && IsWindowVisible(foreground)) taskbar?.ActivateTab(foreground);
			} finally {
				if(taskbar != null) Marshal.ReleaseComObject(taskbar);
			}
		}

		public static bool TryActivate(IntPtr hWnd) {
			if(!IsWindow(hWnd)) return false;
			if(IsIconic(hWnd)) ShowWindow(hWnd, SW_RESTORE);
			return SetForegroundWindow(hWnd);
		}

		public static WindowCloseRequestResult RequestClose(IntPtr hWnd) {
			if(!IsWindow(hWnd)) return WindowCloseRequestResult.WindowUnavailable;
			if(PostMessage(hWnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero)) return WindowCloseRequestResult.Sent;
			return Marshal.GetLastWin32Error() == 5 ? WindowCloseRequestResult.AccessDenied : WindowCloseRequestResult.Failed;
		}

		private static bool IsApplicationWindow(IntPtr hWnd, bool requireVisible, bool includeOwnedAppWindows) {
			// Cloaked windows on other virtual desktops can still have taskbar buttons.
			if(requireVisible && !IsWindowVisible(hWnd)) return false;
			var style = GetExtendedStyle(hWnd);
			if((style & WS_EX_TOOLWINDOW) != 0 || IsShellWindow(hWnd)) return false;
			return GetWindow(hWnd, GW_OWNER) == IntPtr.Zero || (includeOwnedAppWindows && (style & WS_EX_APPWINDOW) != 0);
		}

		private static bool TryGetApplicationWindow(IntPtr hWnd, bool requireVisible, out ApplicationWindow window) {
			window = null;
			if(!IsApplicationWindow(hWnd, requireVisible, includeOwnedAppWindows: false)) return false;

			uint processId;
			GetWindowThreadProcessId(hWnd, out processId);
			if(processId == 0 || processId == (uint)Process.GetCurrentProcess().Id) return false;

			var processName = "Unknown application";
			string processPath = null;
			DateTime? processStartTimeUtc = null;
			string appUserModelId = null;
			try {
				using(var process = Process.GetProcessById((int)processId)) {
					processName = process.ProcessName;
					try { processPath = process.MainModule.FileName; } catch { }
					try { processStartTimeUtc = process.StartTime.ToUniversalTime(); } catch { }
					try { appUserModelId = GetProcessAppUserModelId(process.Handle); } catch { }
				}
			} catch { }

			window = new ApplicationWindow(hWnd, (int)processId, processName, processPath, processStartTimeUtc, GetClassName(hWnd), appUserModelId, GetTitle(hWnd), GetSmallIcon(hWnd));
			return true;
		}

		private static string GetClassName(IntPtr hWnd) {
			var className = new StringBuilder(256);
			return GetClassName(hWnd, className, className.Capacity) == 0 ? null : className.ToString();
		}

		private static string GetProcessAppUserModelId(IntPtr processHandle) {
			uint length = 0;
			var result = GetApplicationUserModelId(processHandle, ref length, null);
			if(result != 122 || length == 0) return null;
			var appUserModelId = new StringBuilder((int)length);
			return GetApplicationUserModelId(processHandle, ref length, appUserModelId) == 0 ? appUserModelId.ToString() : null;
		}

		private static long GetExtendedStyle(IntPtr hWnd) {
			return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, GWL_EXSTYLE).ToInt64() : GetWindowLong32(hWnd, GWL_EXSTYLE);
		}

		private static bool IsShellWindow(IntPtr hWnd) {
			var className = new StringBuilder(256);
			GetClassName(hWnd, className, className.Capacity);
			switch(className.ToString()) {
				case "Progman":
				case "WorkerW":
				case "Shell_TrayWnd":
				case "Shell_SecondaryTrayWnd":
					return true;
				default:
					return false;
			}
		}

		private static string GetTitle(IntPtr hWnd) {
			var length = GetWindowTextLength(hWnd);
			if(length == 0) return "";
			var title = new StringBuilder(length + 1);
			GetWindowText(hWnd, title, title.Capacity);
			return title.ToString();
		}

		// The window owns this handle. Copy it before retaining the image.
		internal static IntPtr GetSmallIconHandle(IntPtr hWnd) {
			IntPtr iconHandle;
			SendMessageTimeout(hWnd, WM_GETICON, (IntPtr)ICON_SMALL2, IntPtr.Zero, SMTO_ABORTIFHUNG, 100, out iconHandle);
			if(iconHandle != IntPtr.Zero) return iconHandle;
			return IntPtr.Size == 8 ? GetClassLongPtr64(hWnd, GCLP_HICONSM) : (IntPtr)GetClassLong32(hWnd, GCLP_HICONSM);
		}

		private static Icon GetSmallIcon(IntPtr hWnd) {
			try {
				var iconHandle = GetSmallIconHandle(hWnd);
				return iconHandle == IntPtr.Zero ? null : (Icon)Icon.FromHandle(iconHandle).Clone();
			} catch {
				return null;
			}
		}
	}
}
