// Copyright (c) Bald Bearded Builder LLC
// Bald Bearded Builder LLC licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Immutable;
using Microsoft.CmdPal.Ext.WalkThisWay.Commands;
using Microsoft.CmdPal.Ext.WalkThisWay.Helpers;
using Microsoft.CmdPal.Ext.WalkThisWay.Pages;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Windows.System;

namespace Microsoft.CmdPal.Ext.WalkThisWay.Components;

internal static class ResultHelper
{
	private static readonly Lock _cacheLock = new();
	private static readonly Dictionary<IntPtr, CachedWindowItem> _cache = [];

	internal static void UpdateCachedTitles(ImmutableDictionary<IntPtr, Window> windows)
	{
		lock (_cacheLock)
		{
			foreach (var (hwnd, window) in windows)
			{
				if (_cache.TryGetValue(hwnd, out var cached))
				{
					if (cached.Title != window.Title)
					{
						cached.Title = window.Title;
						cached.ListItem.Title = window.Title;
					}
				}
			}
		}
	}

	internal static IListItem[] GetResultList(ImmutableDictionary<IntPtr, Window> windows, string query)
	{
		if (windows.Count == 0)
		{
			lock (_cacheLock)
			{
				_cache.Clear();
			}

			return [];
		}

		var settings = SettingsManager.Instance;
		var desktopNames = settings.ShowDesktopBadges ? VirtualDesktopNames.GetDesktopNames() : null;
		var wallpapers = settings.ShowWallpaperBadges && desktopNames is not null
			? WindowDesktopMover.GetWallpaperPaths(desktopNames.Keys)
			: null;
		lock (_cacheLock)
		{
			// Remove entries for windows that no longer exist
			var staleKeys = _cache.Keys.Where(k => !windows.ContainsKey(k)).ToList();
			foreach (var key in staleKeys)
			{
				_cache.Remove(key);
			}

			// Update or create entries for current windows
			foreach (var (hwnd, window) in windows)
			{
				if (_cache.TryGetValue(hwnd, out var existing) &&
					(existing.ProcessId != window.ProcessId ||
					 existing.DesktopActionsEnabled != settings.EnableMultipleDesktops ||
					 existing.BringByDefault != settings.BringByDefault))
				{
					_cache.Remove(hwnd);
				}

				if (_cache.TryGetValue(hwnd, out var cached))
				{
					if (cached.Title != window.Title || cached.ProcessName != window.ProcessName)
					{
						cached.Title = window.Title;
						cached.ProcessName = window.ProcessName;
						cached.ListItem.Title = window.Title;
						cached.ListItem.Subtitle = window.ProcessName;
						cached.ListItem.Icon = window.GetIconInfo();
					}
				}
				else
				{
					_cache[hwnd] = new CachedWindowItem
					{
						Title = window.Title,
						ProcessName = window.ProcessName,
						ProcessId = window.ProcessId,
						DesktopActionsEnabled = settings.EnableMultipleDesktops,
						BringByDefault = settings.BringByDefault,
						ListItem = CreateListItem(window, settings.EnableMultipleDesktops, settings.BringByDefault),
					};
				}

				var desktopId = desktopNames is not null ? VirtualDesktopHelper.GetWindowDesktopId(hwnd) : Guid.Empty;
				if (desktopNames is not null && desktopNames.TryGetValue(desktopId, out var desktopName))
				{
					_cache[hwnd].ListItem.Tags = wallpapers is not null && wallpapers.TryGetValue(desktopId, out var path)
						? [new Tag { Icon = new IconInfo(path), ToolTip = desktopName }]
						: [new Tag(desktopName)];
				}
				else
				{
					_cache[hwnd].ListItem.Tags = [];
				}
			}
		}

		IEnumerable<Window> filtered = windows.Values;

		if (!string.IsNullOrWhiteSpace(query))
		{
			var lowerQuery = query.ToLowerInvariant();
			filtered = windows.Values
				.Select(w => new
				{
					Window = w,
					Score = ScoreWindow(w, lowerQuery),
				})
				.Where(x => x.Score > 0)
				.OrderByDescending(x => x.Score)
				.Select(x => x.Window);
		}

		lock (_cacheLock)
		{
			return filtered.Select(w => _cache[w.Hwnd].ListItem).ToArray<IListItem>();
		}
	}

	private static int ScoreWindow(Window window, string query)
	{
		int score = 0;

		var titleLower = window.Title.ToLowerInvariant();
		var processLower = window.ProcessName.ToLowerInvariant();

		// Exact substring match
		if (titleLower.Contains(query))
		{
			score += 100;
			if (titleLower.StartsWith(query, StringComparison.Ordinal))
			{
				score += 50;
			}
		}

		if (processLower.Contains(query))
		{
			score += 80;
			if (processLower.StartsWith(query, StringComparison.Ordinal))
			{
				score += 40;
			}
		}

		// Fuzzy character matching
		if (score == 0)
		{
			score += FuzzyMatch(titleLower, query) * 2;
			score += FuzzyMatch(processLower, query);
		}

		return score;
	}

	private static int FuzzyMatch(string text, string query)
	{
		int queryIndex = 0;
		int matches = 0;

		for (int i = 0; i < text.Length && queryIndex < query.Length; i++)
		{
			if (text[i] == query[queryIndex])
			{
				matches++;
				queryIndex++;
			}
		}

		// Only count as a match if all query characters were found in order
		return queryIndex == query.Length ? matches : 0;
	}

	internal static WindowWalkerListItem CreateListItem(Window window, bool desktopActionsEnabled, bool bringByDefault)
	{
		var switchCommand = new SwitchToWindowCommand(window);
		var bringCommand = new BringWindowHereCommand(window);
		ICommand primary = desktopActionsEnabled && bringByDefault ? bringCommand : switchCommand;
		var contextItems = new List<IContextItem>();
		if (desktopActionsEnabled)
		{
			ICommand secondary = bringByDefault ? switchCommand : bringCommand;
			contextItems.Add(new CommandContextItem(secondary)
			{
				Title = bringByDefault ? Resources.switch_to_window : Resources.bring_window_here,
				Icon = bringByDefault ? Icons.SwitchIcon : Icons.BringHereIcon,
				RequestedShortcut = KeyChordHelpers.FromModifiers(ctrl: true, vkey: VirtualKey.Enter),
			});
		}

		contextItems.Add(new CommandContextItem(new CloseWindowCommand(window))
		{
			Title = Resources.close_window,
			Icon = Icons.CloseIcon,
		});
		contextItems.Add(new CommandContextItem(new EndTaskCommand(window))
		{
			Title = Resources.end_task,
			Icon = Icons.EndTaskIcon,
		});

		var listItem = new WindowWalkerListItem(primary)
		{
			Title = window.Title,
			Subtitle = window.ProcessName,
			Icon = window.GetIconInfo(),
			MoreCommands = [.. contextItems],
		};

		return listItem;
	}

	private sealed class CachedWindowItem
	{
		public required string Title { get; set; }

		public required string ProcessName { get; set; }

		public required uint ProcessId { get; set; }

		public required bool DesktopActionsEnabled { get; set; }

		public required bool BringByDefault { get; set; }

		public required WindowWalkerListItem ListItem { get; set; }
	}
}
