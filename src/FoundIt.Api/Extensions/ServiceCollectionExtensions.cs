using System.Net.Http.Headers;
using FoundIt.Api.Options;
using FoundIt.Api.Services;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.Extensions.Options;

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
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IPrintCreditService, PrintCreditService>();
        services.AddScoped<IPrePrintBatchService, PrePrintBatchService>();
        services.AddScoped<IScanEventService, ScanEventService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<PrintAssetService>();

        // PayFast
        services.Configure<PayFastOptions>(configuration.GetSection(PayFastOptions.SectionName));
        services.AddScoped<IPayFastService, PayFastService>();
        services.AddScoped<IInvoiceService, InvoiceService>();

        // Hangfire — durable background job processing
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(connectionString)));
        services.AddHangfireServer(options => options.WorkerCount = 2);

        // WhatsApp Cloud API
        services.Configure<WhatsAppOptions>(configuration.GetSection(WhatsAppOptions.SectionName));
        services.AddHttpClient("WhatsApp", (sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<WhatsAppOptions>>().Value;
            client.BaseAddress = new Uri($"{opts.BaseUrl}/{opts.ApiVersion}/{opts.PhoneNumberId}/");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opts.AccessToken);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });
        services.AddScoped<IWhatsAppService, WhatsAppService>();

        // Anthropic Claude assistant
        services.AddHttpClient<IClaudeClient, ClaudeClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
        });

        return services;
    }
}
