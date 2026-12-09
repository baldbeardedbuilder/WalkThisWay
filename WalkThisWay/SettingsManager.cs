// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.IO;
using System.Text.Json;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace Microsoft.CmdPal.Ext.WalkThisWay;

internal sealed partial class SettingsManager : JsonSettingsManager
{
	private const string Namespace = "walkThisWay";

	private static readonly Lazy<SettingsManager> _instance = new(() => new SettingsManager());

	internal static SettingsManager Instance => _instance.Value;

	private static string Namespaced(string propertyName) => $"{Namespace}.{propertyName}";

	private readonly ToggleSetting _dockCurrentDesktopOnly = new(
		Namespaced(nameof(DockCurrentDesktopOnly)),
		Resources.setting_dock_current_desktop_only,
		Resources.setting_dock_current_desktop_only_description,
		true);

	internal bool DockCurrentDesktopOnly => _dockCurrentDesktopOnly.Value;

	private readonly ToggleSetting _enableMultipleDesktops = new(Namespaced(nameof(EnableMultipleDesktops)), false);
	private readonly ToggleSetting _showDesktopBadges = new(Namespaced(nameof(ShowDesktopBadges)), true);
	private readonly ChoiceSetSetting _desktopBadgeStyle = new(
		Namespaced("DesktopBadgeStyle"),
		[new(Resources.desktop_settings_badge_name, "name"), new(Resources.desktop_settings_badge_icon, "icon")]);
	private readonly ChoiceSetSetting _defaultDesktopAction = new(
		Namespaced("DefaultDesktopAction"),
		[
			new(Resources.desktop_settings_focus, "focus"),
			new(Resources.desktop_settings_bring, "bring"),
		]);

	internal bool EnableMultipleDesktops => _enableMultipleDesktops.Value;
	internal bool ShowDesktopBadges => EnableMultipleDesktops && _showDesktopBadges.Value;
	internal bool ShowWallpaperBadges => ShowDesktopBadges && _desktopBadgeStyle.Value == "icon";
	internal bool BringByDefault => EnableMultipleDesktops && _defaultDesktopAction.Value == "bring";
	internal ICommandSettings CommandSettings { get; }
	internal event Action? Changed;

	internal SettingsManager(string? filePath = null)
	{
		FilePath = filePath ?? SettingsJsonPath();

		Settings.Add(_dockCurrentDesktopOnly);
		Settings.Add(_enableMultipleDesktops);
		Settings.Add(_showDesktopBadges);
		Settings.Add(_desktopBadgeStyle);
		Settings.Add(_defaultDesktopAction);

		LoadSettings();

		Settings.SettingsChanged += (_, _) => SaveSettings();
		CommandSettings = new WalkThisWayCommandSettings(this);
	}

	private static string SettingsJsonPath()
	{
		var directory = Utilities.BaseSettingsPath("WalkThisWay");
		Directory.CreateDirectory(directory);
		return Path.Combine(directory, "settings.json");
	}

	private sealed partial class WalkThisWayCommandSettings(SettingsManager manager) : ICommandSettings
	{
		public IContentPage SettingsPage { get; } = new WalkThisWaySettingsPage(manager);
	}

	private sealed partial class WalkThisWaySettingsPage : ContentPage
	{
		private readonly SettingsManager _manager;

		internal WalkThisWaySettingsPage(SettingsManager manager)
		{
			_manager = manager;
			Name = "Settings";
			Icon = new IconInfo("\uE713");
			_manager.Changed += OnSettingsChanged;
		}

		public override IContent[] GetContent() => [new WalkThisWaySettingsForm(_manager)];

		private void OnSettingsChanged() => RaiseItemsChanged();
	}

	private sealed partial class WalkThisWaySettingsForm : FormContent
	{
		private readonly SettingsManager _manager;

		internal WalkThisWaySettingsForm(SettingsManager manager)
		{
			_manager = manager;
			string Json(string value) => $"\"{JsonEncodedText.Encode(value)}\"";
			TemplateJson = $$"""
			{
			  "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
			  "type": "AdaptiveCard", "version": "1.5",
			  "body": [
			    { "type": "Input.Toggle", "id": {{Json(manager._dockCurrentDesktopOnly.Key)}}, "title": {{Json(Resources.setting_dock_current_desktop_only)}}, "value": "{{(manager.DockCurrentDesktopOnly ? "true" : "false")}}", "valueOn": "true", "valueOff": "false" }
			  ],
			  "actions": [
			    { "type": "Action.Submit", "title": {{Json(Resources.desktop_settings_save_dock)}} },
			    { "type": "Action.ShowCard", "title": {{Json(Resources.desktop_settings_section)}},
			      "card": {
			        "type": "AdaptiveCard", "body": [
			          { "type": "Input.Toggle", "id": {{Json(manager._enableMultipleDesktops.Key)}}, "title": {{Json(Resources.desktop_settings_enable)}}, "value": "{{(manager.EnableMultipleDesktops ? "true" : "false")}}", "valueOn": "true", "valueOff": "false" },
			          { "type": "Input.Toggle", "id": {{Json(manager._showDesktopBadges.Key)}}, "title": {{Json(Resources.desktop_settings_show_badges)}}, "value": "{{(manager._showDesktopBadges.Value ? "true" : "false")}}", "valueOn": "true", "valueOff": "false" },
			          { "type": "Input.ChoiceSet", "id": {{Json(manager._desktopBadgeStyle.Key)}}, "label": {{Json(Resources.desktop_settings_badge_style)}}, "value": {{Json(manager._desktopBadgeStyle.Value ?? "name")}},
			            "choices": [ { "title": {{Json(Resources.desktop_settings_badge_name)}}, "value": "name" }, { "title": {{Json(Resources.desktop_settings_badge_icon)}}, "value": "icon" } ] },
			          { "type": "Input.ChoiceSet", "id": {{Json(manager._defaultDesktopAction.Key)}}, "label": {{Json(Resources.desktop_settings_default_action)}}, "value": {{Json(manager._defaultDesktopAction.Value ?? "focus")}},
			            "choices": [ { "title": {{Json(Resources.desktop_settings_focus)}}, "value": "focus" }, { "title": {{Json(Resources.desktop_settings_bring)}}, "value": "bring" } ] },
			          { "type": "TextBlock", "text": {{Json(Resources.desktop_settings_shortcut)}}, "wrap": true, "isSubtle": true }
			        ],
			        "actions": [ { "type": "Action.Submit", "title": {{Json(Resources.desktop_settings_save)}} } ]
			      }
			    }
			  ]
			}
			""";
		}

		public override ICommandResult SubmitForm(string inputs, string data)
		{
			_manager.Settings.Update(inputs);
			_manager.SaveSettings();
			_manager.Changed?.Invoke();
			return CommandResult.KeepOpen();
		}
	}
}
