// <copyright file="ExportFunctionTest.cs" company="Microsoft">
// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
// </copyright>

namespace Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.Test.Export
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using global::Azure.Messaging.ServiceBus;
    using Microsoft.DurableTask;
    using Microsoft.DurableTask.Client;
    using Microsoft.Extensions.Localization;
    using Microsoft.Extensions.Logging;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.ExportData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.NotificationData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Resources;
    using Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.Export.Model;
    using Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.PreparingToSend;
    using Moq;
    using Xunit;

    /// <summary>
    /// ExportFunction test class.
    /// </summary>
    public class ExportFunctionTest
    {
        private readonly Mock<DurableTaskClient> starter = new Mock<DurableTaskClient>(MockBehavior.Loose, "test");
        private readonly Mock<INotificationDataRepository> notificationDataRepository = new Mock<INotificationDataRepository>();
        private readonly Mock<IExportDataRepository> exportDataRepository = new Mock<IExportDataRepository>();
        private readonly Mock<IStringLocalizer<Strings>> localizer = new Mock<IStringLocalizer<Strings>>();
        private readonly Mock<ILogger<ExportFunction>> logger = new Mock<ILogger<ExportFunction>>();

        /// <summary>
        /// gets RunParameters.
        /// </summary>
        public static IEnumerable<object[]> RunParameters
        {
            get
            {
                return new[]
                {
                    new object[] { null, new Mock<DurableTaskClient>(MockBehavior.Loose, "test") },
                    new object[] { "myQueueItem", null },
                };
            }
        }

        /// <summary>
        /// Constructor test for all parameters.
        /// </summary>
        [Fact]
        public void CreateInstance_AllParameters_ShouldBeSuccess()
        {
            // Arrange
            Action action = () => new ExportFunction(this.notificationDataRepository.Object, this.exportDataRepository.Object, this.localizer.Object, this.logger.Object);

            // Act and Assert.
            action.Should().NotThrow();
        }

        /// <summary>
        /// Constructor test for null parameters.
        /// </summary>
        [Fact]
        public void CreateInstance_NullParamters_ThrowsArgumentNullException()
        {
            // Arrange
            Action action1 = () => new ExportFunction(null /*notificationDataRepository*/, this.exportDataRepository.Object, this.localizer.Object, this.logger.Object);
            Action action2 = () => new ExportFunction(this.notificationDataRepository.Object, null /*exportDataRepository*/, this.localizer.Object, this.logger.Object);
            Action action3 = () => new ExportFunction(this.notificationDataRepository.Object, this.exportDataRepository.Object, null /*localizer*/, this.logger.Object);

            // Act and Assert.
            action1.Should().Throw<ArgumentNullException>("notificationDataRepository is null.");
            action2.Should().Throw<ArgumentNullException>("exportDataRepository is null.");
            action3.Should().Throw<ArgumentNullException>("localizer is null.");
        }

        /// <summary>
        /// Test case to check if activity handles null paramaters.
        /// </summary>
        /// <param name="myQueueItem">myQueueItem.</param>
        /// <param name="starter">starter.</param>
        /// <returns>A task that represents the work queued to execute.</returns>
        [Theory]
        [MemberData(nameof(RunParameters))]
        public async Task RunActivity_NullParameters_ThrowsAgrumentNullException(string myQueueItem, Mock<DurableTaskClient> starter)
        {
            // Arrange
            var activityInstance = this.GetExportFunction();
            var mockStarter = starter?.Object;
            var message = myQueueItem == null ? null : CreateMessage(myQueueItem);

            // Act
            Func<Task> task = async () => await activityInstance.Run(message, mockStarter);

            // Assert
            await task.Should().ThrowAsync<Exception>();
        }

        /// <summary>
        /// Test case to check if ScheduleNewOrchestrationInstanceAsync method is called once to start ExportOrchestration.
        /// </summary>
        /// <returns>A task that represents the work queued to execute.</returns>
        [Fact]
        public async Task Export_ForValidData_ShouldInvokeOnce()
        {
            // Arrange
            var activityInstance = this.GetExportFunction();
            string messageContent = "{\"NotificationId\":\"notificationId\",\"UserId\" : \"userId\"}";
            var notificationdata = new NotificationDataEntity();
            var exportDataEntity = new ExportDataEntity();
            var instanceId = "instanceId";

            this.notificationDataRepository
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(notificationdata);
            this.exportDataRepository
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(exportDataEntity);
            this.starter
                .Setup(x => x.ScheduleNewOrchestrationInstanceAsync(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(instanceId);

            // Act
            await activityInstance.Run(CreateMessage(messageContent), this.starter.Object);

            // Assert
            this.starter.Verify(x => x.ScheduleNewOrchestrationInstanceAsync(It.Is<TaskName>(x => x.Name.Equals(FunctionNames.ExportOrchestration)), It.IsAny<object>(), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        /// <summary>
        /// Test case to check if ScheduleNewOrchestrationInstanceAsync method is never called to start ExportOrchestration.
        /// </summary>
        /// <returns>A task that represents the work queued to execute.</returns>
        [Fact]
        public async Task Export_InvalidData_ShouldInvokeNever()
        {
            // Arrange
            var activityInstance = this.GetExportFunction();
            string messageContent = "{\"NotificationId\":\"notificationId\",\"UserId\" : \"userId\"}";
            var exportDataEntity = new ExportDataEntity();

            this.notificationDataRepository
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.FromResult(default(NotificationDataEntity)));
            this.exportDataRepository
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(exportDataEntity);
            this.starter
                .Setup(x => x.ScheduleNewOrchestrationInstanceAsync(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("instanceId");

            // Act
            await activityInstance.Run(CreateMessage(messageContent), this.starter.Object);

            // Assert
            this.starter.Verify(x => x.ScheduleNewOrchestrationInstanceAsync(It.Is<TaskName>(x => x.Name.Equals(FunctionNames.ExportOrchestration)), It.IsAny<object>(), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()), Times.Never());
        }

        /// <summary>
        /// Builds a <see cref="ServiceBusReceivedMessage"/> with the supplied body for the isolated worker trigger.
        /// </summary>
        /// <param name="body">The message body.</param>
        /// <returns>The received message.</returns>
        private static ServiceBusReceivedMessage CreateMessage(string body)
        {
            return ServiceBusModelFactory.ServiceBusReceivedMessage(
                body: BinaryData.FromString(body),
                deliveryCount: 0);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ExportFunction"/> class.
        /// </summary>
        /// <returns>return the instance of ExportFunction.</returns>
        private ExportFunction GetExportFunction()
        {
            return new ExportFunction(this.notificationDataRepository.Object, this.exportDataRepository.Object, this.localizer.Object, this.logger.Object);
        }
    }
}
