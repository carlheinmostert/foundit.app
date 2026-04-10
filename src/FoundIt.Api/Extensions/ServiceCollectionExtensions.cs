using FoundIt.Api.Options;
using FoundIt.Api.Services;

namespace FoundIt.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFoundItServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IFamilyMemberService, FamilyMemberService>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddTransient<IImageProcessingService, ImageProcessingService>();
        services.AddScoped<IPhotoService, PhotoService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IPrintCreditService, PrintCreditService>();
        services.AddScoped<IPrePrintBatchService, PrePrintBatchService>();
        services.AddScoped<IScanEventService, ScanEventService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<PrintAssetService>();
        services.AddSingleton<INotificationQueue, NotificationQueue>();
        services.AddHostedService<NotificationBackgroundService>();

        // PayFast
        services.Configure<PayFastOptions>(configuration.GetSection(PayFastOptions.SectionName));
        services.AddScoped<IPayFastService, PayFastService>();
        services.AddScoped<IInvoiceService, InvoiceService>();

        return services;
    }
}
