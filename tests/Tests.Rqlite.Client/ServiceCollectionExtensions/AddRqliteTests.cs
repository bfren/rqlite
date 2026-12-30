// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Rqlite.Client.ServiceCollectionExtensionsTests.AddRqliteTests;

/// <see cref="ServiceCollectionExtensions.AddRqlite(IServiceCollection)"/>

public class when_json_options_are_configured
{
	[Fact]
	public void every_converter_reaches_the_clients()
	{
		// Arrange
		// converters are added at registration, because the options are read-only after the first request - #108
		var first = new JsonStringEnumConverter();
		var second = new JsonStringEnumConverter();
		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
		_ = services.AddRqlite();
		_ = services.Configure<RqliteOptions>(opt => opt.JsonOptions.Converters.Add(first));
		_ = services.Configure<RqliteOptions>(opt => opt.JsonOptions.Converters.Add(second));
		using var provider = services.BuildServiceProvider();

		// Act
		using var client = provider.GetRequiredService<IRqliteClientFactory>().CreateClient();

		// Assert
		Assert.Equal<JsonConverter>([first, second], client.JsonOptions.Converters);
		Assert.True(client.JsonOptions.PropertyNameCaseInsensitive);
	}
}

public class when_there_are_no_named_clients
{
	[Fact]
	public void client_uses_global_options()
	{
		// Arrange
		// AddHttpClient() is not called here, because AddRqlite() must register everything the factory needs - #111
		var config = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["Rqlite:BaseAddress"] = "http://db:4001",
				["Rqlite:IncludeTimings"] = "true",
				["Rqlite:TimeoutInSeconds"] = "5"
			})
			.Build();
		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(config);
		_ = services.AddRqlite();
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IRqliteClientFactory>().CreateClient();

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Equal("http://db:4001/", client.HttpClient.BaseAddress!.AbsoluteUri);
		Assert.Equal(TimeSpan.FromSeconds(5), client.HttpClient.Timeout);
		Assert.Contains("timings", client.ExecuteUri().QueryVars.AllKeys);
	}
}

public class when_client_has_auth_string
{
	[Theory]
	[InlineData("bob:secret1", "Ym9iOnNlY3JldDE=")]
	[InlineData("bob2:secret1", "Ym9iMjpzZWNyZXQx")]
	public void sends_basic_authorization_header(string authString, string encoded)
	{
		// Arrange
		// without a scheme, padded base64 throws and unpadded base64 is taken as the scheme, so test both - #110
		var name = Rnd.Str;
		var config = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>
			{
				[$"Rqlite:Clients:{name}:AuthString"] = authString
			})
			.Build();
		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(config);
		_ = services.AddRqlite();
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IRqliteClientFactory>().CreateClient(name);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		var header = client.HttpClient.DefaultRequestHeaders.Authorization;
		Assert.NotNull(header);
		Assert.Equal("Basic", header.Scheme);
		Assert.Equal(encoded, header.Parameter);
	}
}

public class when_client_is_added_in_code
{
	[Fact]
	public void client_has_its_base_address()
	{
		// Arrange
		// Configure() is called after AddRqlite(), so clients can't be read when registering services - #116
		var name = Rnd.Str;
		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
		_ = services.AddRqlite();
		_ = services.Configure<RqliteOptions>(opt => opt.Clients.Add(name, new() { BaseAddress = "http://db:4001" }));
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IRqliteClientFactory>().CreateClient(name);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Equal("http://db:4001/", client.HttpClient.BaseAddress?.AbsoluteUri);
	}
}

public class when_configuration_is_registered_as_a_factory
{
	// The host registers IConfiguration as a factory, so any provider built from the services owns it, and disposes
	// it when the provider is disposed: AddRqlite() must not build a temporary provider - #116
	private static ServiceCollection GetServices(IConfiguration config)
	{
		var services = new ServiceCollection();
		_ = services.AddSingleton(_ => config);
		return services;
	}

	[Fact]
	public void configuration_still_reloads()
	{
		// Arrange
		var source = new ReloadableSource();
		using var config = new ConfigurationManager();
		_ = ((IConfigurationBuilder)config).Add(source);
		_ = GetServices(config).AddRqlite();
		var reloaded = false;
		using var registration = ((IConfiguration)config).GetReloadToken().RegisterChangeCallback(_ => reloaded = true, null);

		// Act
		source.Reload();

		// Assert
		Assert.True(reloaded);
	}

	[Fact]
	public void sources_can_still_be_added()
	{
		// Arrange
		var (key, value) = (Rnd.Str, Rnd.Str);
		using var config = new ConfigurationManager();
		_ = GetServices(config).AddRqlite();

		// Act
		_ = config.AddInMemoryCollection(new Dictionary<string, string?> { [key] = value });

		// Assert
		Assert.Equal(value, config[key]);
	}

	// Raises the same event as appsettings.json does when it changes, without needing a file or another package.
	private sealed class ReloadableSource : ConfigurationProvider, IConfigurationSource
	{
		public IConfigurationProvider Build(IConfigurationBuilder builder) =>
			this;

		public void Reload() =>
			OnReload();
	}
}
