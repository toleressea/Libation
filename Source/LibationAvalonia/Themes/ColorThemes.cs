using Avalonia.Media;
using Avalonia.Styling;
using LibationFileManager;
using System.Collections.Generic;

namespace LibationAvalonia.Themes;

/// <summary>The built-in color themes. Each one is a few named colors per variant, and every themed item is derived from them.</summary>
public static class ColorThemes
{
	private record Swatch(
		string Ground, string Shade, string Raised, string Hover, string Selected, string Edge,
		string Text, string Muted, string Dim,
		string Accent, string AccentHover, string OnAccent, string Progress,
		string Error, string ErrorGround);

	private static readonly Dictionary<Configuration.ColorScheme, (Swatch Light, Swatch Dark)> Swatches = new()
	{
		[Configuration.ColorScheme.Blue] = (
			new("#F3F6FA", "#E6ECF3", "#FFFFFF", "#E3EAF2", "#CFE0F5", "#C2CCD8", "#1A2330", "#526070", "#7C8898", "#1D62C4", "#3377D6", "#FFFFFF", "#8DBBF2", "#B3372B", "#F3CFCB"),
			new("#1C2129", "#151920", "#2A313C", "#252C36", "#2C3D57", "#3D4756", "#E9EDF3", "#9AA6B6", "#6C788A", "#6CB0FF", "#8CC2FF", "#0F1C2E", "#2B63A6", "#F08A80", "#4A2B2E")),
		[Configuration.ColorScheme.Green] = (
			new("#EDF1E9", "#E1E8DE", "#FBFCF9", "#E2E9DF", "#D3DDD1", "#C3CEC4", "#1C2B25", "#52675C", "#7D9086", "#7A5C00", "#92700A", "#FFFFFF", "#E0BE55", "#A33A2C", "#F0C9C1"),
			new("#1C2B25", "#15211C", "#283A32", "#263830", "#324840", "#3A5046", "#EAEDE2", "#9FB0A5", "#6F8478", "#E2C45C", "#EFD57A", "#1C2B25", "#756226", "#E58A7B", "#4A2B27")),
		[Configuration.ColorScheme.Red] = (
			new("#F8F2F3", "#F0E5E8", "#FFFFFF", "#EFE2E6", "#EBD0D8", "#D8C5CA", "#2F1A21", "#6E535B", "#978087", "#9B2C4A", "#B23F5E", "#FFFFFF", "#E3A6B7", "#B3372B", "#F3CFCB"),
			new("#2A1B21", "#20141A", "#3B2830", "#35242B", "#4C2F3A", "#55404A", "#F1E8E9", "#B9A3A9", "#8B747B", "#E88CA0", "#F0A5B5", "#2A1119", "#93405A", "#F2A07A", "#54302A")),
		[Configuration.ColorScheme.Charcoal] = (
			new("#F5F5F5", "#E9E9E9", "#FFFFFF", "#E8E8E8", "#DADADA", "#CCCCCC", "#222222", "#5C5C5C", "#888888", "#8A5A00", "#A26D0C", "#FFFFFF", "#E0B56A", "#B3372B", "#F3CFCB"),
			new("#262626", "#1D1D1D", "#343434", "#303030", "#424242", "#4A4A4A", "#EDEDED", "#A8A8A8", "#787878", "#D6A04C", "#E3B56C", "#241A0A", "#80602E", "#F08A80", "#4D2E2B")),
	};

	public static ChardonnayTheme Create(Configuration.ColorScheme colorTheme)
	{
		var (light, dark) = Swatches.TryGetValue(colorTheme, out var found) ? found : Swatches[Configuration.ColorScheme.Blue];
		var theme = new ChardonnayTheme();
		Fill(theme, ThemeVariant.Light, light);
		Fill(theme, ThemeVariant.Dark, dark);
		return theme;
	}

	/// <summary>Replace every color in <paramref name="target"/> with those of a built-in theme.</summary>
	public static void CopyTo(Configuration.ColorScheme colorTheme, ChardonnayTheme target)
	{
		var source = Create(colorTheme);
		foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
			foreach (var (name, color) in source.GetThemeColors(variant))
				target.SetColor(variant, name, color);
	}

