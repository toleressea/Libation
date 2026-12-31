using Avalonia.Media;
using Avalonia.Styling;
using LibationAvalonia.Themes;
using LibationFileManager;

namespace LibationAvalonia.Tests;

/// <summary>14.6.0 saved every color, so an unedited file must not count as the user's own theme.</summary>
[TestClass]
public class PreviousThemeTests
{
	private static ChardonnayThemeBuilder FluentDefaults() => new ChardonnayThemeBuilder()
		.Set("Accent", "#0078D7").Set("RegionColor", "#FFFFFF", ThemeVariant.Light).Set("RegionColor", "#000000", ThemeVariant.Dark);

	/// <summary>As in App.axaml of 14.6.0, with the opacity of the first one turned into alpha.</summary>
	private static ChardonnayThemeBuilder UneditedFile() => FluentDefaults()
		.Set("SeriesEntryGridBackgroundBrush", "#4CABFFAB", ThemeVariant.Light).Set("SeriesEntryGridBackgroundBrush", "#4CBED2FA", ThemeVariant.Dark)
		.Set("HyperlinkNew", "Blue", ThemeVariant.Light).Set("HyperlinkNew", "CornflowerBlue", ThemeVariant.Dark)
		.Set("IconFill", "#231F20", ThemeVariant.Light).Set("IconFill", "#DCE0DF", ThemeVariant.Dark);

	[TestMethod]
	public void An_unedited_theme_gets_the_built_in_colors()
	{
		var upgraded = PreviousTheme.Upgrade(UneditedFile().Theme, FluentDefaults().Theme, Configuration.ColorScheme.Red);

		ColorThemesTests.AssertSameColors(ColorThemes.Create(Configuration.ColorScheme.Red), upgraded);
	}

	[TestMethod]
	public void A_changed_system_accent_is_not_an_edit()
	{
		var upgraded = PreviousTheme.Upgrade(UneditedFile().Set("Accent", "#C30052").Theme, FluentDefaults().Theme, Configuration.ColorScheme.Blue);

		ColorThemesTests.AssertSameColors(ColorThemes.Create(Configuration.ColorScheme.Blue), upgraded);
	}

	[TestMethod]
	public void An_accent_edited_in_one_variant_is_kept()
	{
		var upgraded = PreviousTheme.Upgrade(UneditedFile().Set("Accent", "#C30052", ThemeVariant.Dark).Theme, FluentDefaults().Theme, Configuration.ColorScheme.Blue);

		Assert.AreEqual(Color.Parse("#C30052"), upgraded.GetColor(ThemeVariant.Dark, "Accent"));
		ColorThemesTests.AssertSameColors(ColorThemes.Create(Configuration.ColorScheme.Blue), upgraded, ThemeVariant.Light);
	}

	[TestMethod]
	public void Items_that_no_longer_exist_are_not_carried_over()
	{
		var previous = UneditedFile().Set("StoplightRed", "Red").Set("RegionColor", "#5A1E6E").Theme;
		var upgraded = PreviousTheme.Upgrade(previous, FluentDefaults().Theme, Configuration.ColorScheme.Blue);

		Assert.IsFalse(upgraded.GetThemeColors(ThemeVariant.Dark).ContainsKey("StoplightRed"));
	}

	[TestMethod]
	[DataRow("RegionColor")] // Fluent's palette
	[DataRow("HyperlinkNew")] // Libation's own brush
	public void An_edited_variant_keeps_all_its_colors(string edited)
	{
		var previous = UneditedFile().Set(edited, "#5A1E6E", ThemeVariant.Dark).Theme;
		var upgraded = PreviousTheme.Upgrade(previous, FluentDefaults().Theme, Configuration.ColorScheme.Blue);

		Assert.AreEqual(Color.Parse("#5A1E6E"), upgraded.GetColor(ThemeVariant.Dark, edited));
		Assert.AreEqual(Color.Parse("#DCE0DF"), upgraded.GetColor(ThemeVariant.Dark, "IconFill"));
		Assert.AreEqual(Color.Parse("#0078D7"), upgraded.GetColor(ThemeVariant.Dark, "AccentFillBrush"));
		ColorThemesTests.AssertSameColors(ColorThemes.Create(Configuration.ColorScheme.Blue), upgraded, ThemeVariant.Light);
	}
}
