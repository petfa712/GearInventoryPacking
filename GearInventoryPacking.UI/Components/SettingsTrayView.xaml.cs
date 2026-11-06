using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class SettingsTrayView : ContentView, INotifyPropertyChanged
{
    public bool IsLightActive => AppThemeGridColum == 0;
    public bool IsAutoActive => AppThemeGridColum == 1;
    public bool IsDarkActive => AppThemeGridColum == 2;

    private bool isContentCreated;

    public static readonly BindableProperty IsOpenProperty =
        BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(SettingsTrayView), false, BindingMode.TwoWay, propertyChanged: OnIsOpenChanged);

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
    private async Task AnimateSheet(bool open)
    {
        if (open)
        {
            MainContainer.IsVisible = true;
            TrayBorder.TranslationY = TrayBorder.Height > 0 ? TrayBorder.Height : 600; // Start off-screen
            Scrim.Opacity = 0;

            await Task.WhenAll(
                TrayBorder.TranslateToAsync(0, 0, 300, Easing.CubicOut),
                Scrim.FadeToAsync(0.7, 300)
            );
        }
        else
        {
            await Task.WhenAll(
                TrayBorder.TranslateToAsync(0, TrayBorder.Height, 250, Easing.CubicIn),
                Scrim.FadeToAsync(0, 250)
            );
            MainContainer.IsVisible = false;
        }
    }

    private static async void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is SettingsTrayView view)
        {
            view.CreateContentOnFirstUse();
            await view.AnimateSheet((bool)newValue);
        }
    }

    private void CreateContentOnFirstUse()
    {
        if (isContentCreated) return;
        InitializeComponent();
        isContentCreated = true;
    }

    private void OnViewLoaded(object sender, EventArgs e)
    {
        OnPropertyChanged(nameof(AppThemeGridColum));
    }

    private async void OnPanUpdated(object sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Running:
                var dragY = Math.Max(0, e.TotalY);
                TrayBorder.TranslationY = dragY;

                double progress = Math.Clamp(dragY / TrayBorder.Height, 0, 1);
                Scrim.Opacity = 0.7 * (1 - progress);
                break;

            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                if (TrayBorder.TranslationY > TrayBorder.Height * 0.25)
                {
                    IsOpen = false; 
                }
                else
                {
                    await Task.WhenAll(
                        TrayBorder.TranslateToAsync(0, 0, 200, Easing.CubicOut),
                        Scrim.FadeToAsync(0.7, 200)
                    );
                }
                break;
        }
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

    // Nearly every page has a tray but few ever open it, so its content is only built
    // on first open; building it up front was a large share of each page's load time.
    public SettingsTrayView()
    {
        IsVisible = false;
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
            await Shell.Current.DisplayAlertAsync("Error", "Failed to export database", "OK");
        }
    }

    [RelayCommand]
    public async Task Import()
    {
        if (DatabaseService == null) return;

        bool isConfirmed = await Shell.Current.DisplayAlertAsync("Confirm Import",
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

            await Shell.Current.DisplayAlertAsync("Success", "Import complete. The app will now close, please restart the app.", "OK");

            App.Current?.Quit();
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "File: {resultName} could not be imported", resultName);
            await Shell.Current.DisplayAlertAsync("Import Error", "The file you selected is not a valid backup.", "OK");
        }
    }
}