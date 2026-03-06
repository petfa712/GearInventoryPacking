using System.Collections.ObjectModel;
using System.Windows.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.Components;

public partial class TagEditorView : ContentView
{
    public TagEditorView()
    {
        InitializeComponent();
    }

    // --- Dependency Properties ---

    public static readonly BindableProperty TagsProperty = BindableProperty.Create(
        nameof(Tags), typeof(ObservableCollection<TagDTO>), typeof(TagEditorView), null);

    public static readonly BindableProperty FilteredTagsProperty = BindableProperty.Create(
        nameof(FilteredTags), typeof(ObservableCollection<TagDTO>), typeof(TagEditorView), null);

    public static readonly BindableProperty IsEditingProperty = BindableProperty.Create(
        nameof(IsEditing), typeof(bool), typeof(TagEditorView), false);

    public static readonly BindableProperty SearchTextProperty = BindableProperty.Create(
        nameof(SearchText), typeof(string), typeof(TagEditorView), string.Empty, BindingMode.TwoWay);

    public static readonly BindableProperty ShowSuggestionsProperty = BindableProperty.Create(
        nameof(ShowSuggestions), typeof(bool), typeof(TagEditorView), false);

    private INavigationService? NavigationService => Handler?.MauiContext?.Services.GetService<INavigationService>();


    // --- Commands ---

    public static readonly BindableProperty RemoveTagCommandProperty = BindableProperty.Create(
        nameof(RemoveTagCommand), typeof(ICommand), typeof(TagEditorView));

    public static readonly BindableProperty AddTagCommandProperty = BindableProperty.Create(
        nameof(AddTagCommand), typeof(ICommand), typeof(TagEditorView));

    public static readonly BindableProperty SelectSuggestionCommandProperty = BindableProperty.Create(
        nameof(SelectSuggestionCommand), typeof(ICommand), typeof(TagEditorView));

    // --- Accessors ---

    public ObservableCollection<TagDTO> Tags
    {
        get => (ObservableCollection<TagDTO>)GetValue(TagsProperty);
        set => SetValue(TagsProperty, value);
    }

    public ObservableCollection<TagDTO> FilteredTags
    {
        get => (ObservableCollection<TagDTO>)GetValue(FilteredTagsProperty);
        set => SetValue(FilteredTagsProperty, value);
    }

    public bool IsEditing
    {
        get => (bool)GetValue(IsEditingProperty);
        set => SetValue(IsEditingProperty, value);
    }

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public ICommand RemoveTagCommand
    {
        get => (ICommand)GetValue(RemoveTagCommandProperty);
        set => SetValue(RemoveTagCommandProperty, value);
    }

    public ICommand AddTagCommand
    {
        get => (ICommand)GetValue(AddTagCommandProperty);
        set => SetValue(AddTagCommandProperty, value);
    }

    public ICommand SelectSuggestionCommand
    {
        get => (ICommand)GetValue(SelectSuggestionCommandProperty);
        set => SetValue(SelectSuggestionCommandProperty, value);
    }

    public bool ShowSuggestions
    {
        get => (bool)GetValue(ShowSuggestionsProperty);
        set => SetValue(ShowSuggestionsProperty, value);
    }

    public ICommand GoToTagCommand => new Command(async (object? obj) =>
    {
        if (!IsEditing && NavigationService is not null && obj is TagDTO tag) await NavigationService.GoToTagContentAsync(tag.Id);
    });
}