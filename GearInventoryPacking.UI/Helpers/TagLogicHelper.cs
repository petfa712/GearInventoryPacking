using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Application.DTOFactories;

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

        public bool HasChanges
        {
            get
            {
                if (originalSnapshot == null) return false;
                if (Tags.Count != originalSnapshot.Count) return true;

                var currentIds = Tags.Select(t => t.Id).ToHashSet();
                var originalIds = originalSnapshot.Select(t => t.Id).ToHashSet();

                if (currentIds.Contains(0) || originalIds.Contains(0))
                {
                    var currentNames = Tags.Select(t => t.Name).ToHashSet();
                    var originalNames = originalSnapshot.Select(t => t.Name).ToHashSet();
                    return !currentNames.SetEquals(originalNames);
                }

                return !currentIds.SetEquals(originalIds);
            }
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

            FilteredTags.Clear();
            foreach (var match in matches)
            {
                FilteredTags.Add(match);
            }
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

            Tags.Add(existingGlobal ?? TagFactory.GenerateNew(cleanName, TagColorGenerator.Generate(cleanName)));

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