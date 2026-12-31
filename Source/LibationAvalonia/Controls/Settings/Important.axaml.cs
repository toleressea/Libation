using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using AudibleUtilities;
using LibationAvalonia.Dialogs;
using LibationAvalonia.ViewModels.Settings;
using LibationFileManager;
using LibationUiBase;
using System;
using System.Linq;
using LibationUiBase.Resources;

namespace LibationAvalonia.Controls.Settings;

public partial class Important : UserControl
{
	private ImportantSettingsVM? ViewModel => DataContext as ImportantSettingsVM;
	public Important()
	{
		InitializeComponent();
		if (Design.IsDesignMode)
		{
			DataContext = new ImportantSettingsVM(Configuration.CreateMockInstance());
		}

		ThemeComboBox.SelectionChanged += ThemeComboBox_SelectionChanged;
		ColorThemeComboBox.SelectionChanged += ColorThemeComboBox_SelectionChanged;
	}

	private async void ExportMasterKey_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
	{
		var owner = this.GetParentWindow();
		if (!await TokenStorageSettingsUi.ConfirmExportMasterKeyAsync(owner))
			return;

		var options = new FilePickerSaveOptions
		{
			Title = TokenStorageSettingsUi.ExportConfirmCaption,
			SuggestedFileName = IdentityTokenStorageWiring.DefaultMasterKeyFileName,
			DefaultExtension = "key",
			ShowOverwritePrompt = true,
			FileTypeChoices =
			[
				new(Strings.Important_MasterKeyKey) { Patterns = ["*.key"] },
				new(Strings.Important_AllFiles) { Patterns = ["*"] }
			]
		};

		var selectedFile = (await owner.StorageProvider.SaveFilePickerAsync(options))?.TryGetLocalPath();
		if (selectedFile is null)
			return;

		await TokenStorageSettingsUi.ExportMasterKeyToFileAsync(owner, selectedFile);
	}

	private async void ExportConversionSettings_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
	{
		var owner = this.GetParentWindow();
		var options = new FilePickerSaveOptions
		{
			Title = ConversionSettingsUi.ExportCaption,
			SuggestedFileName = ConversionSettingsTransfer.DefaultFileName,
			DefaultExtension = "json",
			ShowOverwritePrompt = true,
			FileTypeChoices =
			[
				new(Strings.Important_JSON) { Patterns = ["*.json"] },
				new(Strings.Important_AllFiles) { Patterns = ["*"] }
			]
		};

		var selectedFile = (await owner.StorageProvider.SaveFilePickerAsync(options))?.TryGetLocalPath();
		if (selectedFile is null)
			return;

		await ConversionSettingsUi.ExportToFileAsync(owner, Configuration.Instance, selectedFile);
	}

	private async void ImportConversionSettings_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
	{
		var owner = this.GetParentWindow();
		var options = new FilePickerOpenOptions
		{
			Title = ConversionSettingsUi.ImportCaption,
			AllowMultiple = false,
			FileTypeFilter =
			[
				new(Strings.Important_JSON) { Patterns = ["*.json"] },
				new(Strings.Important_AllFiles) { Patterns = ["*"] }
			]
		};

		var selectedFile = (await owner.StorageProvider.OpenFilePickerAsync(options)).FirstOrDefault()?.TryGetLocalPath();
		if (selectedFile is null)
			return;

		if (!await ConversionSettingsUi.ConfirmImportAsync(owner))
			return;

		if (await ConversionSettingsUi.ImportFromFileAsync(owner, Configuration.Instance, selectedFile))
			(owner as SettingsDialog)?.ReloadConversionSettings();
	}

	private void EditThemeColors_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
	{
		if (App.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
		{
			//Only allow a single instance of the theme picker
			//Show it as a window, not a dialog, so users can preview
			//their changes throughout the entire app.
			if (lifetime.Windows.OfType<ThemePickerDialog>().FirstOrDefault() is ThemePickerDialog dialog)
			{
				dialog.BringIntoView();
			}
			else
			{
				var themePicker = new ThemePickerDialog();
				themePicker.Show();
			}
		}
	}

	private void ThemeComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
		=> ChangeTheme(ThemeComboBox, ThemeComboBox_SelectionChanged,
			() => Configuration.Instance.ThemeVariant = ViewModel?.ThemeVariant.Value ?? Configuration.Theme.System);

	private void ColorThemeComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
		=> ChangeTheme(ColorThemeComboBox, ColorThemeComboBox_SelectionChanged,
			() => Configuration.Instance.ColorTheme = ViewModel?.ColorTheme.Value ?? Configuration.ColorScheme.Blue);

	private static void ChangeTheme(ComboBox comboBox, EventHandler<SelectionChangedEventArgs> handler, Action apply)
	{
		//Remove the combo box before changing the theme, then re-add it.
		//This is a workaround to a crash that will happen if the theme
		//is changed while the combo box is open
		comboBox.SelectionChanged -= handler;
		var parent = comboBox.Parent as Panel;
		var index = parent?.Children.IndexOf(comboBox) ?? -1;
		if (parent?.Children.Remove(comboBox) ?? false)
		{
			apply();
			parent.Children.Insert(index, comboBox);
		}
		comboBox.SelectionChanged += handler;
	}
}
