# Stage 1: Base runtime image — Azure Functions v4, .NET 10 isolated worker.
FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated10.0 AS base
WORKDIR /home/site/wwwroot
EXPOSE 80

# Stage 2: Restore, build and publish with the .NET 10 SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Central Package Management + NuGet config live at the Source/ root (the build context)
# and must be present before restore, or restore fails to resolve package versions.
COPY ["Directory.Build.props", "Directory.Packages.props", "nuget.config", "./"]
COPY ["CompanyCommunicator.Prep.Func/Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.csproj", "CompanyCommunicator.Prep.Func/"]
COPY ["CompanyCommunicator.Common/Microsoft.Teams.Apps.CompanyCommunicator.Common.csproj", "CompanyCommunicator.Common/"]
RUN dotnet restore "CompanyCommunicator.Prep.Func/Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.csproj"
COPY . .
WORKDIR "/src/CompanyCommunicator.Prep.Func"
RUN dotnet publish "Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.csproj" -c Release -o /app/publish

# Stage 3: Copy the published isolated-worker app into the runtime image.
FROM base AS final
WORKDIR /home/site/wwwroot
COPY --from=build /app/publish .
ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true
