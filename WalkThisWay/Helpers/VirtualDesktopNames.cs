// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Security;
using System.Text;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Microsoft.Win32;

namespace Microsoft.CmdPal.Ext.WalkThisWay.Helpers;

internal static class VirtualDesktopNames
{
	private const string RegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";

	internal static Dictionary<Guid, string> GetDesktopNames()
	{
		try
		{
			using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
			if (key?.GetValue("VirtualDesktopIDs") is not byte[] data)
			{
				ExtensionHost.LogMessage(new LogMessage { Message = "Could not read the virtual desktop list from the registry." });
				return [];
			}

			var ids = ParseDesktopIds(data);
			var names = new Dictionary<Guid, string>(ids.Length);
			var format = CompositeFormat.Parse(Resources.desktop_default_name);
			for (var i = 0; i < ids.Length; i++)
			{
				using var desktopKey = key.OpenSubKey($@"Desktops\{{{ids[i]:D}}}");
				var name = desktopKey?.GetValue("Name") as string;
				names[ids[i]] = string.IsNullOrWhiteSpace(name)
					? string.Format(CultureInfo.CurrentCulture, format, i + 1)
					: name;
			}

			return names;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or InvalidDataException)
		{
			ExtensionHost.LogMessage(new LogMessage { Message = $"Could not read virtual desktop names: {ex.Message}" });
			return [];
		}
	}

	internal static Guid[] ParseDesktopIds(byte[] data)
	{
		if (data.Length % 16 != 0)
		{
			throw new InvalidDataException("The virtual desktop list has an invalid length.");
		}

		var ids = new Guid[data.Length / 16];
		for (var i = 0; i < ids.Length; i++)
		{
			ids[i] = new Guid(data.AsSpan(i * 16, 16));
		}

		return ids;
	}
}
