using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Presentation.Inventory.Tags
{
    public partial class AddTagToGearViewModel : BaseListViewModel<SelectableStorageContent>
    {
        private readonly ITagService tagService;
        private readonly IItemService itemService;
        private readonly IStorageContainerService containerService;

        [ObservableProperty]
        private int tagId;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private int selectedCount;

        [ObservableProperty]
        private BulkObservableCollection<SelectableStorageContent> filteredItems = [];
        private readonly List<SelectableStorageContent> allItems = [];

        protected override BulkObservableCollection<SelectableStorageContent> FilteredItemsTarget
        {
            get => FilteredItems;
            set => FilteredItems = value;
        }

        protected override List<SelectableStorageContent> AllItemsTarget => allItems;

        [ObservableProperty]
        private string pageTitle = string.Empty;

        public AddTagToGearViewModel(
            ITagService tagService,
            IItemService itemService,
            IStorageContainerService containerService,
            ILogger<AddTagToGearViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService,
            IMainThreadDispatcher dispatcher)
            : base(logger, dialogService, navigationService, notificationService, dispatcher)
        {
            this.tagService = tagService ?? throw new ArgumentNullException(nameof(tagService));
            this.itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));

            EmptyStateMessage = "No available gear found.";
        }

        [RelayCommand]
        private async Task LoadAvailableGear()
        {
            await SafeExecuteAsync(async () =>
            {
                var tag = await tagService.GetTagByIdAsync(TagId);
                PageTitle = $"Add {tag.Name} tag";
                var itemsTask = itemService.GetAllItemsAsync();
                var containersTask = containerService.GetContainerListAsync();
                var existingContentTask = tagService.GetContentByTagAsync(TagId);

                await Task.WhenAll(itemsTask, containersTask, existingContentTask);

                var existingIds = (await existingContentTask)
                    .Select(content => (content.Id, content.ContentType))
                    .ToHashSet();

                var availableList = new List<SelectableStorageContent>();

                foreach (var container in await containersTask)
                {
                    if (!existingIds.Contains((container.Id, InventoryContentType.Container)))
                        availableList.Add(new SelectableStorageContent(StorageContentFactory.Create(container)));
                }

                foreach (var item in await itemsTask)
                {
                    if (!existingIds.Contains((item.Id, InventoryContentType.Item)))
                        availableList.Add(new SelectableStorageContent(StorageContentFactory.Create(item)));
                }

                SetData(availableList, x => x.Content.Name, new NaturalStringComparer());

            }, "Failed to load gear list.");
        }

        protected override bool FilterCriterion(SelectableStorageContent item, string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm)) return true;

            var nameMatch = item.Content.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
            var subtitleMatch = item.Content.Subtitle.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
            var tagMatch = item.Content.Tags.Any(t => t.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));

            return nameMatch || subtitleMatch || tagMatch;
        }

        [RelayCommand]
        private void ToggleSelection(SelectableStorageContent item)
        {
            if (item == null) return;

            item.IsSelected = !item.IsSelected;
            SelectedCount = AllItemsTarget.Count(x => x.IsSelected);
        }

        private bool HasSelection() => SelectedCount > 0;

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private async Task Save()
        {
            var selectedItems = AllItemsTarget.Where(x => x.IsSelected).Select(x => x.Content).ToList();
            if (selectedItems.Count == 0) return;

            await SafeExecuteAsync(async () =>
            {
                await tagService.AddTagsToContentBulkAsync(TagId, selectedItems);

                await NotificationService.ShowSnackbarAsync($"Added tag to {selectedItems.Count} items.");
                await NavigationService.GoBackAsync();
            }, "Failed to add tags.");
        }

        [RelayCommand]
        private async Task Cancel() => await NavigationService.GoBackAsync();
    }
}