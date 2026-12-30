// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Net;
using System.Text;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;

namespace Rqlite.Client;

// This runs when an HttpClient is first created, so AddRqlite() doesn't need to build a provider to read the clients,
// which would dispose the host's configuration, and an app can still override these settings.
// It means RqliteOptions can't be configured using IHttpClientFactory (a circular dependency), which is accepted:
// reading the options lazily isn't expected to help, because creating any HttpClient while the options are being built
// would read them again - #116
/// <summary>
/// Apply the settings of each client in <see cref="RqliteOptions.Clients"/> to the HttpClient with the same name.
/// </summary>
/// <param name="rqliteOptions">RqliteOptions instance.</param>
internal sealed class ConfigureNamedHttpClients(IOptions<RqliteOptions> rqliteOptions)
	: IConfigureNamedOptions<HttpClientFactoryOptions>
{
	/// <summary>
	/// Leave the unnamed HttpClient as it is, because an Rqlite client can't have an empty name: reading the Rqlite
	/// options throws if one does.
	/// </summary>
	/// <param name="options">The options of the unnamed HttpClient.</param>
	public void Configure(HttpClientFactoryOptions options) =>
		Configure(Options.DefaultName, options);

	/// <summary>
	/// Add the settings for the Rqlite client called <paramref name="name"/>, or do nothing if there isn't one.
	/// </summary>
	/// <param name="name">The name of the HttpClient.</param>
	/// <param name="options">The options of the HttpClient called <paramref name="name"/>.</param>
	public void Configure(string? name, HttpClientFactoryOptions options)
	{
		var global = rqliteOptions.Value;
		if (global.Clients.GetValueOrNone(name ?? Options.DefaultName) is not Some<RqliteOptions.Client>(var client))
		{
			return;
		}

		options.HttpClientActions.Add(http =>
		{
			http.DefaultRequestVersion = HttpVersion.Version20;
			http.BaseAddress = new(client.BaseAddress ?? global.BaseAddress);
			http.Timeout = TimeSpan.FromSeconds(client.TimeoutInSeconds ?? global.TimeoutInSeconds);

			if (!string.IsNullOrEmpty(client.AuthString))
			{
				var encodedAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes(client.AuthString));
				http.DefaultRequestHeaders.Authorization = new("Basic", encodedAuth);
			}
		});
	}
}