	/// <summary>
	/// Give a color to every item <paramref name="theme"/> has none for, as in themes saved before those items existed.
	/// They follow the theme's own colors, so that an edited theme keeps its look.
	/// </summary>
	public static void FillMissing(ChardonnayTheme theme, Configuration.ColorScheme colorTheme)
	{
		var builtIn = Create(colorTheme);
		foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
		{
			//read from a copy, so that a color filled in here is not taken for one of the theme's own
			var own = theme.GetThemeColors(variant);
			var accent = own.GetValueOrDefault("Accent");
			foreach (var (name, builtInColor) in builtIn.GetThemeColors(variant))
			{
				if (own.GetValueOrDefault(name) != default)
					continue;

				var derived = name switch
				{
					"AccentFillBrush" or "AccentFillHoverBrush" or "ProgressFillBrush" => accent,
					"OnAccentFillBrush" => accent == default ? default : IsLight(accent) ? Colors.Black : Colors.White,
					"GlassOutlineBrush" => own.GetValueOrDefault("BaseMedium"),
					"RowRuleBrush" => own.GetValueOrDefault("BaseLow"),
					"QueuePaneBrush" => own.GetValueOrDefault("RegionColor"),
					_ when name.StartsWith("DataGridRowSelected") => accent == default ? default : Color.FromArgb(0x66, accent.R, accent.G, accent.B),
					_ => default
				};
				theme.SetColor(variant, name, derived == default ? builtInColor : derived);
			}
		}
	}

	//black has more contrast than white above this relative luminance
	private static bool IsLight(Color c)
	{
		static double linear(byte channel)
			=> channel / 255d is var v && v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
		return 0.2126 * linear(c.R) + 0.7152 * linear(c.G) + 0.0722 * linear(c.B) > 0.179;
	}

	private static void Fill(ChardonnayTheme theme, ThemeVariant variant, Swatch s)
	{
		void set(string name, string hex, byte alpha = 255)
		{
			var c = Color.Parse(hex);
			theme.SetColor(variant, name, Color.FromArgb(alpha, c.R, c.G, c.B));
		}

		var alt = variant == ThemeVariant.Light ? s.Raised : s.Ground;

		//Avalonia Fluent palette
		set("Accent", s.Accent);
		set("RegionColor", s.Ground);
		set("ErrorText", s.Error);
		set("AltHigh", alt);
		set("AltMediumHigh", alt, 0xCC);
		set("AltMedium", alt, 0x99);
		set("AltMediumLow", alt, 0x66);
		set("AltLow", alt, 0x33);
		set("BaseHigh", s.Text);
		set("BaseMediumHigh", s.Text, 0xDD);
		set("BaseMedium", s.Muted);
		set("BaseMediumLow", s.Dim);
		set("BaseLow", s.Edge);
		set("ChromeAltLow", s.Text);
		set("ChromeBlackHigh", "#000000");
		set("ChromeBlackMedium", "#000000", 0xCC);
		set("ChromeBlackMediumLow", "#000000", 0x66);
		set("ChromeBlackLow", "#000000", 0x33);
		set("ChromeDisabledHigh", s.Hover);
		set("ChromeDisabledLow", s.Dim);
		set("ChromeGray", s.Dim);
		set("ChromeHigh", s.Edge);
		set("ChromeLow", s.Shade);
		set("ChromeMedium", s.Hover);
		set("ChromeMediumLow", s.Raised);
		set("ChromeWhite", "#FFFFFF");
		set("ListLow", s.Hover);
		set("ListMedium", s.Selected);

		//Libation brushes, declared in App.axaml
		set("AccentFillBrush", s.Accent);
		set("AccentFillHoverBrush", s.AccentHover);
		set("OnAccentFillBrush", s.OnAccent);
		set("ProgressFillBrush", s.Progress);
		set("GlassOutlineBrush", s.Muted);
		set("RowRuleBrush", variant == ThemeVariant.Light ? s.Selected : s.Raised);
		set("QueuePaneBrush", s.Shade);
		set("IconFill", s.Text, 0xDD);
		set("HyperlinkNew", s.Accent);
		set("HyperlinkVisited", s.Muted);
		set("CancelRed", s.Error);
		set("SeriesEntryGridBackgroundBrush", s.Selected, 0x66);
		set("ProcessQueueBookFailedBrush", s.ErrorGround);
		set("ProcessQueueBookCompletedBrush", s.Hover);
		set("ProcessQueueBookCancelledBrush", s.Raised);
		set("DataGridRowSelectedBackgroundBrush", s.Selected);
		set("DataGridRowSelectedHoveredBackgroundBrush", s.Selected);
		set("DataGridRowSelectedUnfocusedBackgroundBrush", s.Selected);
		set("DataGridRowSelectedHoveredUnfocusedBackgroundBrush", s.Selected);
	}
}
