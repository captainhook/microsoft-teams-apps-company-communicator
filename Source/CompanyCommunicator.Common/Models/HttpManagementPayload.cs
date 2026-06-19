// <copyright file="HttpManagementPayload.cs" company="Microsoft">
// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
// </copyright>

namespace Microsoft.Teams.Apps.CompanyCommunicator.Common.Models
{
    /// <summary>
    /// Management URLs for a Durable Functions orchestration instance.
    /// <para>
    /// This is a transport-only DTO mirroring the shape produced by
    /// <c>DurableTaskClient.CreateHttpManagementPayload</c> (isolated worker) and the
    /// legacy in-process <c>HttpManagementPayload</c>. It is persisted on the notification
    /// entity by the Prep function and read back by the web app and the Data function so
    /// none of those projects need to take a dependency on a Functions package for the type.
    /// Newtonsoft.Json matches members case-insensitively, so this deserializes payloads
    /// written with either PascalCase or camelCase keys.
    /// </para>
    /// </summary>
    public class HttpManagementPayload
    {
        /// <summary>
        /// Gets or sets the orchestration instance id.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Gets or sets the URI to query the orchestration runtime status.
        /// </summary>
        public string StatusQueryGetUri { get; set; }

        /// <summary>
        /// Gets or sets the URI to raise an external event on the orchestration.
        /// </summary>
        public string SendEventPostUri { get; set; }

        /// <summary>
        /// Gets or sets the URI to terminate the orchestration.
        /// </summary>
        public string TerminatePostUri { get; set; }

        /// <summary>
        /// Gets or sets the URI to purge the orchestration history.
        /// </summary>
        public string PurgeHistoryDeleteUri { get; set; }
    }
}
