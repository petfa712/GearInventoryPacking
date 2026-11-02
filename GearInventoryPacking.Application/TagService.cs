using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class TagService(IUnitOfWorkFactory unitOfWorkFactory, ILogger<TagService> logger) : ITagService
    {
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

            await using var unitOfWork = unitOfWorkFactory.Create();
            await unitOfWork.Repository.AddTagsBulkAsync(tagId, itemIds, containerIds);
            await unitOfWork.SaveChangesAsync();
        }

        public async Task<TagDTO> GetTagByIdAsync(int id)
        {
            try
            {
                await using var unitOfWork = unitOfWorkFactory.Create();
                var result = await unitOfWork.Repository.GetTagByIdAsync(id);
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
            await using var unitOfWork = unitOfWorkFactory.Create();

            List<StorageContentDTO> content = [];
            var containers = await unitOfWork.Repository.GetContainersByTagAsync(tagId);
            var items = await unitOfWork.Repository.GetItemsByTagAsync(tagId);

            content.AddRange(containers.Select(container => StorageContentFactory.Create(container)));
            content.AddRange(items.Select(item => StorageContentFactory.Create(item)));

            return content;
        }

        public async Task RemoveTagFromContentAsync(int tagId, int contentId, InventoryContentType contentType)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            int affectedRows;
            if (contentType.Equals(InventoryContentType.Container))
            {
                affectedRows = await unitOfWork.Repository.RemoveContainerTagAsync(tagId, contentId);
            }
            else if (contentType.Equals(InventoryContentType.Item))
            {
                affectedRows = await unitOfWork.Repository.RemoveItemTagAsync(tagId, contentId);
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
        }
    }
}
