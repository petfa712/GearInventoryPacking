using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class TagService(IInventoryRepository repository, ILogger<TagService> logger) : ITagService
    {
        private readonly IInventoryRepository repository = repository;
        private readonly ILogger<TagService> logger = logger;

        public async Task AddTagsToContentBulkAsync(int tagId, List<StorageContentDTO> content)
        {
                var containerIds = content
                .Where(content => content.ContentType == InventoryContentType.Container)
                .Select(content => content.Id)
                .ToList();

                var itemIds = content
                    .Where(content => content.ContentType == InventoryContentType.Item)
                    .Select(content => content.Id)
                    .ToList();

                await repository.AddTagsBulkAsync(tagId, itemIds, containerIds);
        }

        public async Task<TagDTO> GetTagByIdAsync(int id)
        {
            try
            {
                var result = await repository.GetTagByIdAsync(id);
                return TagFactory.Create(result);
            }
            catch (KeyNotFoundException ex)
            {
                logger.LogError(ex.Message);
                throw;
            }
        }

        public async Task<List<StorageContentDTO>> GetContentByTagAsync(int tagId)
        {
                List<StorageContentDTO> content = [];
                var containersTask = repository.GetContainersByTagAsync(tagId);
                var itemTask = repository.GetItemsByTagAsync(tagId);

                await Task.WhenAll(containersTask, itemTask);

                content.AddRange((await containersTask)
                    .Select(container => StorageContentFactory
                    .Create(container)));

                content.AddRange((await itemTask)
                    .Select(item => StorageContentFactory
                    .Create(item)));

                return content;
        }

        public async Task RemoveTagFromContentAsync(int tagId, int contentId, InventoryContentType contentType)
        {
            int affectedRows;
            if (contentType.Equals(InventoryContentType.Container))
            {
                affectedRows = await repository.RemoveContainerTagAsync(tagId, contentId);
            }
            else if (contentType.Equals(InventoryContentType.Item))
            {
                affectedRows = await repository.RemoveItemTagAsync(tagId, contentId);
            }
            else
            {
                var contentTypeString = contentType.GetDescription() ?? string.Empty;
                logger.LogError("Could not remove tag from unssuported content type: {contentType}", contentTypeString);
                throw new ArgumentException($"Unsupported content type: {contentTypeString}");
            }

            if (affectedRows == 0)
            {
                var contentTypeString = contentType.GetDescription() ?? string.Empty;
                logger.LogWarning("Could not remove tag with Id: {tagId} from {contentType} with Id: {contentId}. Row not found.", tagId, contentTypeString, contentId);
                throw new Exception("Tag could not be removed.");
            }

            return;
        }
    }
}
