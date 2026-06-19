# Stage 1: Base runtime image — ASP.NET Core 10.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
# .NET 8+ container images default to port 8080; pin to 80 to preserve the
# historical EXPOSE 80/443 contract used by the deployment.
ENV ASPNETCORE_HTTP_PORTS=80
EXPOSE 80
EXPOSE 443

# Stage 2: Restore, build and publish with the .NET 10 SDK. Node 22 + pnpm (via
# corepack) are required because the csproj PublishRunWebpack target builds the
# Vite SPA (pnpm install --frozen-lockfile && pnpm run build) during dotnet publish.
# Node 22 (not 20) because pnpm 11.8 needs Node >= 22.13 (uses the node:sqlite builtin).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
RUN apt-get update -yq \
    && apt-get install -yq curl ca-certificates gnupg \
    && curl -fsSL https://deb.nodesource.com/setup_22.x | bash - \
    && apt-get install -yq nodejs \
    && corepack enable
WORKDIR /src
# Central Package Management + NuGet config live at the Source/ root (the build context)
# and must be present before restore, or restore fails to resolve package versions.
COPY ["Directory.Build.props", "Directory.Packages.props", "nuget.config", "./"]
COPY ["CompanyCommunicator/Microsoft.Teams.Apps.CompanyCommunicator.csproj", "CompanyCommunicator/"]
COPY ["CompanyCommunicator.Common/Microsoft.Teams.Apps.CompanyCommunicator.Common.csproj", "CompanyCommunicator.Common/"]
RUN dotnet restore "CompanyCommunicator/Microsoft.Teams.Apps.CompanyCommunicator.csproj"
COPY . .
WORKDIR "/src/CompanyCommunicator"
RUN dotnet publish "Microsoft.Teams.Apps.CompanyCommunicator.csproj" -c Release -o /app/publish

# Stage 3: Copy the published app (including the built SPA) into the runtime image.
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Microsoft.Teams.Apps.CompanyCommunicator.dll"]
