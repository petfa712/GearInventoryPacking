using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface ITagService
    {
        Task AddTagsToContentBulkAsync(int tagId, List<StorageContentDTO> content);
        Task<List<StorageContentDTO>> GetContentByTagAsync(int tagId);
        Task<TagDTO> GetTagByIdAsync(int id);
        Task RemoveTagFromContentAsync(int tagId, int contentId, InventoryContentType contentType);
    }
}