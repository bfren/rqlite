// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;

namespace Rqlite.Client;

/// <summary>
/// <see cref="ServiceCollection"/> extension methods.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Register Rqlite classes and options.
	/// </summary>
	/// <param name="this">IServiceCollection instance.</param>
	/// <returns>Configurred IServiceCollection instance.</returns>
	public static IServiceCollection AddRqlite(this IServiceCollection @this)
	{
		// Register Rqlite classes
		_ = @this.AddSingleton<IRqliteClientFactory, RqliteClientFactory>();

		// "" is also the name of the unnamed HttpClient, so accepting it would mean giving that client's address and
		// login to every unnamed HttpClient in the app. Names made of spaces don't clash, so they are allowed - #134
		_ = @this.AddOptions<RqliteOptions>().BindConfiguration("Rqlite").Validate(
			options => !options.Clients.ContainsKey(Options.DefaultName),
			"A client in Rqlite settings (RqliteOptions.Clients) has an empty name. Give it a name: "
				+ ".NET uses the empty name for the unnamed HttpClient, so every unnamed HttpClient in the app would "
				+ "get this client's address and login."
		);

		// RqliteClientFactory needs IHttpClientFactory even when there are no named clients - #111
		_ = @this.AddHttpClient();

		// Configure named HttpClients, only once so a second call can't overwrite the app's own settings.
		// It is added through a client builder, whichever client that is for, because .NET then runs the app's
		// ConfigureHttpClientDefaults() before it, even when that is called after AddRqlite() - #116
		@this.AddHttpClient(Options.DefaultName).Services.TryAddEnumerable(
			ServiceDescriptor.Singleton<IConfigureOptions<HttpClientFactoryOptions>, ConfigureNamedHttpClients>()
		);

		return @this;
	}
}
