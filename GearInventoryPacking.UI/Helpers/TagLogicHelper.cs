using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.UI.Helpers
{
    public partial class TagLogicHelper : ObservableObject
    {
        private List<TagDTO> originalSnapshot = new();
        private List<TagDTO> allGlobalTags = new();

        [ObservableProperty]
        private ObservableCollection<TagDTO> tags = new();

        [ObservableProperty]
        private ObservableCollection<TagDTO> filteredTags = new();

        [ObservableProperty]
        private string searchText = string.Empty;

        public bool ShowSuggestions => FilteredTags.Count > 0;

        // --- Initialization & Lifecycle ---

        public void Initialize(IEnumerable<TagDTO> currentTags, IEnumerable<TagDTO> globalTags)
        {
            Tags = new ObservableCollection<TagDTO>(currentTags);
            allGlobalTags = globalTags.ToList();

            SearchText = string.Empty;
            FilteredTags.Clear();
        }

        public void CreateSnapshot()
        {
            originalSnapshot = Tags.ToList();
        }

        public void UndoChanges()
        {
            Tags = new ObservableCollection<TagDTO>(originalSnapshot);
            SearchText = string.Empty;
            FilteredTags.Clear();
        }

        // --- Logic ---

        partial void OnSearchTextChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                FilteredTags.Clear();
                OnPropertyChanged(nameof(ShowSuggestions));
                return;
            }

            var matches = allGlobalTags
                .Where(t => t.Name.Contains(value, StringComparison.OrdinalIgnoreCase))
                .Where(t => !Tags.Any(existing => existing.Id == t.Id))
                .Take(5);

            FilteredTags = new ObservableCollection<TagDTO>(matches);
            OnPropertyChanged(nameof(ShowSuggestions));
        }

        [RelayCommand]
        private void RemoveTag(TagDTO tag)
        {
            if (Tags.Contains(tag)) Tags.Remove(tag);
        }

        [RelayCommand]
        private void AddTag(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var cleanName = name.Trim();

            if (Tags.Any(t => t.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
            {
                SearchText = string.Empty;
                return;
            }

            var existingGlobal = allGlobalTags.FirstOrDefault(t => t.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

            // Random color generator could go here
            Tags.Add(existingGlobal ?? new TagDTO { Name = cleanName, ColorHex = "#9C27B0" });

            SearchText = string.Empty;
            FilteredTags.Clear();
            OnPropertyChanged(nameof(ShowSuggestions));
        }

        [RelayCommand]
        private void SelectSuggestion(TagDTO tag)
        {
            if (!Tags.Contains(tag)) Tags.Add(tag);
            SearchText = string.Empty;
            FilteredTags.Clear();
            OnPropertyChanged(nameof(ShowSuggestions));
        }
    }
}