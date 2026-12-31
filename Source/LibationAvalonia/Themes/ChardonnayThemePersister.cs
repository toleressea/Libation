using Avalonia.Media;
using Dinah.Core.IO;
using FileManager;
using LibationFileManager;
using Newtonsoft.Json;
using System;

namespace LibationAvalonia.Themes;

public class ChardonnayThemePersister : JsonFilePersister<ChardonnayTheme>
{
	private static string jsonPath => System.IO.Path.Combine(Configuration.Instance.LibationFiles.Location, "ColorTheme.json");

	public ChardonnayThemePersister(string path)
		: base(path, null) { }
	public ChardonnayThemePersister(ChardonnayTheme target, string path)
		: base(target, path, null) { }

	protected override JsonSerializerSettings GetSerializerSettings()
		=> new JsonSerializerSettings { Converters = { new ColorConverter() } };

	public static ChardonnayThemePersister? Create()
	{
		try
		{
			if (!System.IO.File.Exists(jsonPath))
				return new ChardonnayThemePersister(CreateFirstTheme(), jsonPath);

			var persister = new ChardonnayThemePersister(jsonPath);
			ColorThemes.FillMissing(persister.Target, Configuration.Instance.ColorTheme);
			return persister;
		}
		catch (Exception ex)
		{
			try
			{
				Serilog.Log.Logger.Error(ex, $"Failed to open {jsonPath}. Overwriting with empty file.");
				FileUtility.SaferDelete(jsonPath);
				return new ChardonnayThemePersister(ColorThemes.Create(Configuration.Instance.ColorTheme), jsonPath);
			}
			catch (Exception ex2)
			{
				Serilog.Log.Logger.Error(ex2, $"Failed to open {jsonPath}.");
				return null;
			}
		}
	}

	/// <summary>The saved theme, with the colors of both variants.</summary>
	public static ChardonnayTheme GetSavedTheme()
	{
		using var persister = Create();
		return (ChardonnayTheme?)persister?.Target.Clone() ?? ColorThemes.Create(Configuration.Instance.ColorTheme);
	}

	private static ChardonnayTheme CreateFirstTheme()
	{
		var colorTheme = Configuration.Instance.ColorTheme;
		var previousPath = System.IO.Path.Combine(Configuration.Instance.LibationFiles.Location, PreviousTheme.FileName);
		if (App.DefaultThemeColors is { } fluentDefaults && System.IO.File.Exists(previousPath))
		{
			try
			{
				using var previous = new ChardonnayThemePersister(previousPath);
				return PreviousTheme.Upgrade(previous.Target, fluentDefaults, colorTheme);
			}
			catch (Exception ex)
			{
				Serilog.Log.Logger.Error(ex, $"Failed to read the colors in {previousPath}. Using the built-in ones.");
			}
		}
		return ColorThemes.Create(colorTheme);
	}

	/// <summary> Store colors as #ARGB values so that the json file is easier to manually edit </summary>
	private class ColorConverter : JsonConverter
	{
		public override bool CanConvert(Type objectType) => objectType == typeof(Color);

		public override object ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
			=> reader.Value is string hexColor && Color.TryParse(hexColor, out var color) ? color : default;

		public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
		{
			if (value is Color color)
				writer.WriteValue(color.ToString());
		}
	}
}
