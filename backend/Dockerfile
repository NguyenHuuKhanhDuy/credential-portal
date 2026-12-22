# Build context: the backend/ folder.   docker build -t portal-api backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Portal.sln ./
COPY BuildingBlocks/BuildingBlocks.csproj BuildingBlocks/
COPY Portal.Domain/Portal.Domain.csproj Portal.Domain/
COPY Portal.Application/Portal.Application.csproj Portal.Application/
COPY Portal.Infrastructure/Portal.Infrastructure.csproj Portal.Infrastructure/
COPY Portal.Api/Portal.Api.csproj Portal.Api/
RUN dotnet restore Portal.Api/Portal.Api.csproj
COPY BuildingBlocks BuildingBlocks
COPY Portal.Domain Portal.Domain
COPY Portal.Application Portal.Application
COPY Portal.Infrastructure Portal.Infrastructure
COPY Portal.Api Portal.Api
RUN dotnet publish Portal.Api/Portal.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
# Writable by the app user: the local storage provider keeps uploads here (mount a volume to keep them).
RUN mkdir -p /app/App_Data/files && chown -R $APP_UID /app/App_Data
# Secrets (Jwt__Key, ConnectionStrings__Default, Seed__AdminPassword) are NEVER baked into the image: pass them at run time.
ENV ASPNETCORE_URLS=http://+:8080 \
    Proxy__TrustForwardedHeaders=true \
    DOTNET_gcServer=0
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Portal.Api.dll"]
