// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.IO;
using Microsoft.CmdPal.Ext.WalkThisWay.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.CmdPal.Ext.WalkThisWay.UnitTests;

[TestClass]
public class VirtualDesktopNamesTests
{
	[TestMethod]
	public void ParseDesktopIds_PreservesOrder()
	{
		var first = Guid.NewGuid();
		var second = Guid.NewGuid();
		var data = first.ToByteArray().Concat(second.ToByteArray()).ToArray();

		CollectionAssert.AreEqual(new[] { first, second }, VirtualDesktopNames.ParseDesktopIds(data));
	}

	[TestMethod]
	public void ParseDesktopIds_RejectsIncompleteGuid()
	{
		Assert.ThrowsException<InvalidDataException>(() => VirtualDesktopNames.ParseDesktopIds(new byte[17]));
	}
}
