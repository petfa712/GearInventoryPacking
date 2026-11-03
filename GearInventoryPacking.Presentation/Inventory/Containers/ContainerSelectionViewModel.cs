using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Presentation.Inventory.Containers
{
    public partial class ContainerSelectionViewModel : BaseListViewModel<StorageContainer>
    {
        private readonly List<StorageContainer> allContainers = [];
        protected override List<StorageContainer> AllItemsTarget => allContainers;

        private readonly IStorageContainerService containerService;
        private int? excludedId;

        [ObservableProperty]
        private BulkObservableCollection<StorageContainer> filteredContainers = [];

        protected override BulkObservableCollection<StorageContainer> FilteredItemsTarget
        {
            get => FilteredContainers;
            set => FilteredContainers = value;
        }


        [ObservableProperty]
        private bool isSelectingDefaultLocation = false;

        public ContainerSelectionViewModel(
            IStorageContainerService containerService,
            ILogger<ContainerSelectionViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService,
            IMainThreadDispatcher dispatcher)
            : base(logger, dialogService, navigationService, notificationService, dispatcher)
        {
            this.containerService = containerService;
            EmptyStateMessage = "No containers found matching your search.";
        }

        // Called by the page's IQueryAttributable implementation.
        public void SetSelectionContext(int? excludedContainerId, bool isSelectingDefaultLocation)
        {
            excludedId = excludedContainerId;
            IsSelectingDefaultLocation = isSelectingDefaultLocation;
        }

        protected override bool FilterCriterion(StorageContainer container, string normalizedSearchTerm)
        {
            if (string.IsNullOrWhiteSpace(normalizedSearchTerm)) return true;

            bool nameMatch = container.Name.Contains(normalizedSearchTerm, StringComparison.OrdinalIgnoreCase);

            bool descriptionMatch = container.Description != null && container.Description.Contains(normalizedSearchTerm, StringComparison.OrdinalIgnoreCase);

            bool tagMatch = container.ContainerTags != null &&
                            container.ContainerTags.Any(ct => ct.Tag.Name.Contains(normalizedSearchTerm, StringComparison.OrdinalIgnoreCase));

            return nameMatch || descriptionMatch || tagMatch;
        }

        public override async Task OnAppearingAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                var containers = await containerService.GetContainerListAsync();

                var filteredList = containers;

                if (excludedId.HasValue && excludedId.Value > 0)
                {
                    var subject = containers.FirstOrDefault(c => c.Id == excludedId.Value);
                    string pathPrefix = subject?.CurrentPath ?? string.Empty;

                    filteredList = containers.Where(c =>
                        c.Id != excludedId.Value &&
                        (string.IsNullOrEmpty(pathPrefix) || !c.CurrentPath.StartsWith(pathPrefix)))
                        .ToList();
                }

                SetData(filteredList, container => container.Name, new NaturalStringComparer());
            }, "Failed to load container selection");
        }

        [RelayCommand]
        private async Task SelectContainer(StorageContainer container)
        {
            if (container == null) return;

            await NavigationService.GoBackWithSelectedContainerAsync(container.Id);
        }

        [RelayCommand]
        private async Task Cancel()
        {
            await NavigationService.GoBackAsync();
        }
    }
}