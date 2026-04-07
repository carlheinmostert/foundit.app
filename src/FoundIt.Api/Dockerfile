FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FoundIt.Shared/FoundIt.Shared.csproj FoundIt.Shared/
COPY FoundIt.Api/FoundIt.Api.csproj FoundIt.Api/
RUN dotnet restore FoundIt.Api/FoundIt.Api.csproj

COPY FoundIt.Shared/ FoundIt.Shared/
COPY FoundIt.Api/ FoundIt.Api/
RUN dotnet publish FoundIt.Api/FoundIt.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN rm -f /app/appsettings.Development.json
EXPOSE 5100
ENV ASPNETCORE_URLS=http://+:5100
ENTRYPOINT ["dotnet", "FoundIt.Api.dll"]
