// COM interface layout adapted from MScholtes/PSVirtualDesktop, Copyright (c) 2019 Markus Scholtes,
// used under the MIT license. See THIRD-PARTY-NOTICES.txt.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace Microsoft.CmdPal.Ext.WalkThisWay.Helpers;

internal static class WindowDesktopMover
{
	private static readonly Guid ImmersiveShell = new("C2F03A33-21F5-47FA-B4BB-156362A2F239");
	private static readonly Guid DesktopManagerService = new("C5E0CDCA-7B6E-41B2-9FC4-D93975CC467B");
	private const uint LocalServerContexts = 0x1 | 0x4;

	internal static bool IsSupportedBuild(int build) => build is 26100 or 26300;

	internal static bool BringHere(IntPtr hwnd, uint expectedProcessId)
	{
		if (!OperatingSystem.IsWindows() || !IsSupportedBuild(Environment.OSVersion.Version.Build))
		{
			throw new NotSupportedException("This Windows build is not supported for moving windows.");
		}

		if (!NativeMethods.IsWindow(hwnd) ||
			NativeMethods.GetWindowThreadProcessId(hwnd, out var processId) == 0 ||
			processId != expectedProcessId)
		{
			throw new InvalidOperationException("The selected window is no longer available. Refresh the window list and try again.");
		}

		if (VirtualDesktopHelper.IsWindowOnCurrentDesktopOrThrow(hwnd))
		{
			return false;
		}

		var wrappers = new StrategyBasedComWrappers();
		var serviceProviderId = typeof(IImmersiveServiceProvider).GUID;
		CheckResult(CoCreateInstance(in ImmersiveShell, IntPtr.Zero, LocalServerContexts, in serviceProviderId, out var shellPointer), "activate the Windows shell");
		try
		{
			var shell = (IImmersiveServiceProvider)wrappers.GetOrCreateObjectForComInstance(shellPointer, CreateObjectFlags.None);
			var managerId = typeof(IInternalDesktopManager).GUID;
			CheckResult(shell.QueryService(in DesktopManagerService, in managerId, out var managerPointer), "find the desktop manager");
			try
			{
				var manager = (IInternalDesktopManager)wrappers.GetOrCreateObjectForComInstance(managerPointer, CreateObjectFlags.None);
				var collectionId = typeof(IApplicationViewCollection).GUID;
				CheckResult(shell.QueryService(in collectionId, in collectionId, out var collectionPointer), "find the window collection");
				try
				{
					var collection = (IApplicationViewCollection)wrappers.GetOrCreateObjectForComInstance(collectionPointer, CreateObjectFlags.None);
					CheckResult(collection.GetViewForHwnd(hwnd, out var view), "find the selected window");
					if (view == IntPtr.Zero)
					{
						throw new InvalidOperationException("Windows could not find a desktop view for the selected window.");
					}
					try
					{
						CheckResult(manager.GetCurrentDesktop(out var desktop), "find the current desktop");
						if (desktop == IntPtr.Zero)
						{
							throw new InvalidOperationException("Windows could not identify the current desktop.");
						}
						try
						{
							CheckResult(manager.MoveViewToDesktop(view, desktop), "move the selected window");
						}
						finally
						{
							if (desktop != IntPtr.Zero) Marshal.Release(desktop);
						}
					}
					finally
					{
						if (view != IntPtr.Zero) Marshal.Release(view);
					}
				}
				finally
				{
					Marshal.Release(collectionPointer);
				}
			}
			finally
			{
				Marshal.Release(managerPointer);
			}
		}
		finally
		{
			Marshal.Release(shellPointer);
		}

		if (!VirtualDesktopHelper.IsWindowOnCurrentDesktopOrThrow(hwnd))
		{
			throw new InvalidOperationException("Windows did not move the selected window to this desktop.");
		}

		return true;
	}

	private static void CheckResult(int result, string operation)
	{
		if (result < 0)
		{
			throw new InvalidOperationException($"Could not {operation} (0x{result:X8}).", Marshal.GetExceptionForHR(result));
		}
	}

