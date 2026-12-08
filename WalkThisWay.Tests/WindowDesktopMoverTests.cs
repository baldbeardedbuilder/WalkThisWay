// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CmdPal.Ext.WalkThisWay.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.CmdPal.Ext.WalkThisWay.UnitTests;

[TestClass]
public class WindowDesktopMoverTests
{
	[DataTestMethod]
	[DataRow(22621, false)]
	[DataRow(22631, false)]
	[DataRow(26100, true)]
	[DataRow(26300, true)]
	[DataRow(19045, false)]
	[DataRow(22000, false)]
	[DataRow(26200, false)]
	[DataRow(26400, false)]
	public void IsSupportedBuild_OnlyKnownBuildsAreAllowed(int build, bool expected)
	{
		Assert.AreEqual(expected, WindowDesktopMover.IsSupportedBuild(build));
	}
}
