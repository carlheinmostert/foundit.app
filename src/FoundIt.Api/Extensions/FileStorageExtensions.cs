using FoundIt.Api.Services;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace FoundIt.Api.Extensions;

public static class FileStorageExtensions
{
    public static IServiceCollection AddFileStorage(this IServiceCollection services)
    {
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddTransient<IImageProcessingService, ImageProcessingService>();
        services.AddScoped<IPhotoService, PhotoService>();

        return services;
    }

    public static WebApplication UseFileStorage(this WebApplication app)
    {
        var configuration = app.Services.GetRequiredService<IConfiguration>();
        var environment = app.Services.GetRequiredService<IWebHostEnvironment>();

        var configuredPath = configuration["FileStorage:BasePath"] ?? "uploads";
        var baseUrl = configuration["FileStorage:BaseUrl"] ?? "/uploads";

        var absolutePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);

        // Ensure the uploads directory exists
        Directory.CreateDirectory(absolutePath);

        var contentTypeProvider = new FileExtensionContentTypeProvider();
        contentTypeProvider.Mappings[".webp"] = "image/webp";

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(absolutePath),
            RequestPath = baseUrl,
            ContentTypeProvider = contentTypeProvider,
        });

        return app;
    }
}