	internal static Dictionary<Guid, string> GetWallpaperPaths(IEnumerable<Guid> desktopIds)
	{
		var paths = new Dictionary<Guid, string>();
		if (!OperatingSystem.IsWindows() || !IsSupportedBuild(Environment.OSVersion.Version.Build))
		{
			ExtensionHost.LogMessage(new LogMessage { Message = "Desktop wallpaper badges are unsupported on this Windows build." });
			return paths;
		}

		try
		{
			var wrappers = new StrategyBasedComWrappers();
			var serviceProviderId = typeof(IImmersiveServiceProvider).GUID;
			CheckResult(CoCreateInstance(in ImmersiveShell, IntPtr.Zero, LocalServerContexts, in serviceProviderId, out var shellPointer), "activate the Windows shell");
			try
			{
				var shell = (IImmersiveServiceProvider)wrappers.GetOrCreateObjectForComInstance(shellPointer, CreateObjectFlags.None);
				var managerId = typeof(IInternalDesktopManager).GUID;
				CheckResult(shell.QueryService(in DesktopManagerService, in managerId, out var managerPointer), "find the desktop manager");
				try
				{
					var manager = (IInternalDesktopManager)wrappers.GetOrCreateObjectForComInstance(managerPointer, CreateObjectFlags.None);
					foreach (var desktopId in desktopIds)
					{
						CheckResult(manager.FindDesktop(in desktopId, out var desktopPointer), "find the desktop");
						try
						{
							var desktop = (IWallpaperDesktop)wrappers.GetOrCreateObjectForComInstance(desktopPointer, CreateObjectFlags.None);
							CheckResult(desktop.GetWallpaperPath(out var hstring), "read the desktop wallpaper");
							try
							{
								var buffer = WindowsGetStringRawBuffer(hstring, out var length);
								var path = Marshal.PtrToStringUni(buffer, checked((int)length));
								if (!string.IsNullOrEmpty(path) && System.IO.File.Exists(path))
								{
									paths[desktopId] = path;
								}
							}
							finally
							{
								if (hstring != IntPtr.Zero) CheckResult(WindowsDeleteString(hstring), "release the wallpaper path");
							}
						}
						finally
						{
							if (desktopPointer != IntPtr.Zero) Marshal.Release(desktopPointer);
						}
					}
				}
				finally
				{
					Marshal.Release(managerPointer);
				}
			}
			finally
			{
				Marshal.Release(shellPointer);
			}
		}
		catch (Exception ex)
		{
			ExtensionHost.LogMessage(new LogMessage { Message = $"Could not read desktop wallpaper paths: {ex}" });
		}

		return paths;
	}

	[DllImport("ole32.dll")]
	private static extern int CoCreateInstance(in Guid clsid, IntPtr outer, uint context, in Guid iid, out IntPtr instance);

	[DllImport("combase.dll")]
	private static extern IntPtr WindowsGetStringRawBuffer(IntPtr hstring, out uint length);

	[DllImport("combase.dll")]
	private static extern int WindowsDeleteString(IntPtr hstring);
}

[GeneratedComInterface]
[Guid("6D5140C1-7436-11CE-8034-00AA006009FA")]
internal partial interface IImmersiveServiceProvider
{
	[PreserveSig]
	int QueryService(in Guid service, in Guid iid, out IntPtr result);
}

[GeneratedComInterface]
[Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5")]
internal partial interface IApplicationViewCollection
{
	[PreserveSig]
	int GetViews(out IntPtr views);
	[PreserveSig]
	int GetViewsByZOrder(out IntPtr views);
	[PreserveSig]
	int GetViewsByAppUserModelId(IntPtr appId, out IntPtr views);
	[PreserveSig]
	int GetViewForHwnd(IntPtr hwnd, out IntPtr view);
}

[GeneratedComInterface]
[Guid("53F5CA0B-158F-4124-900C-057158060B27")]
internal partial interface IInternalDesktopManager
{
	[PreserveSig]
	int GetCount(out int count);
	[PreserveSig]
	int MoveViewToDesktop(IntPtr view, IntPtr desktop);
	[PreserveSig]
	int CanViewMoveDesktops(IntPtr view, out int canMove);
	[PreserveSig]
	int GetCurrentDesktop(out IntPtr desktop);
	[PreserveSig]
	int GetDesktops(out IntPtr desktops);
	[PreserveSig]
	int GetAdjacentDesktop(IntPtr desktop, int direction, out IntPtr adjacent);
	[PreserveSig]
	int SwitchDesktop(IntPtr desktop);
	[PreserveSig]
	int SwitchDesktopAndMoveForegroundView(IntPtr desktop);
	[PreserveSig]
	int CreateDesktop(out IntPtr desktop);
	[PreserveSig]
	int MoveDesktop(IntPtr desktop, int index);
	[PreserveSig]
	int RemoveDesktop(IntPtr desktop, IntPtr fallback);
	[PreserveSig]
	int FindDesktop(in Guid desktopId, out IntPtr desktop);
}

[GeneratedComInterface]
[Guid("3F07F4BE-B107-441A-AF0F-39D82529072C")]
internal partial interface IWallpaperDesktop
{
	[PreserveSig]
	int IsViewVisible(IntPtr view, out int visible);
	[PreserveSig]
	int GetId(out Guid id);
	[PreserveSig]
	int GetName(out IntPtr name);
	[PreserveSig]
	int GetWallpaperPath(out IntPtr path);
}
