// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
		// the default options also have a converter for byte arrays - #123
		Assert.Equal([first, second], client.JsonOptions.Converters.OfType<JsonStringEnumConverter>());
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
		Assert.Contains("timings", client.ExecuteUri().QueryVars);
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
		_ = services.AddSingleton<IConfiguration>(config);
		_ = services.AddRqlite();
		using var provider = services.BuildServiceProvider();

		// Act
		using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(name);

		// Assert
		var header = client.DefaultRequestHeaders.Authorization;
		Assert.NotNull(header);
		Assert.Equal("Basic", header.Scheme);
		Assert.Equal(encoded, header.Parameter);
	}
}

public class when_there_are_named_clients
{
	private static string ClientName =>
		"db";

	// global values that differ from the defaults, so a client built from the defaults fails
	private static ServiceCollection GetServices(params (string key, string value)[] clientSettings)
	{
		var settings = new Dictionary<string, string?>
		{
			["Rqlite:BaseAddress"] = "http://global:4001",
			["Rqlite:TimeoutInSeconds"] = "5",
			[$"Rqlite:Clients:{ClientName}:AuthString"] = "bob:secret1"
		};
		foreach (var (key, value) in clientSettings)
		{
			settings[$"Rqlite:Clients:{ClientName}:{key}"] = value;
		}

		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
		return services;
	}

	private static HttpClient GetRqliteHttpClient(ServiceProvider provider)
	{
		var client = provider.GetRequiredService<IRqliteClientFactory>().CreateClient(ClientName);
		return Assert.IsType<RqliteClient>(client).HttpClient;
	}

	[Fact]
	public void client_uses_global_options()
	{
		// Arrange
		using var provider = GetServices().AddRqlite().BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal("http://global:4001/", result.BaseAddress?.AbsoluteUri);
		Assert.Equal(TimeSpan.FromSeconds(5), result.Timeout);
	}

	[Fact]
	public void client_options_override_global_options()
	{
		// Arrange
		using var provider = GetServices(("BaseAddress", "http://client:4001"), ("TimeoutInSeconds", "10"))
			.AddRqlite()
			.BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal("http://client:4001/", result.BaseAddress?.AbsoluteUri);
		Assert.Equal(TimeSpan.FromSeconds(10), result.Timeout);
	}

	[Fact]
	public void client_uses_http_version_2()
	{
		// Arrange
		using var provider = GetServices().AddRqlite().BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal(HttpVersion.Version20, result.DefaultRequestVersion);
	}

	[Fact]
	public void app_settings_for_the_HttpClient_win()
	{
		// Arrange
		// settings are applied when the HttpClient is created, in the order they were registered: applying them in
		// RqliteClientFactory.CreateClient() instead would overwrite what the app sets here - #116
		var services = GetServices().AddRqlite();
		_ = services.AddHttpClient(ClientName, c => c.Timeout = TimeSpan.FromMinutes(5));
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal(TimeSpan.FromMinutes(5), result.Timeout);
		Assert.Equal("http://global:4001/", result.BaseAddress?.AbsoluteUri);
	}

	[Fact]
	public void calling_AddRqlite_again_keeps_app_settings()
	{
		// Arrange
		// a second registration would run after the app's settings and overwrite them - #116
		var services = GetServices().AddRqlite();
		_ = services.AddHttpClient(ClientName, c => c.Timeout = TimeSpan.FromMinutes(5));
		_ = services.AddRqlite();
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal(TimeSpan.FromMinutes(5), result.Timeout);
		Assert.Equal("http://global:4001/", result.BaseAddress?.AbsoluteUri);
		Assert.Equal("Basic Ym9iOnNlY3JldDE=", result.DefaultRequestHeaders.Authorization?.ToString());
	}

