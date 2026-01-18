using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Interfaces.Services;
using System.ComponentModel;

namespace GearInventoryPacking.UI.Components;

public partial class SettingsTrayView : ContentView, INotifyPropertyChanged
{
    public static readonly BindableProperty IsOpenProperty =
        BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(SettingsTrayView), false, BindingMode.TwoWay);
    private IDatabaseService? DatabaseService => Handler?.MauiContext?.Services.GetService<IDatabaseService>();
    private INotificationService? NotificationService => Handler?.MauiContext?.Services.GetService<INotificationService>();

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    // Logic for Dark Mode Toggle
    public bool IsDarkMode
    {
        get
        {
            return App.Current?.UserAppTheme == AppTheme.Dark ||
                   (App.Current?.UserAppTheme == AppTheme.Unspecified &&
                    App.Current?.RequestedTheme == AppTheme.Dark);
        }
        set
        {
            App.Current.UserAppTheme = value ? AppTheme.Dark : AppTheme.Light;
            OnPropertyChanged(nameof(IsDarkMode));
            OnPropertyChanged(nameof(IsLightMode));
        }
    }

    public bool IsLightMode => !IsDarkMode;

    [RelayCommand]
    private void SetTheme(string theme)
    {
        IsDarkMode = theme == "dark";
    }

    public SettingsTrayView()
    {
        InitializeComponent();
    }

    [RelayCommand]
    private void Close() => IsOpen = false;

    [RelayCommand]
    public async Task Export()
    {
        try
        {
            using var stream = await DatabaseService.GenerateExportStreamAsync();
            var fileName = $"Loadout{DateTime.Now:yyyyMMdd}.db";

            var result = await FileSaver.Default.SaveAsync(fileName, stream, CancellationToken.None);

            if (result.IsSuccessful)
            {
                await NotificationService.ShowSnackbarAsync($"Exported to {result.FilePath}");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", "Failed to export database", "OK");
        }
    }

    [RelayCommand]
    public async Task Import()
    {
        bool isConfirmed = await Shell.Current.DisplayAlert("Confirm Import",
            "This will delete ALL current data and replace it with the imported database. Continue?", "Yes", "Cancel");

        if (!isConfirmed) return;

        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select a database to import (.db)"
            });

            if (result == null) return;

            using var stream = await result.OpenReadAsync();
            await DatabaseService.RestoreDatabaseAsync(stream);

            await Shell.Current.DisplayAlert("Success", "Import complete. The app will now close, please restart the app.", "OK");

            App.Current.Quit();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Import Error", "The file you selected is not a valid backup.", "OK");
        }
    }

    [RelayCommand]
    public void ToggleTheme()
    {
        IsDarkMode = !IsDarkMode;
    }
}