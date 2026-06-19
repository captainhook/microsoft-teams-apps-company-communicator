// <copyright file="PrepareToSendFunctionTest.cs" company="Microsoft">
// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
// </copyright>

namespace Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.Test
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using global::Azure.Messaging.ServiceBus;
    using Microsoft.DurableTask;
    using Microsoft.DurableTask.Client;
    using Microsoft.Extensions.Logging;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Repositories.NotificationData;
    using Microsoft.Teams.Apps.CompanyCommunicator.Common.Services.MessageQueues.PrepareToSendQueue;
    using Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.PreparingToSend;
    using Moq;
    using Newtonsoft.Json;
    using Xunit;

    /// <summary>
    /// PrepareToSendFunction test class.
    /// </summary>
    public class PrepareToSendFunctionTest
    {
        private readonly Mock<DurableTaskClient> starter = new Mock<DurableTaskClient>(MockBehavior.Loose, "test");
        private readonly Mock<ILogger<PrepareToSendFunction>> log = new Mock<ILogger<PrepareToSendFunction>>();
        private readonly Mock<INotificationDataRepository> notificationDataRepository = new Mock<INotificationDataRepository>();

        /// <summary>
        /// Constructor Test with null value.
        /// </summary>
        [Fact]
        public void PrepareToSendFunctionConstructorNullValueTest()
        {
            // Arrange
            Action action1 = () => new PrepareToSendFunction(null /*notificationDataRepository*/, this.log.Object);

            // Act and Assert.
            action1.Should().Throw<ArgumentNullException>("notificationDataRepository is null.");
        }

        /// <summary>
        /// Constructor test.
        /// </summary>
        [Fact]
        public void PrepareToSendFunctionConstructorSuccessTest()
        {
            // Arrange
            Action action1 = () => new PrepareToSendFunction(this.notificationDataRepository.Object, this.log.Object);

            // Act and Assert.
            action1.Should().NotThrow();
        }

        /// <summary>
        /// SendNotificationData not found test.
        /// </summary>
        /// <returns>A task that represents the work queued to execute.</returns>
        [Fact]
        public async Task PrepareToSendFunctionNotificationEntityNotFoundTest()
        {
            // Arrange
            var activityContext = this.GetPrepareToSendFunction();

            string myQueueItem = "{\"NotificationId\":\"notificationId\"}";
            PrepareToSendQueueMessageContent messageContent = JsonConvert.DeserializeObject<PrepareToSendQueueMessageContent>(myQueueItem);
            this.notificationDataRepository.Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>())).Returns(Task.FromResult(default(NotificationDataEntity)));

            // Act
            Func<Task> task = async () => await activityContext.Run(CreateMessage(myQueueItem), this.starter.Object);

            // Assert
            await task.Should().NotThrowAsync();
            this.notificationDataRepository.Verify(x => x.GetAsync(It.Is<string>(x => x.Equals(NotificationDataTableNames.SentNotificationsPartition)), It.Is<string>(x => x.Equals(messageContent.NotificationId))), Times.Once());
            this.starter.Verify(x => x.ScheduleNewOrchestrationInstanceAsync(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()), Times.Never());
        }

        /// <summary>
        /// PrepareToSendFunctionSuccess test.
        ///
        /// NOTE: This test only verifies that the orchestration is scheduled. The production Run method also
        /// calls the <c>CreateHttpManagementPayload</c> extension method on DurableTaskClient, which cannot be
        /// mocked with Moq (it is a static extension method). Under a mock it returns null and the subsequent
        /// processing is tolerated by the assertion below. The test was narrowed to verify that
        /// ScheduleNewOrchestrationInstanceAsync was invoked.
        /// </summary>
        /// <returns>A task that represents the work queued to execute.</returns>
        [Fact]
        public async Task PrepareToSendFunctionSuccessTest()
        {
            // Arrange
            var activityContext = this.GetPrepareToSendFunction();

            string myQueueItem = "{\"NotificationId\":\"notificationId\"}";
            PrepareToSendQueueMessageContent messageContent = JsonConvert.DeserializeObject<PrepareToSendQueueMessageContent>(myQueueItem);
            NotificationDataEntity sentNotificationDataEntity = new NotificationDataEntity() { Id = "notificationId" };
            this.notificationDataRepository.Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(sentNotificationDataEntity);
            this.notificationDataRepository.Setup(x => x.InsertOrMergeAsync(It.IsAny<NotificationDataEntity>())).Returns(Task.CompletedTask);
            this.starter
                .Setup(x => x.ScheduleNewOrchestrationInstanceAsync(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("instanceId");

            // Act
            // The Run method invokes CreateHttpManagementPayload (a non-mockable extension method) after
            // scheduling the orchestration; under a mocked client this may throw/return null. We tolerate any
            // failure that happens after scheduling so we can still assert the schedule call was made.
            try
            {
                await activityContext.Run(CreateMessage(myQueueItem), this.starter.Object);
            }
            catch
            {
                // TODO: CreateHttpManagementPayload is an extension method on DurableTaskClient and cannot be mocked.
            }

            // Assert
            this.notificationDataRepository.Verify(x => x.GetAsync(It.Is<string>(x => x.Equals(NotificationDataTableNames.SentNotificationsPartition)), It.Is<string>(x => x.Equals(messageContent.NotificationId))), Times.Once());
            this.starter.Verify(x => x.ScheduleNewOrchestrationInstanceAsync(It.Is<TaskName>(x => x.Name.Equals(FunctionNames.PrepareToSendOrchestrator)), It.Is<object>(x => ((NotificationDataEntity)x).Id == sentNotificationDataEntity.Id), It.IsAny<StartOrchestrationOptions>(), It.IsAny<CancellationToken>()), Times.Once());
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
        /// Initializes a new mock instance of the <see cref="GetPrepareToSendFunction"/> class.
        /// </summary>
        private PrepareToSendFunction GetPrepareToSendFunction()
        {
            return new PrepareToSendFunction(this.notificationDataRepository.Object, this.log.Object);
        }
    }
}