	[Fact]
	public void client_settings_override_app_defaults_added_after_AddRqlite()
	{
		// Arrange
		// .NET puts defaults before the first named client it knows about, so AddRqlite() must register its settings
		// as a named client's: otherwise defaults added later run last and overwrite them - #116
		var services = GetServices().AddRqlite();
		_ = services.ConfigureHttpClientDefaults(b => b.ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(100)));
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal(TimeSpan.FromSeconds(5), result.Timeout);
	}

	[Fact]
	public void client_settings_override_app_defaults_added_before_AddRqlite()
	{
		// Arrange
		var services = GetServices();
		_ = services.ConfigureHttpClientDefaults(b => b.ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(100)));
		using var provider = services.AddRqlite().BuildServiceProvider();

		// Act
		using var result = GetRqliteHttpClient(provider);

		// Assert
		Assert.Equal(TimeSpan.FromSeconds(5), result.Timeout);
	}

	[Fact]
	public void HttpClient_from_IHttpClientFactory_has_client_settings()
	{
		// Arrange
		using var provider = GetServices().AddRqlite().BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName);

		// Assert
		Assert.Equal("http://global:4001/", result.BaseAddress?.AbsoluteUri);
		Assert.Equal("Basic Ym9iOnNlY3JldDE=", result.DefaultRequestHeaders.Authorization?.ToString());
	}

	[Theory]
	[InlineData("other")]
	[InlineData("")]
	public void other_HttpClients_are_left_alone(string name)
	{
		// Arrange
		// "" is the unnamed client, which is never an Rqlite client - #134
		using var expected = new HttpClient();
		using var provider = GetServices().AddRqlite().BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IHttpClientFactory>().CreateClient(name);

		// Assert
		Assert.Null(result.BaseAddress);
		Assert.Null(result.DefaultRequestHeaders.Authorization);
		Assert.Equal(expected.Timeout, result.Timeout);
		Assert.Equal(expected.DefaultRequestVersion, result.DefaultRequestVersion);
	}
}

public class when_client_has_empty_name
{
	// "" is also the name of the unnamed HttpClient, so accepting it would give this login to every one of them - #134
	private const string AuthString =
		"bob:secret1";

	private static ServiceCollection GetServices(params (string key, string value)[] settings)
	{
		var config = new ConfigurationBuilder()
			.AddInMemoryCollection(settings.ToDictionary(x => x.key, x => (string?)x.value))
			.Build();
		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(config);
		return services;
	}

	private static void AddClient(IServiceCollection services, string name) =>
		services.Configure<RqliteOptions>(opt => opt.Clients.Add(name, new() { AuthString = AuthString }));

	private static void AssertClearError(OptionsValidationException ex)
	{
		var message = Assert.Single(ex.Failures);
		Assert.Contains("empty name", message);
		Assert.DoesNotContain(AuthString, message);
	}

	[Fact]
	public void throws_if_client_is_added_in_code()
	{
		// Arrange
		var services = GetServices().AddRqlite();
		AddClient(services, "");
		using var provider = services.BuildServiceProvider();

		// Act
		var result = Record.Exception(provider.GetRequiredService<IRqliteClientFactory>);

		// Assert
		AssertClearError(Assert.IsType<OptionsValidationException>(result));
	}

	[Fact]
	public void throws_if_client_is_in_configuration()
	{
		// Arrange
		using var provider = GetServices(("Rqlite:Clients::AuthString", AuthString)).AddRqlite().BuildServiceProvider();

		// Act
		var result = Record.Exception(provider.GetRequiredService<IRqliteClientFactory>);

		// Assert
		AssertClearError(Assert.IsType<OptionsValidationException>(result));
	}

	[Fact]
	public void unnamed_HttpClient_is_not_created()
	{
		// Arrange
		var services = GetServices().AddRqlite();
		AddClient(services, "");
		using var provider = services.BuildServiceProvider();
		var factory = provider.GetRequiredService<IHttpClientFactory>();

		// Act
		var result = Record.Exception(factory.CreateClient);

		// Assert
		AssertClearError(Assert.IsType<OptionsValidationException>(result));
	}

	[Fact]
	public void unnamed_HttpClient_has_no_login_if_validation_is_bypassed()
	{
		// Arrange
		// .NET only validates options it builds itself, so an app's own IOptions can still have an empty name - #134
		var options = new RqliteOptions { Clients = { [""] = new() { AuthString = AuthString } } };
		var services = GetServices().AddRqlite();
		_ = services.AddSingleton(Options.Create(options));
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IHttpClientFactory>().CreateClient();

		// Assert
		Assert.Null(result.BaseAddress);
		Assert.Null(result.DefaultRequestHeaders.Authorization);
	}

	[Fact]
	public void name_made_of_spaces_is_allowed()
	{
		// Arrange
		// only "" is the name of the unnamed HttpClient - #134
		var services = GetServices().AddRqlite();
		AddClient(services, " ");
		using var provider = services.BuildServiceProvider();

		// Act
		using var result = provider.GetRequiredService<IRqliteClientFactory>().CreateClient(" ");

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.NotNull(client.HttpClient.DefaultRequestHeaders.Authorization);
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
