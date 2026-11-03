using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using GearInventoryPacking.Presentation.Extensions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;

namespace GearInventoryPacking.Presentation.BaseViewModels
{
    public abstract partial class BaseListViewModel<T>(ILogger logger, IDialogService dialogService,
        INavigationService navigationService, INotificationService notificationService, IMainThreadDispatcher dispatcher)
        : AppViewModel(logger, dialogService, navigationService, notificationService, dispatcher)
    {

        private CancellationTokenSource? filterCts;
        protected abstract BulkObservableCollection<T> FilteredItemsTarget { get; set; }
        protected abstract List<T> AllItemsTarget { get;  }

        [ObservableProperty]
        private string emptyStateMessage = string.Empty;
        [ObservableProperty]
        private bool isListEmpty;
        [ObservableProperty]
        private string searchText = string.Empty;

        /// <summary>
        /// Defines the logic for matching an item against the search text.
        /// Example: return item.Name.Contains(term, StringComparison.OrdinalIgnoreCase);
        /// </summary>
        protected abstract bool FilterCriterion(T item, string normalizedSearchTerm);

        partial void OnSearchTextChanged(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                filterCts?.Cancel();
                ApplyFilter();
                return;
            }

            filterCts?.Cancel();
            filterCts = new CancellationTokenSource();
            var token = filterCts.Token;

            Task.Delay(300, token).ContinueWith(_ =>
            {
                if (!token.IsCancellationRequested)
                    ApplyFilter();
            }, token, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
        }

        protected void ApplyFilter()
        {
            var term = SearchText?.Trim().ToLower() ?? string.Empty;

            if (string.IsNullOrEmpty(term))
            {
                Dispatcher.Post(() =>
                {
                    FilteredItemsTarget.ReplaceAll(AllItemsTarget);
                    IsListEmpty = FilteredItemsTarget.Count == 0;
                });
                return;
            }

            var matches = AllItemsTarget
                .Where(item => FilterCriterion(item, term))
                .ToList();

            Dispatcher.Post(() =>
            {
                FilteredItemsTarget.ReplaceAll(matches);
                IsListEmpty = FilteredItemsTarget.Count == 0;
            });
        }

        protected void SetData(IEnumerable<T> items)
        {
            UpdateDataInternal(items);
        }

        protected void SetData<TKey>(IEnumerable<T> items, Func<T, TKey> keySelector)
        {
            var sorted = items.OrderBy(keySelector);
            UpdateDataInternal(sorted);
        }
        protected void SetData<TKey>(IEnumerable<T> items, Func<T, TKey> keySelector, IComparer<TKey> comparer)
        {
            var sorted = items.OrderBy(keySelector, comparer);
            UpdateDataInternal(sorted);
        }
        private void UpdateDataInternal(IEnumerable<T> sortedItems)
        {
            Dispatcher.Post(() =>
            {
                AllItemsTarget.Clear();
                AllItemsTarget.AddRange(sortedItems);
                ApplyFilter();
            });
        }

    }
}