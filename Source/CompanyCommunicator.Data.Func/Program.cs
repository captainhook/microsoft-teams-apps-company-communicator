// <copyright file="Program.cs" company="Microsoft">
// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
// </copyright>

namespace Microsoft.Teams.Apps.CompanyCommunicator.Data.Func
{
    using System;
    using System.Globalization;
    using Microsoft.Azure.Functions.Worker;
    using Microsoft.Bot.Builder.Integration.AspNet.Core;
    using Microsoft.Bot.Connector.Authentication;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Adapter;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Clients;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Extensions;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.CleanUpHistory;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.ExportData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.NotificationData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.SentNotificationData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.UserData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Secrets;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Services.Blob;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Services.CommonBot;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Services.MessageQueues.DataQueue;
    using Microsoft.Teams.Apps.CompanyCommunicator.Data.Func.Services.DataCleanUpServices;
    using Microsoft.Teams.Apps.CompanyCommunicator.Data.Func.Services.FileCardServices;
    using Microsoft.Teams.Apps.CompanyCommunicator.Data.Func.Services.NotificationDataServices;

    /// <summary>
    /// Data function isolated worker entry point. Registers services in the DI container.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Application entry point.
        /// </summary>
        public static void Main()
        {
            var host = new HostBuilder()
                .ConfigureFunctionsWorkerDefaults()
                .ConfigureServices((context, services) =>
                {
                    services.AddApplicationInsightsTelemetryWorkerService();
                    services.ConfigureFunctionsApplicationInsights();

                    // Add all options set from configuration values.
                    services.AddOptions<RepositoryOptions>()
                        .Configure<IConfiguration>((repositoryOptions, configuration) =>
                        {
                            repositoryOptions.StorageAccountConnectionString =
                                configuration.GetValue<string>("StorageAccountConnectionString");

                            // Defaulting this value to true because the main app should ensure all
                            // tables exist. It is here as a possible configuration setting in
                            // case it needs to be set differently.
                            repositoryOptions.EnsureTableExists =
                                !configuration.GetValue<bool>("IsItExpectedThatTableAlreadyExists", true);
                        });
                    services.AddOptions<BotOptions>()
                       .Configure<IConfiguration>((botOptions, configuration) =>
                       {
                           botOptions.UserAppId = configuration.GetValue<string>("UserAppId");
                           botOptions.UserAppPassword = configuration.GetValue<string>("UserAppPassword", string.Empty);
                           botOptions.UserAppCertName = configuration.GetValue<string>("UserAppCertName", string.Empty);
                           botOptions.AuthorAppId = configuration.GetValue<string>("AuthorAppId");
                           botOptions.AuthorAppPassword = configuration.GetValue<string>("AuthorAppPassword", string.Empty);
                           botOptions.AuthorAppCertName = configuration.GetValue<string>("AuthorAppCertName", string.Empty);
                           botOptions.GraphAppId = configuration.GetValue<string>("GraphAppId");
                           botOptions.GraphAppCertName = configuration.GetValue<string>("GraphAppCertName", string.Empty);
                           botOptions.UseCertificate = configuration.GetValue<bool>("UseCertificate", false);
                       });
                    services.AddOptions<CleanUpFileOptions>()
                       .Configure<IConfiguration>((cleanUpFileOptions, configuration) =>
                       {
                           cleanUpFileOptions.CleanUpFile =
                               configuration.GetValue<string>("CleanUpFile");
                       });
                    services.AddOptions<DataQueueMessageOptions>()
                        .Configure<IConfiguration>((dataQueueMessageOptions, configuration) =>
                        {
                            dataQueueMessageOptions.FirstTenMinutesRequeueMessageDelayInSeconds =
                                configuration.GetValue<double>("FirstTenMinutesRequeueMessageDelayInSeconds", 20);

                            dataQueueMessageOptions.RequeueMessageDelayInSeconds =
                                configuration.GetValue<double>("RequeueMessageDelayInSeconds", 120);
                        });

                    services.AddLocalization();
                    services.AddHttpClient();

                    var useManagedIdentity = bool.Parse(Environment.GetEnvironmentVariable("UseManagedIdentity"));
                    services.AddBlobClient(useManagedIdentity);
                    services.AddServiceBusClient(useManagedIdentity);

                    // Set current culture.
                    var culture = Environment.GetEnvironmentVariable("i18n:DefaultCulture");
                    CultureInfo.DefaultThreadCurrentCulture = new CultureInfo(culture);
                    CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(culture);

                    // Add bot services.
                    services.AddSingleton<UserAppCredentials>();
                    services.AddSingleton<ServiceClientCredentialsFactory, ConfigurationCredentialProvider>();
                    services.AddSingleton<BotFrameworkAuthentication, ConfigurationBotFrameworkAuthentication>();
                    services.AddSingleton<CCBotAdapterBase, CCBotAdapter>();

                    // Add Secrets.
                    var keyVaultUrl = Environment.GetEnvironmentVariable("KeyVault:Url");
                    services.AddSecretsProvider(keyVaultUrl);

                    // Add services.
                    services.AddSingleton<IFileCardService, FileCardService>();

                    // Add notification data services.
                    services.AddTransient<AggregateSentNotificationDataService>();
                    services.AddTransient<UpdateNotificationDataService>();
                    services.AddTransient<IPartitionKeyHandler, PartitionKeyHandlerService>();

                    // Add repositories.
                    services.AddSingleton<INotificationDataRepository, NotificationDataRepository>();
                    services.AddSingleton<ISentNotificationDataRepository, SentNotificationDataRepository>();
                    services.AddSingleton<IUserDataRepository, UserDataRepository>();
                    services.AddSingleton<IExportDataRepository, ExportDataRepository>();
                    services.AddSingleton<ICleanUpHistoryRepository, CleanUpHistoryRepository>();
                    services.AddTransient<TableRowKeyGenerator>();

                    // Add service bus message queues.
                    services.AddSingleton<IDataQueue, DataQueue>();

                    services.AddTransient<IBlobStorageProvider, BlobStorageProvider>();
                    services.AddTransient<IStorageClientFactory, StorageClientFactory>();
                })
                .Build();

            host.Run();
        }
    }
}
