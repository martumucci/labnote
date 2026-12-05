# Build context: the backend/ folder. Only the shared projects and this API's own are copied in.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so packages are restored again only when a dependency changes.
COPY src/Shared/Labnote.Api.Common/Labnote.Api.Common.csproj src/Shared/Labnote.Api.Common/
COPY src/Shared/Labnote.Jwt/Labnote.Jwt.csproj src/Shared/Labnote.Jwt/
COPY src/Shared/Labnote.SharedKernel/Labnote.SharedKernel.csproj src/Shared/Labnote.SharedKernel/
COPY src/Auth/Labnote.Auth.Api/Labnote.Auth.Api.csproj src/Auth/Labnote.Auth.Api/
COPY src/Auth/Labnote.Auth.Application/Labnote.Auth.Application.csproj src/Auth/Labnote.Auth.Application/
COPY src/Auth/Labnote.Auth.Domain/Labnote.Auth.Domain.csproj src/Auth/Labnote.Auth.Domain/
COPY src/Auth/Labnote.Auth.Infrastructure/Labnote.Auth.Infrastructure.csproj src/Auth/Labnote.Auth.Infrastructure/
RUN dotnet restore src/Auth/Labnote.Auth.Api/Labnote.Auth.Api.csproj

COPY src/Shared/ src/Shared/
COPY src/Auth/ src/Auth/
RUN dotnet publish src/Auth/Labnote.Auth.Api/Labnote.Auth.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
# curl is here only for the container health check.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .

# The image's unprivileged user. The API listens on 8080, the image's default.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Labnote.Auth.Api.dll"]
