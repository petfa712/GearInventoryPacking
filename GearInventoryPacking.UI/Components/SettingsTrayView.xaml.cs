using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class SettingsTrayView : ContentView, INotifyPropertyChanged
{
    public bool IsLightActive => AppThemeGridColum == 0;
    public bool IsAutoActive => AppThemeGridColum == 1;
    public bool IsDarkActive => AppThemeGridColum == 2;

    public static readonly BindableProperty IsOpenProperty =
        BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(SettingsTrayView), false, BindingMode.TwoWay);

    public static readonly BindableProperty IsDetailPageProperty =
        BindableProperty.Create(nameof(IsDetailPage), typeof(bool), typeof(SettingsTrayView), false);

    private IDatabaseService? DatabaseService => Handler?.MauiContext?.Services.GetService<IDatabaseService>();
    private INotificationService? NotificationService => Handler?.MauiContext?.Services.GetService<INotificationService>();
    private ILogger<SettingsTrayView>? Logger => Handler?.MauiContext?.Services.GetService<ILogger<SettingsTrayView>>();
    private INavigationService? NavigationService => Handler?.MauiContext?.Services.GetService<INavigationService>();

    public bool IsDetailPage
    {
        get => (bool)GetValue(IsDetailPageProperty);
        set => SetValue(IsDetailPageProperty, value);
    }
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public int AppThemeGridColum
    {
        get
        {
            const int lightPosition = 0;
            const int autoPosition = 1;
            const int darkPosition = 2;

            var theme = App.Current?.UserAppTheme;
            return theme switch
            {
                AppTheme.Light => lightPosition,
                AppTheme.Unspecified => autoPosition,
                AppTheme.Dark => darkPosition,
                _ => autoPosition,
            };
        }
    }

    private void OnViewLoaded(object sender, EventArgs e)
    {
        OnPropertyChanged(nameof(AppThemeGridColum));
    }

    [RelayCommand]
    private void SetTheme(string theme)
    {
        if (App.Current == null) return;
        if (Enum.TryParse(theme, out AppTheme appTheme))
        {
            App.Current.UserAppTheme = appTheme;
            Preferences.Default.Set("App_Theme", (int)appTheme);
            App.Current.Dispatcher.Dispatch(() =>
            {
                (App.Current as App)?.InternalUpdateThemeNotification(appTheme);
            });

            OnPropertyChanged(nameof(AppThemeGridColum));
            OnPropertyChanged(nameof(IsLightActive));
            OnPropertyChanged(nameof(IsAutoActive));
            OnPropertyChanged(nameof(IsDarkActive));
        }
    }

    public ICommand GoToInventoryCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoToInventoryMenuAsync();
    });

    public ICommand GoToPackingCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoToPackingListAsync();
    });

    public SettingsTrayView()
    {
        InitializeComponent();
    }

    [RelayCommand]
    private void Close() => IsOpen = false;

    [RelayCommand]
    public async Task Export()
    {
        if (DatabaseService == null) return;
        try
        {
            using var stream = await DatabaseService.GenerateExportStreamAsync();
            var fileName = $"Loadout{DateTime.Now:yyyyMMdd}.db";

            var result = await FileSaver.Default.SaveAsync(fileName, stream, CancellationToken.None);

            if (result.IsSuccessful)
            {
                if (NotificationService != null)
                    await NotificationService.ShowSnackbarAsync($"Exported to {result.FilePath}");
            }
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "Could not export database");
            await Shell.Current.DisplayAlert("Error", "Failed to export database", "OK");
        }
    }

    [RelayCommand]
    public async Task Import()
    {
        if (DatabaseService == null) return;

        bool isConfirmed = await Shell.Current.DisplayAlert("Confirm Import",
            "This will delete ALL current data and replace it with the imported database. Continue?", "Yes", "Cancel");

        if (!isConfirmed) return;
        string resultName = string.Empty;
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select a database to import (.db)"
            });

            if (result == null) return;
            resultName = result.FullPath;

            using var stream = await result.OpenReadAsync();
            await DatabaseService.RestoreDatabaseAsync(stream);

            await Shell.Current.DisplayAlert("Success", "Import complete. The app will now close, please restart the app.", "OK");

            App.Current?.Quit();
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "File: {resultName} could not be imported", resultName);
            await Shell.Current.DisplayAlert("Import Error", "The file you selected is not a valid backup.", "OK");
        }
    }
}