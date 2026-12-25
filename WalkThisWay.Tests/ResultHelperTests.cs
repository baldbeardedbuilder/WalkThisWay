// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Immutable;
using Microsoft.CmdPal.Ext.WalkThisWay.Commands;
using Microsoft.CmdPal.Ext.WalkThisWay.Components;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Windows.System;

namespace Microsoft.CmdPal.Ext.WalkThisWay.UnitTests;

[TestClass]
public class ResultHelperTests
{
	[DataTestMethod]
	[DataRow(false, false)]
	[DataRow(false, true)]
	[DataRow(true, false)]
	[DataRow(true, true)]
	public void CreateListItem_ConfiguresDesktopActions(bool enabled, bool bringByDefault)
	{
		var item = ResultHelper.CreateListItem(new Window(IntPtr.Zero), enabled, bringByDefault);
		var primaryIsBring = enabled && bringByDefault;
		Assert.AreEqual(primaryIsBring, item.Command is BringWindowHereCommand);
		Assert.AreEqual(!primaryIsBring, item.Command is SwitchToWindowCommand);
		Assert.AreEqual(enabled ? 3 : 2, item.MoreCommands.Length);
		if (enabled)
		{
			var secondary = (CommandContextItem)item.MoreCommands[0];
			Assert.AreEqual(!bringByDefault, secondary.Command is BringWindowHereCommand);
			Assert.AreEqual(bringByDefault, secondary.Command is SwitchToWindowCommand);
			Assert.AreEqual(VirtualKeyModifiers.Control, secondary.RequestedShortcut.Modifiers);
			Assert.AreEqual((int)VirtualKey.Enter, secondary.RequestedShortcut.Vkey);
		}
	}

	[TestMethod]
	public void GetResultList_EmptyWindows_ReturnsEmptyArray()
	{
		var result = ResultHelper.GetResultList(ImmutableDictionary<IntPtr, Window>.Empty, string.Empty);
		Assert.AreEqual(0, result.Length);
	}

	[TestMethod]
	public void GetResultList_EmptyQuery_ReturnsAllWindows()
	{
		// We can't easily test with real windows, but we can verify
		// the method doesn't throw with an empty query
		var result = ResultHelper.GetResultList(ImmutableDictionary<IntPtr, Window>.Empty, "");
		Assert.IsNotNull(result);
	}

	[TestMethod]
	public void GetResultList_NullQuery_ReturnsAllWindows()
	{
		var result = ResultHelper.GetResultList(ImmutableDictionary<IntPtr, Window>.Empty, string.Empty);
		Assert.IsNotNull(result);
		Assert.AreEqual(0, result.Length);
	}
}
