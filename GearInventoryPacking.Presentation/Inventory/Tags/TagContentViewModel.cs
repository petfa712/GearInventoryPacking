using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using GearInventoryPacking.Presentation.Extensions;

namespace GearInventoryPacking.Presentation.Inventory.Tags
{
    public partial class TagContentViewModel(
        ITagService tagService,
        ILogger<TagContentViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher) : AppViewModel(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        private readonly ITagService tagService = tagService;
        private CancellationTokenSource? filterCts;


        [ObservableProperty] private int tagId;
        [ObservableProperty] private string tagName = "Tag";
        [ObservableProperty] private string searchText = string.Empty;

        public BulkObservableCollection<StorageContentGroup> GroupedContent { get; set; } = [];

        private List<StorageContentDTO> allContent = [];

        public override async Task OnAppearingAsync()
        {
            await LoadTagContent();
        }

        [RelayCommand]
        private async Task LoadTagContent()
        {
            await SafeExecuteAsync(async () =>
            {
                var tag = await tagService.GetTagByIdAsync(TagId);
                if (tag == null) return;
                TagName = tag.Name;

                var content = await tagService.GetContentByTagAsync(TagId);

                allContent = content;

                ApplyFilterAndGroup();
            }, "Could not load tags");
        }

        private void ApplyFilterAndGroup()
        {
            var term = SearchText?.Trim().ToLower() ?? string.Empty;

            var matches = allContent
                .Where(c => string.IsNullOrWhiteSpace(term) ||
                            c.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var sorted = matches.OrderBy(c => c.Name, new NaturalStringComparer());
            var containers = new List<StorageContentDTO>();
            var items = new List<StorageContentDTO>();

            foreach (var c in sorted)
            {
                if (c.ContentType == InventoryContentType.Container) containers.Add(c);
                else items.Add(c);
            }

            var targetGroups = new List<StorageContentGroup>();

            if (containers.Count > 0)
                targetGroups.Add(new StorageContentGroup("Containers", containers));

            if (items.Count > 0)
                targetGroups.Add(new StorageContentGroup("Items", items));

            Dispatcher.Post(() =>
            {
                GroupedContent.SyncGroupsWithBulkItems<StorageContentGroup, StorageContentDTO, string>(targetGroups, group => group.Name);
            });
        }

        [RelayCommand]
        private async Task AddGearToTag()
        {
            await NavigationService.GoToAddTagToContentAsync(TagId);
        }

        [RelayCommand]
        private async Task RemoveTag(StorageContentDTO content)
        {
            bool confirm = await DialogService.ConfirmAsync(
                "Remove Tag",
                $"Remove tag '{TagName}' from '{content.Name}'?",
                "Remove", "Cancel");

            if (!confirm) return;

            await SafeExecuteAsync(async () =>
            {
                await tagService.RemoveTagFromContentAsync(TagId, content.Id, content.ContentType);

                allContent.Remove(content);
                ApplyFilterAndGroup();

                await NotificationService.ShowSnackbarAsync("Tag removed.");
            }, $"Could not remove tag: {TagName}", $"Error when trying to remove tag: {TagName} with ID: {TagId}.");
        }

        [RelayCommand]
        private async Task GoToDetail(StorageContentDTO content)
        {
            if (content.ContentType == InventoryContentType.Container)
                await NavigationService.GoToViewContainerAsync(content.Id);
            else if (content.ContentType.Equals(InventoryContentType.Item))
                await NavigationService.GoToViewItemAsync(content.Id);
        }

        [RelayCommand]
        private async Task MoveContent(StorageContentDTO content)
        {
            if (content.ContentType.Equals(InventoryContentType.Container))
                await NavigationService.GoToMoveContainerAsync(content.Id);
            else if (content.ContentType.Equals(InventoryContentType.Item))
                await NavigationService.GoToMoveItemAsync(content.Id);
        }

        partial void OnSearchTextChanged(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                filterCts?.Cancel();
                ApplyFilterAndGroup();
                return;
            }

            filterCts?.Cancel();
            filterCts = new CancellationTokenSource();
            var token = filterCts.Token;

            Task.Delay(300, token).ContinueWith(_ =>
            {
                if (!token.IsCancellationRequested)
                    ApplyFilterAndGroup();
            }, token, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
        }
    }
}
