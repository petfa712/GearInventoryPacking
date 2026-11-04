using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class SearchHeaderView : ContentView
{
    public static readonly BindableProperty TitleProperty =
		BindableProperty.Create(nameof(Title), typeof(string), typeof(SearchHeaderView));

	public static readonly BindableProperty PlaceholderProperty =
		BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(SearchHeaderView));

    public static readonly BindableProperty SettingsCommandProperty =
        BindableProperty.Create(nameof(SettingsCommand), typeof(ICommand), typeof(SearchHeaderView), null);

    public static readonly BindableProperty IsSearchVisibleProperty =
        BindableProperty.Create(nameof(IsSearchVisible), typeof(bool), typeof(SearchHeaderView), true);


    public static readonly BindableProperty SearchTextProperty =
    BindableProperty.Create(
        nameof(SearchText),
        typeof(string),
        typeof(SearchHeaderView),
        string.Empty,
        BindingMode.TwoWay);

    public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public string Placeholder
	{
        get => (string)GetValue(PlaceholderProperty);
		set => SetValue(PlaceholderProperty, value);
	}

	public string SearchText
	{
		get => (string)GetValue(SearchTextProperty);
		set => SetValue(SearchTextProperty, value);
	}

	public bool IsSearchVisible
	{
		get => (bool)GetValue(IsSearchVisibleProperty);
		set => SetValue(IsSearchVisibleProperty, value);
	}

    public SearchHeaderView()
	{
		InitializeComponent();
	}

    public ICommand SettingsCommand
    {
        get => (ICommand)GetValue(SettingsCommandProperty);
        set => SetValue(SettingsCommandProperty, value);
    }
}