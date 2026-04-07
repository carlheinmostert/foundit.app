FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FoundIt.Shared/FoundIt.Shared.csproj FoundIt.Shared/
COPY FoundIt.Web/FoundIt.Web.csproj FoundIt.Web/
RUN dotnet restore FoundIt.Web/FoundIt.Web.csproj

COPY FoundIt.Shared/ FoundIt.Shared/
COPY FoundIt.Web/ FoundIt.Web/
RUN dotnet publish FoundIt.Web/FoundIt.Web.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN rm -f /app/appsettings.Development.json
EXPOSE 5022
ENV ASPNETCORE_URLS=http://+:5022
ENTRYPOINT ["dotnet", "FoundIt.Web.dll"]
