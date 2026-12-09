// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.IO;
using System.Text.Json;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.CmdPal.Ext.WalkThisWay.UnitTests;

[TestClass]
public class DesktopSettingsTests
{
	[TestMethod]
	public void DesktopSettings_AreOptInAndPersist()
	{
		var path = Path.Combine(Path.GetTempPath(), $"walkthisway-settings-{Guid.NewGuid():N}.json");
		try
		{
			var settings = new SettingsManager(path);
			Assert.IsFalse(settings.EnableMultipleDesktops);
			Assert.IsFalse(settings.ShowDesktopBadges);
			Assert.IsFalse(settings.BringByDefault);

			var form = (FormContent)settings.CommandSettings.SettingsPage.GetContent()[0];
			using var card = JsonDocument.Parse(form.TemplateJson);
			var section = card.RootElement.GetProperty("actions")[1];
			Assert.AreEqual("Action.ShowCard", section.GetProperty("type").GetString());
			Assert.AreEqual("Multiple virtual desktops", section.GetProperty("title").GetString());

			form.SubmitForm("""
				{
				  "walkThisWay.EnableMultipleDesktops": "true",
				  "walkThisWay.ShowDesktopBadges": "true",
				  "walkThisWay.DesktopBadgeStyle": "icon",
				  "walkThisWay.DefaultDesktopAction": "bring"
				}
				""", "{}");

			var reloaded = new SettingsManager(path);
			Assert.IsTrue(reloaded.EnableMultipleDesktops);
			Assert.IsTrue(reloaded.ShowDesktopBadges);
			Assert.IsTrue(reloaded.ShowWallpaperBadges);
			Assert.IsTrue(reloaded.BringByDefault);

			reloaded.Settings.Update("""{ "walkThisWay.EnableMultipleDesktops": "false" }""");
			Assert.IsFalse(reloaded.ShowDesktopBadges);
			Assert.IsFalse(reloaded.ShowWallpaperBadges);
			Assert.IsFalse(reloaded.BringByDefault);
		}
		finally
		{
			File.Delete(path);
		}
	}
}
