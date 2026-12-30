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
	/// <returns>
	/// Deserialised JSON response, or a failure if it is <see langword="null"/>, or if the status code is not a success
	/// and the response says why.
	/// </returns>
	/// <exception cref="HttpRequestException">
	/// The request could not be sent, or the status code is not a success and the response is empty or can't be read.
	/// </exception>
	/// <exception cref="JsonException">The response can't be read as <typeparamref name="T"/>.</exception>
	internal async Task<Result<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		// Log the HTTP request
		Logger.Request(request);

		// Perform HTTP request and log HTTP response
		var httpResponse = await HttpClient.SendAsync(request, cancellationToken);
		var body = await ReadBodyAsync(httpResponse, cancellationToken);
		Logger.ResponseJson(body);

		// If rqlite rejected the request, the response is not JSON but text that says why. It is empty for some errors,
		// such as a wrong password, and then the exception is all there is - #153
		try
		{
			_ = httpResponse.EnsureSuccessStatusCode();
		}
		catch (HttpRequestException ex) when (body.Length > 0)
		{
			return RequestFailed((int)httpResponse.StatusCode, body, ex);
		}

		// Attempt to parse response
		var rqliteResponse = JsonSerializer.Deserialize<T>(body, JsonOptions);
		if (rqliteResponse is null)
		{
			return JsonDeserialisedToNullValue(body);
		}

		// Return response
		return rqliteResponse;
	}

	/// <summary>
	/// Read the body of a response, without the new line that ends rqlite's plain text errors.
	/// </summary>
	/// <param name="response">Response message.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	/// <returns>
	/// The body, or an empty string if the status code is not a success and .NET doesn't know the body's character set.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	/// The status code is a success, but .NET doesn't know the body's character set.
	/// </exception>
	private static async Task<string> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
	{
		try
		{
			return (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
		}
		catch (InvalidOperationException) when (!response.IsSuccessStatusCode)
		{
			// Such as a proxy's error page in windows-1252. The caller needs the status code more than this exception,
			// which would replace it - #153
			return string.Empty;
		}
	}

	[Failure("Request failed with status code {status}: {reason}")]
	private static partial Failure RequestFailed(int status, string reason, HttpRequestException ex);

	[Failure("'{Json}' deserialised to a null value.")]
	private static partial Failure JsonDeserialisedToNullValue(string json);

	/// <summary>
	/// Dispose <see cref="HttpClient"/> property.
	/// </summary>
	public void Dispose() =>
		HttpClient.Dispose();
}
