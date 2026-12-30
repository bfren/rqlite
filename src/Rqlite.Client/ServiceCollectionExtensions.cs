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
		_ = @this.AddOptions<RqliteOptions>().BindConfiguration("Rqlite");

		// Check client names, only once so a second call can't repeat the error, as .Validate() would - #134
		@this.TryAddEnumerable(
			ServiceDescriptor.Singleton<IValidateOptions<RqliteOptions>, RejectEmptyClientName>()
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
