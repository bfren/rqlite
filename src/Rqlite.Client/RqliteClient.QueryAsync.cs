// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Rqlite.Internal.Request;
using Rqlite.Internal.Response;
using UriBuilder = Rqlite.Internal.Request.UriBuilder;

namespace Rqlite.Client;

public sealed partial class RqliteClient : IRqliteClient
{
	/// <summary>
	/// Execute multiple queries and return results.
	/// </summary>
	/// <typeparam name="TQuery">Query type.</typeparam>
	/// <typeparam name="TModel">Return model type.</typeparam>
	/// <param name="queries">Queries to execute.</param>
	/// <param name="uriBuilder">URI builder.</param>
	/// <param name="jsonOptions">JsonSerializerOptions.</param>
	/// <param name="send">Asynchronous send method.</param>
	/// <returns>Query results.</returns>
	internal static async Task<Result<List<TModel>>> QueryAsync<TQuery, TModel>(
		TQuery[] queries,
		UriBuilder uriBuilder,
		JsonSerializerOptions jsonOptions,
		Func<HttpRequestMessage, Task<Result<List<QueryResponseResult<TModel>>>>> send
	)
	{
		if (queries.Length == 0)
		{
			return NoQueriesPassed();
		}

		uriBuilder.AddQueryVar("associative");

		try
		{
			var request = new HttpRequestMessage
			{
				Content = new JsonContent(queries, jsonOptions),
				Method = HttpMethod.Post,
				RequestUri = uriBuilder.Build(),
			};

			return await
				send(
					request
				)
				.MapAsync(
					x => x.SelectMany(y => y.Rows ?? []).ToList()
				);
		}
		catch (Exception ex)
		{
			return ExceptionWhileExecutingQueries(ex);
		}
	}

	[Failure("You must pass at least one query.")]
	private static partial Failure NoQueriesPassed();

	[Failure("Exception while executing queries.")]
	private static partial Failure ExceptionWhileExecutingQueries(Exception ex);

	/// <inheritdoc/>
	public Task<Result<List<T>>> QueryAsync<T>(params string[] queries) =>
		QueryAsync<T>(queries, CancellationToken.None);

	/// <inheritdoc/>
	public Task<Result<List<T>>> QueryAsync<T>(string[] queries, CancellationToken cancellationToken) =>
		QueryAsync(
			queries: queries,
			uriBuilder: QueryUri(),
			jsonOptions: JsonOptions,
			send: request => GetResultsAsync<QueryResponseResult<T>>(request, cancellationToken)
		);

	/// <inheritdoc/>
	public Task<Result<List<T>>> QueryAsync<T>(string query, CancellationToken cancellationToken) =>
		QueryAsync<T>([query], cancellationToken);

	/// <inheritdoc/>
	public Task<Result<List<T>>> QueryAsync<T>(
		string query, object param, CancellationToken cancellationToken = default
	) =>
		QueryAsync<T>([(query, param)], cancellationToken);

	/// <inheritdoc/>
	[OverloadResolutionPriority(1)]
	public Task<Result<List<T>>> QueryAsync<T>(string query, string value, CancellationToken cancellationToken) =>
		QueryAsync<T>(query, param: value, cancellationToken);

	/// <inheritdoc/>
	[Obsolete(IRqliteClient.TwoStrings, error: true)]
	public Task<Result<List<T>>> QueryAsync<T>(string query, string value) =>
		throw new NotSupportedException(IRqliteClient.TwoStrings);

	/// <inheritdoc/>
	public Task<Result<List<T>>> QueryAsync<T>(params (string query, object param)[] queries) =>
		QueryAsync<T>(queries, CancellationToken.None);

	/// <inheritdoc/>
	public Task<Result<List<T>>> QueryAsync<T>(
		(string query, object param)[] queries, CancellationToken cancellationToken
	) =>
		QueryAsync(
			queries: (from q in queries select new[] { q.query, q.param }).ToArray(),
			uriBuilder: QueryUri(),
			jsonOptions: JsonOptions,
			send: request => GetResultsAsync<QueryResponseResult<T>>(request, cancellationToken)
		);
}
