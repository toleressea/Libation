using Avalonia.Media;
using Avalonia.Styling;
using LibationFileManager;
using System.Collections.Generic;
using System.Linq;

namespace LibationAvalonia.Themes;

/// <summary>
/// Carries over the colors a user edited before Libation had color themes. Those versions saved every color to
/// ChardonnayTheme.json, edited or not, so only a difference from their defaults shows that a user chose it.
/// </summary>
public static class PreviousTheme
{
	public const string FileName = "ChardonnayTheme.json";

	private static readonly Dictionary<string, (string Light, string Dark)> DefaultBrushes = new()
	{
		["SeriesEntryGridBackgroundBrush"] = ("#4CABFFAB", "#4CBED2FA"),
		["ProcessQueueBookFailedBrush"] = ("LightCoral", "#502727"),
		["ProcessQueueBookCompletedBrush"] = ("PaleGreen", "#1C3E20"),
		["ProcessQueueBookCancelledBrush"] = ("Khaki", "#4E4B15"),
		["HyperlinkNew"] = ("Blue", "CornflowerBlue"),
		["HyperlinkVisited"] = ("Purple", "Orchid"),
		["CancelRed"] = ("FireBrick", "#802727"),
		["IconFill"] = ("#231F20", "#DCE0DF"),
	};

	/// <param name="previous">The theme saved by the earlier version</param>
	/// <param name="fluentDefaults">A theme with the colors of an unchanged Fluent palette</param>
	/// <returns>Each variant the user edited, with its colors, and the built-in color theme for the others</returns>
	public static ChardonnayTheme Upgrade(ChardonnayTheme previous, ChardonnayTheme fluentDefaults, Configuration.ColorScheme colorTheme)
	{
		var upgraded = new ChardonnayTheme();
		var builtIn = ColorThemes.Create(colorTheme);

		//an unedited accent is the operating system's of that day, which can have changed since, but is the same in both variants
		var isAccentEdited = previous.GetColor(ThemeVariant.Light, "Accent") != previous.GetColor(ThemeVariant.Dark, "Accent");
		foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
		{
			var saved = previous.GetThemeColors(variant).Where(c => c.Value != default).ToList();
			if (!saved.Any(c => (c.Key != "Accent" || isAccentEdited) && IsEdited(variant, c.Key, c.Value, fluentDefaults)))
				continue;

			//skip names that no longer color anything, or the theme editor would list them
			var names = builtIn.GetThemeColors(variant);
			foreach (var (name, color) in saved.Where(c => names.ContainsKey(c.Key)))
				upgraded.SetColor(variant, name, color);
		}
		ColorThemes.FillMissing(upgraded, colorTheme);
		return upgraded;
	}

	private static bool IsEdited(ThemeVariant variant, string name, Color color, ChardonnayTheme fluentDefaults)
	{
		var original = DefaultBrushes.TryGetValue(name, out var brush)
			? Color.Parse(variant == ThemeVariant.Light ? brush.Light : brush.Dark)
			: fluentDefaults.GetColor(variant, name);
		return original != default && original != color;
	}
}
