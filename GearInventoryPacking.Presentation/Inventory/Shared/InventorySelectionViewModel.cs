using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Presentation.Inventory.Shared
{
    public partial class InventorySelectionViewModel : BaseListViewModel<StorageContentDTO>
    {
        private readonly IInventoryMovementService movementService;
        private readonly ISharedInventoryService inventoryService;

        private int targetId;
        private InventoryContentType targetType;

        [ObservableProperty]
        private BulkObservableCollection<StorageContentDTO> filteredItems = [];
        private readonly List<StorageContentDTO> allItems = [];

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmMoveCommand))]
        private ObservableCollection<object> selectedContent = [];

        protected override BulkObservableCollection<StorageContentDTO> FilteredItemsTarget
        {
            get => FilteredItems;
            set => FilteredItems = value;
        }

        protected override List<StorageContentDTO> AllItemsTarget => allItems;

        public InventorySelectionViewModel(
            IInventoryMovementService inventoryMovementService,
            ISharedInventoryService inventoryService,
            ILogger<InventorySelectionViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService,
            IMainThreadDispatcher dispatcher)
            : base(logger, dialogService, navigationService, notificationService, dispatcher)
        {
            this.movementService = inventoryMovementService ?? throw new ArgumentNullException(nameof(inventoryMovementService));
            this.inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));

            EmptyStateMessage = "No content found to move.";
            SelectedContent.CollectionChanged += (s, e) => ConfirmMoveCommand.NotifyCanExecuteChanged();
        }

        // Called by the page's IQueryAttributable implementation.
        public void SetMoveTarget(int id, InventoryContentType type)
        {
            targetId = id;
            targetType = type;
        }

        public override async Task OnAppearingAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                var availableContent = await inventoryService.GetAllStorageContent(targetId, targetType);

                SetData(
                    availableContent,
                    dto => dto.Name,
                    new NaturalStringComparer()
                );

            }, "Failed to load available content.");
        }

        protected override bool FilterCriterion(StorageContentDTO item, string searchTerm)
        {
            var nameMatch = item.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);

            var subtitleMatch = item.Subtitle.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);

            var tagMatch = item.Tags.Any(t => t.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));

            return nameMatch || subtitleMatch || tagMatch;                
        }

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private async Task ConfirmMoveAsync()
        {
            if (SelectedContent.Count == 0) return;

            var targetTypeString = targetType.GetDescription().ToLower();

            bool confirm = await DialogService.ConfirmAsync(
            "Confirm Move",
            $"Move {SelectedContent.Count} items and their content to this {targetTypeString}?");

            if(confirm)
            {
                await SafeExecuteAsync(async () =>
                {
                    var itemsToMove = SelectedContent.Cast<StorageContentDTO>().ToList();

                    int? newParentId = null;
                    int? newLocationId = null;

                    if (targetType == InventoryContentType.Container)
                    {
                        newParentId = targetId;
                        newLocationId = null;
                    }
                    else
                    {
                        newParentId = null;
                        newLocationId = targetId;
                    }

                    await movementService.MoveContentInBulkAsync(itemsToMove, newParentId, newLocationId);

                    await NotificationService.ShowSnackbarAsync($"Moved {itemsToMove.Count} items.");

                    await NavigationService.GoBackAsync();

                }, "Failed to move items.");
            }
        }


        private bool HasSelection() => SelectedContent != null && SelectedContent.Count > 0;

        [RelayCommand]
        private async Task Cancel() => await NavigationService.GoBackAsync();
    }
}