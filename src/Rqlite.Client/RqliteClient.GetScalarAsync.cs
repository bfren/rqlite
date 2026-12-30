// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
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
	/// Execute query and return a simple value.
	/// </summary>
	/// <typeparam name="TQuery">Query type.</typeparam>
	/// <typeparam name="TValue">Return value type.</typeparam>
	/// <param name="query">Query to execute.</param>
	/// <param name="uriBuilder">URI builder.</param>
	/// <param name="jsonOptions">JsonSerializerOptions.</param>
	/// <param name="send">Asynchronous send method.</param>
	/// <returns>Query results.</returns>
	internal static async Task<Result<TValue>> GetScalarAsync<TQuery, TValue>(
		TQuery query,
		UriBuilder uriBuilder,
		JsonSerializerOptions jsonOptions,
		Func<HttpRequestMessage, Task<Result<List<ScalarResponseResult>>>> send)
	{
		try
		{
			var request = new HttpRequestMessage
			{
				Content = new JsonContent(query, jsonOptions),
				Method = HttpMethod.Post,
				RequestUri = uriBuilder.Build(),
			};

			return await
				send(
					request
				)
				.BindAsync(
					x => x.SelectMany(y => y.Values ?? []).SelectMany(z => z).SingleOrNone().Match(
						fNone: () => MultipleValuesReceived(),
						fSome: value => ConvertValue<TValue>(value, jsonOptions)
					)
				);
		}
		catch (Exception ex)
		{
			return ExceptionWhileGettingScalar(ex);
		}
	}

	/// <summary>
	/// Convert the value received to <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">Return value type.</typeparam>
	/// <param name="value">Value received.</param>
	/// <param name="jsonOptions">JsonSerializerOptions.</param>
	/// <returns>
	/// The converted value, or a failure if it converts to <see langword="null"/>, or is NULL and
	/// <typeparamref name="T"/> can't be read from it.
	/// </returns>
	/// <exception cref="JsonException">
	/// <paramref name="value"/> is not NULL and can't be converted to <typeparamref name="T"/>.
	/// </exception>
	private static Result<T> ConvertValue<T>(JsonElement value, JsonSerializerOptions jsonOptions)
	{
		try
		{
			// converting a NULL, not rejecting it, lets types that can hold one, such as Maybe<T>, return it (#122)
			return value.Deserialize<T>(jsonOptions) switch
			{
				T x =>
					x,

				_ =>
					NullValueReceived()
			};
		}
		catch (JsonException) when (value.ValueKind == JsonValueKind.Null)
		{
			return NullValueReceived();
		}
	}

	[Failure("Zero or multiple values received - required exactly one.")]
	private static partial Failure MultipleValuesReceived();

	[Failure("The value received was NULL.")]
	private static partial Failure NullValueReceived();

	[Failure("Exception while getting scalar.")]
	private static partial Failure ExceptionWhileGettingScalar(Exception ex);

	/// <inheritdoc/>
	public Task<Result<T>> GetScalarAsync<T>(string query, CancellationToken cancellationToken = default) =>
		GetScalarAsync<string[], T>(
			query: [query],
			uriBuilder: QueryUri(),
			jsonOptions: JsonOptions,
			send: request => GetResultsAsync<ScalarResponseResult>(request, cancellationToken)
		);

	/// <inheritdoc/>
	public Task<Result<T>> GetScalarAsync<T>(
		string query, object param, CancellationToken cancellationToken = default
	) =>
		GetScalarAsync<object[][], T>(
			query: [[query, param]],
			uriBuilder: QueryUri(),
			jsonOptions: JsonOptions,
			send: request => GetResultsAsync<ScalarResponseResult>(request, cancellationToken)
		);

}
