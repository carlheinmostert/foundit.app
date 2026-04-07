FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FoundIt.Shared/FoundIt.Shared.csproj FoundIt.Shared/
COPY FoundIt.Api/FoundIt.Api.csproj FoundIt.Api/
COPY FoundIt.Finder/FoundIt.Finder.csproj FoundIt.Finder/
RUN dotnet restore FoundIt.Finder/FoundIt.Finder.csproj

COPY FoundIt.Shared/ FoundIt.Shared/
COPY FoundIt.Api/ FoundIt.Api/
COPY FoundIt.Finder/ FoundIt.Finder/
RUN dotnet publish FoundIt.Finder/FoundIt.Finder.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN rm -f /app/appsettings.Development.json
EXPOSE 5269
ENV ASPNETCORE_URLS=http://+:5269
ENTRYPOINT ["dotnet", "FoundIt.Finder.dll"]
