// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.IO;
using Microsoft.CmdPal.Ext.WalkThisWay.Components;
using Microsoft.CmdPal.Ext.WalkThisWay.Helpers;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Windows.Storage;

namespace Microsoft.CmdPal.Ext.WalkThisWay.Commands;

internal sealed partial class BringWindowHereCommand(Window window) : InvokableCommand
{
	private static readonly Lock LogLock = new();

	public override string Name => Resources.bring_window_here;

	public override IconInfo Icon => Icons.BringHereIcon;

	public override ICommandResult Invoke()
	{
		try
		{
			var moved = WindowDesktopMover.BringHere(window.Hwnd, window.ProcessId);
			WindowEventHook.Instance.NotifySubscribers();
			var message = moved ? Resources.bring_window_succeeded : Resources.bring_window_already_here;
			if (!SwitchToWindowCommand.ActivateWindow(window.Hwnd))
			{
				message = $"{message} {Resources.bring_window_focus_failed}";
				return Toast(WriteLog(message, message));
			}

			return Toast(WriteLog(message, message), dismiss: true);
		}
		catch (Exception ex)
		{
			ExtensionHost.LogMessage(new LogMessage { Message = $"Bring window to current desktop failed: {ex}" });
			return Toast(WriteLog(ex.ToString(), $"{Resources.bring_window_failed} {ex.Message}"));
		}
	}

	private static string WriteLog(string details, string message)
	{
		try
		{
			var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, "desktop-move.log");
			lock (LogLock)
			{
				File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} {details}{Environment.NewLine}");
			}

			return message;
		}
		catch (Exception ex)
		{
			ExtensionHost.LogMessage(new LogMessage { Message = $"Could not write desktop move log: {ex}" });
			return $"{message} (Could not write the diagnostic log: {ex.Message})";
		}
	}

	private static CommandResult Toast(string message, bool dismiss = false) => CommandResult.ShowToast(new ToastArgs
	{
		Message = message,
		Result = dismiss ? CommandResult.Dismiss() : CommandResult.KeepOpen(),
	});
}
