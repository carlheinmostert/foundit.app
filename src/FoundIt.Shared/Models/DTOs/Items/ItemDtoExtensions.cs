using FoundIt.Shared.Helpers;

namespace FoundIt.Shared.Models.DTOs.Items;

public static class ItemDtoExtensions
{
    public static string DisplayDescription(this ItemDto item) =>
        ItemDescriptionResolver.Resolve(
            item.Description,
            item.FamilyMemberName,
            item.ParentCategoryName,
            item.CategoryName);
}
