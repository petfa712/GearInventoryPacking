using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Components
{
    // A type-ahead "filter by tag": typing suggests matching tags alphabetically, and
    // picking one makes it the active filter until it's cleared.
    public partial class TagFilterViewModel : ObservableObject
    {
        private List<TagDTO> allTags = [];
        private Action onSelectedTagChanged = () => { };

        [ObservableProperty]
        private string searchText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelectedTag))]
        private TagDTO? selectedTag;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowSuggestions))]
        private List<TagDTO> suggestions = [];

        public bool HasSelectedTag => SelectedTag != null;
        public bool ShowSuggestions => Suggestions.Count > 0;

        public void Initialize(IEnumerable<TagDTO> tags, Action onSelectedTagChanged)
        {
            allTags = [.. TagSearch.Alphabetically(tags)];
            this.onSelectedTagChanged = onSelectedTagChanged;
        }

        partial void OnSearchTextChanged(string value)
        {
            Suggestions = string.IsNullOrWhiteSpace(value) ? [] : [.. TagSearch.Matching(allTags, value)];
        }

        partial void OnSelectedTagChanged(TagDTO? value) => onSelectedTagChanged();

        [RelayCommand]
        private void Select(TagDTO tag)
        {
            SelectedTag = tag;
            SearchText = string.Empty;
        }

        [RelayCommand]
        public void Clear()
        {
            SelectedTag = null;
            SearchText = string.Empty;
        }
    }
}
