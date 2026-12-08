// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CmdPal.Ext.WalkThisWay.Components;
using Microsoft.CmdPal.Ext.WalkThisWay.Helpers;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace Microsoft.CmdPal.Ext.WalkThisWay.Commands;

internal sealed partial class BringWindowHereCommand(Window window) : InvokableCommand
{
	public override string Name => Resources.bring_window_here;

	public override IconInfo Icon => Icons.BringHereIcon;

	public override ICommandResult Invoke()
	{
		try
		{
			var moved = WindowDesktopMover.BringHere(window.Hwnd, window.ProcessId);
			return Toast(moved ? Resources.bring_window_succeeded : Resources.bring_window_already_here);
		}
		catch (Exception ex)
		{
			ExtensionHost.LogMessage(new LogMessage { Message = $"Bring window to current desktop failed: {ex}" });
			return Toast($"{Resources.bring_window_failed} {ex.Message}");
		}
	}

	private static CommandResult Toast(string message) => CommandResult.ShowToast(new ToastArgs
	{
		Message = message,
		Result = CommandResult.KeepOpen(),
	});
}
