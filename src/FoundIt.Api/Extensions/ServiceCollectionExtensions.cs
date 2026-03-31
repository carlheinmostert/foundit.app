using FoundIt.Api.Services;

namespace FoundIt.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFoundItServices(this IServiceCollection services)
    {
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IFamilyMemberService, FamilyMemberService>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddTransient<IImageProcessingService, ImageProcessingService>();
        services.AddScoped<IPhotoService, PhotoService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IScanEventService, ScanEventService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<PrintAssetService>();
        services.AddSingleton<INotificationQueue, NotificationQueue>();
        services.AddHostedService<NotificationBackgroundService>();

        return services;
    }
}
