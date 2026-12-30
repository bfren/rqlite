// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Rqlite.Internal;
using UriBuilder = Rqlite.Internal.Request.UriBuilder;

namespace Rqlite.Client;

/// <inheritdoc cref="IRqliteClient"/>
public sealed partial class RqliteClient : IRqliteClient
{
	/// <summary>
	/// Gets the URI path for execute requests, optionally including timings.
	/// </summary>
	internal Func<UriBuilder> ExecuteUri { get; private init; }

	/// <summary>
	/// Used to execute requests on Rqlite server.
	/// </summary>
	internal HttpClient HttpClient { get; private init; }

	/// <summary>
	/// Logger instance.
	/// </summary>
	internal ILogger<RqliteClient> Logger { get; private init; }

	/// <summary>
	/// Gets the URI path for query requests, optionally including timings.
	/// </summary>
	internal Func<UriBuilder> QueryUri { get; private init; }

	/// <inheritdoc/>
	public JsonSerializerOptions JsonOptions { get; private init; }

	/// <summary>
	/// Create database client instance using specified HttpClient.
	/// </summary>
	/// <param name="httpClient">HttpClient instance.</param>
	/// <param name="jsonOptions">JsonSerializerOptions.</param>
	/// <param name="includeTimings">Whether or not to include timings with each request.</param>
	/// <param name="logger">ILogger instance.</param>
	internal RqliteClient(HttpClient httpClient, JsonSerializerOptions jsonOptions, bool includeTimings, ILogger<RqliteClient> logger)
	{
		(HttpClient, JsonOptions, Logger) = (httpClient, jsonOptions, logger);
		ExecuteUri = () => new UriBuilder("/db/execute", includeTimings);
		QueryUri = () => new UriBuilder("/db/query", includeTimings);

		// HttpClient drops the last part of the base address's path unless it ends with a slash. Every client is made
		// here, so this also covers an address the app sets with AddHttpClient(name, ...). An address that already has
		// the slash isn't set again, because that throws once the HttpClient has sent a request - #121
		if (httpClient.BaseAddress is Uri address && !address.AbsolutePath.EndsWith('/'))
		{
			httpClient.BaseAddress = new System.UriBuilder(address) { Path = address.AbsolutePath + "/" }.Uri;
		}
	}

	/// <summary>
	/// Send a request and deserialise the JSON response.
	/// </summary>
	/// <typeparam name="T">Response type.</typeparam>
	/// <param name="request">Request message</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	/// <returns>Deserialised JSON response.</returns>
	internal async Task<Result<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		// Log the HTTP request
		Logger.Request(request);

		// Perform HTTP request and log HTTP response
		var httpResponse = await HttpClient.SendAsync(request, cancellationToken);
		var json = await httpResponse.EnsureSuccessStatusCode().Content.ReadAsStringAsync(cancellationToken);
		Logger.ResponseJson(json);

		// Attempt to parse response
		var rqliteResponse = JsonSerializer.Deserialize<T>(json, JsonOptions);
		if (rqliteResponse is null)
		{
			return JsonDeserialisedToNullValue(json);
		}

		// Return response
		return rqliteResponse;
	}

	[Failure("'{Json}' deserialised to a null value.")]
	private static partial Failure JsonDeserialisedToNullValue(string json);

	/// <summary>
	/// Dispose <see cref="HttpClient"/> property.
	/// </summary>
	public void Dispose() =>
		HttpClient.Dispose();
}
