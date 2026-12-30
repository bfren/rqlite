// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rqlite.Client.Exceptions;

namespace Rqlite.Client;

/// <inheritdoc cref="IRqliteClientFactory"/>
public sealed class RqliteClientFactory : IRqliteClientFactory
{
	/// <inheritdoc/>
	public JsonSerializerOptions JsonOptions { get; set; }

	/// <summary>
	/// IHttpClientFactory instance.
	/// </summary>
	internal IHttpClientFactory HttpClientFactory { get; private init; }

	/// <summary>
	/// ILogger instance for RqliteClients.
	/// </summary>
	internal ILogger<RqliteClient> Logger { get; private init; }

	/// <summary>
	/// RqliteOptions instance.
	/// </summary>
	internal RqliteOptions Options { get; private init; }

	/// <summary>
	/// Create RqliteClient factory instance.
	/// </summary>
	/// <param name="httpClientFactory">IHttpClientFactory instance.</param>
	/// <param name="logger">ILogger for RqliteClient instances.</param>
	/// <param name="options">RqliteOptions instance.</param>
	public RqliteClientFactory(IHttpClientFactory httpClientFactory, ILogger<RqliteClient> logger, IOptions<RqliteOptions> options)
	{
		(HttpClientFactory, Logger, Options) = (httpClientFactory, logger, options.Value);
		JsonOptions = Options.JsonOptions;
	}

	/// <inheritdoc/>
	public IRqliteClient CreateClient() =>
		Options.DefaultClientName switch
		{
			// without any configured clients, we need to use the global options
			_ when Options.Clients.Count == 0 =>
				CreateUnnamedClient(Options),

			// attempt to create the specified client
			string httpClientName when Options.Clients.Count > 0 =>
				CreateClient(httpClientName),

			// we get here if:
			//   DefaultClientName is not set
			//   BUT at least one Client is configured
			_ =>
				throw new UndefinedDefaultClientException("Default HttpClient name must be defined in Rqlite settings.")
		};

	/// <inheritdoc/>
	public IRqliteClient CreateClient(string httpClientName) =>
		Options.Clients.GetValueOrNone(httpClientName).Match(
			fNone: () => throw new UnknownClientException($"Client '{httpClientName}' cannot be found in Rqlite settings."),
			fSome: x => CreateNamedClient(httpClientName, x)
		);

	/// <inheritdoc/>
	public IRqliteClient CreateClientWithDefaults() =>
		CreateUnnamedClient(new());

	/// <summary>
	/// Create a client that uses a named HttpClient.
	/// </summary>
	/// <param name="name">The name of the HttpClient.</param>
	/// <param name="client">The connection details, which override the global options.</param>
	/// <returns>RqliteClient instance.</returns>
	private RqliteClient CreateNamedClient(string name, RqliteOptions.Client client)
	{
		// create and configure the HttpClient
		var httpClient = HttpClientFactory.CreateClient(name);
		httpClient.DefaultRequestVersion = HttpVersion.Version20;
		httpClient.BaseAddress = new(client.BaseAddress ?? Options.BaseAddress);
		httpClient.Timeout = TimeSpan.FromSeconds(client.TimeoutInSeconds ?? Options.TimeoutInSeconds);

		if (!string.IsNullOrEmpty(client.AuthString))
		{
			var encodedAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes(client.AuthString));
			httpClient.DefaultRequestHeaders.Authorization = new("Basic", encodedAuth);
		}

		return new(httpClient, JsonOptions, client.IncludeTimings ?? Options.IncludeTimings, Logger);
	}

	/// <summary>
	/// Create a client that doesn't use a named HttpClient.
	/// </summary>
	/// <param name="options">The options to take the base address, timeout and timings setting from.</param>
	/// <returns>RqliteClient instance.</returns>
	private RqliteClient CreateUnnamedClient(RqliteOptions options)
	{
		// create and configure the HttpClient
		var httpClient = HttpClientFactory.CreateClient();
		httpClient.BaseAddress = new(options.BaseAddress);
		httpClient.Timeout = TimeSpan.FromSeconds(options.TimeoutInSeconds);

		return new(httpClient, JsonOptions, options.IncludeTimings, Logger);
	}
}
