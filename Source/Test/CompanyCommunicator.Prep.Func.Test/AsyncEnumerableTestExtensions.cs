// <copyright file="AsyncEnumerableTestExtensions.cs" company="Microsoft">
// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
// </copyright>

namespace Microsoft.Teams.Apps.CompanyCommunicator.Prep.Func.Test
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    /// <summary>
    /// Test-only helpers for <see cref="IAsyncEnumerable{T}"/>.
    /// Replaces the <c>ForEachAsync</c> operator that used to come from the
    /// System.Linq.Async package (removed on .NET 10, where async LINQ is built in
    /// but does not include ForEachAsync).
    /// </summary>
    internal static class AsyncEnumerableTestExtensions
    {
        /// <summary>
        /// Asynchronously enumerates the sequence and invokes an action for each element.
        /// </summary>
        /// <typeparam name="T">The element type.</typeparam>
        /// <param name="source">The async sequence.</param>
        /// <param name="action">The action to invoke for each element.</param>
        /// <returns>A task that completes when enumeration finishes.</returns>
        public static async Task ForEachAsync<T>(this IAsyncEnumerable<T> source, Action<T> action)
        {
            await foreach (var item in source)
            {
                action(item);
            }
        }
    }
}
