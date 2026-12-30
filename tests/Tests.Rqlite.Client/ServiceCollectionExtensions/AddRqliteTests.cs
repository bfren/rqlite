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
