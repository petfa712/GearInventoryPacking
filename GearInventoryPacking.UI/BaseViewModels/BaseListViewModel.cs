using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using GearInventoryPacking.UI.Extensions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class BaseListViewModel<T> : AppViewModel
    {
        protected abstract ObservableCollection<T> FilteredItemsTarget { get; set; }
        protected abstract List<T> AllItemsTarget { get;  }

        [ObservableProperty]
        private string emptyStateMessage = string.Empty;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        private bool isBusy;
        [ObservableProperty]
        private bool isListEmpty;
        [ObservableProperty]
        private string searchText = string.Empty;


        protected BaseListViewModel(ILogger logger, IDialogService dialogService,
            INavigationService navigationService, INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService) { }

        /// <summary>
        /// Defines the logic for matching an item against the search text.
        /// Example: return item.Name.Contains(term, StringComparison.OrdinalIgnoreCase);
        /// </summary>
        protected abstract bool FilterCriterion(T item, string normalizedSearchTerm);

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilter();
        }

        protected void ApplyFilter()
        {
            var term = SearchText?.Trim().ToLower() ?? string.Empty;

            if (string.IsNullOrEmpty(term))
            {
                if (FilteredItemsTarget.Count == AllItemsTarget.Count)
                    return;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    FilteredItemsTarget = new ObservableCollection<T>(AllItemsTarget);
                });
                return;
            }

            var matches = AllItemsTarget
                .Where(item => FilterCriterion(item, term))
                .ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                FilteredItemsTarget.SyncExact(matches);
                IsListEmpty = FilteredItemsTarget.Count == 0;
            });
        }

        /// <summary>
        /// Helper to populate the master list and refresh the UI.
        /// Call this at the end of your LoadDataAsync method.
        /// </summary>
        /// <param name="items">The fresh list from the database.</param>
        /// <param name="sortSelector">Optional: How to sort the list (e.g., x => x.Name).</param>
        protected void SetData<TKey>(IEnumerable<T> items, Func<T, TKey>? sortSelector = null)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                AllItemsTarget.Clear();

                var source = sortSelector != null
                    ? items.OrderBy(sortSelector)
                    : items;

                AllItemsTarget.AddRange(source);

                ApplyFilter();
            });
        }
    }
}