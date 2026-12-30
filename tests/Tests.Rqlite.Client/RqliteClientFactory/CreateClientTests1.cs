// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;
using Rqlite.Client.Exceptions;

namespace Rqlite.Client.RqliteClientFactoryTests.CreateClientTests;

/// <see cref="RqliteClientFactory.CreateClient(string)"/>

public class when_Clients_does_not_contain_named_client : RqliteClientFactoryTests
{
	public string ClientName { get; set; }

	public Dictionary<string, RqliteOptions.Client> Clients { get; set; }

	public when_Clients_does_not_contain_named_client()
	{
		ClientName = Rnd.Str;
		Clients = new()
		{
			{ Rnd.Str, new() },
			{ Rnd.Str, new() }
		};
	}

	[Fact]
	public void throws_UnknownClientException()
	{
		// Arrange
		var (factory, _) = Setup(new() { DefaultClientName = ClientName, Clients = Clients });

		// Act
		IRqliteClient act0() => factory.CreateClient();
		IRqliteClient act1() => factory.CreateClient(ClientName);

		// Assert
		Assert.Throws<UnknownClientException>(act0);
		Assert.Throws<UnknownClientException>(act1);
	}

	[Fact]
	public void exception_contains_requested_client_name()
	{
		// Arrange
		var (factory, _) = Setup(new() { Clients = Clients });

		// Act
		IRqliteClient act() => factory.CreateClient(ClientName);

		// Assert
		var ex = Assert.Throws<UnknownClientException>(act);
		Assert.Contains(ClientName, ex.ToString());
	}
}

public class when_Clients_contains_named_client : RqliteClientFactoryTests
{
	public string ClientName { get; set; }

	public Dictionary<string, RqliteOptions.Client> Clients { get; set; }

	public Dictionary<string, RqliteOptions.Client> ClientsWithIncludeTimings { get; set; }

	public when_Clients_contains_named_client()
	{
		ClientName = Rnd.Str;
		Clients = new()
		{
			{ ClientName, new() }
		};
		ClientsWithIncludeTimings = new()
		{
			{ ClientName, new(){ IncludeTimings = false } }
		};
	}

	[Fact]
	public void calls_HttpClientFactory_CreateClient()
	{
		// Arrange
		var (factory, v) = Setup(new() { Clients = Clients });

		// Act
		_ = factory.CreateClient(ClientName);

		// Assert
		v.HttpClientFactory.Received().CreateClient(ClientName);
	}

	[Fact]
	public void uses_global_options()
	{
		// Arrange
		// values that differ from the defaults, so a client built from the defaults fails - #116
		var (factory, v) = Setup(new() { Clients = Clients, BaseAddress = "http://db:4001", TimeoutInSeconds = 5 });

		// Act
		var result = factory.CreateClient(ClientName);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Equal($"{v.Options.BaseAddress}/", client.HttpClient.BaseAddress?.AbsoluteUri);
		Assert.Equal(TimeSpan.FromSeconds(v.Options.TimeoutInSeconds), client.HttpClient.Timeout);
		Assert.Null(client.HttpClient.DefaultRequestHeaders.Authorization);
	}

	[Fact]
	public void client_options_override_global_options()
	{
		// Arrange
		var clientOptions = new RqliteOptions.Client { BaseAddress = "http://client:4001", TimeoutInSeconds = 10 };
		var (factory, _) = Setup(new()
		{
			Clients = new() { { ClientName, clientOptions } },
			BaseAddress = "http://db:4001",
			TimeoutInSeconds = 5
		});

		// Act
		var result = factory.CreateClient(ClientName);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Equal($"{clientOptions.BaseAddress}/", client.HttpClient.BaseAddress?.AbsoluteUri);
		Assert.Equal(TimeSpan.FromSeconds(10), client.HttpClient.Timeout);
	}

	[Fact]
	public void uses_http_version_2()
	{
		// Arrange
		var (factory, _) = Setup(new() { Clients = Clients });

		// Act
		var result = factory.CreateClient(ClientName);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Equal(HttpVersion.Version20, client.HttpClient.DefaultRequestVersion);
	}

	[Fact]
	public void uses_global_IncludeTimings()
	{
		// Arrange
		var (factory, _) = Setup(new() { Clients = Clients, IncludeTimings = true });

		// Act
		var result = factory.CreateClient(ClientName);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		var single = Assert.Single(client.ExecuteUri().QueryVars.AllKeys);
		Assert.Equal("timings", single);
	}

	[Fact]
	public void client_IncludeTimings_overrides_global_IncludeTimings()
	{
		// Arrange
		var (factory, _) = Setup(new() { Clients = ClientsWithIncludeTimings, IncludeTimings = true });

		// Act
		var result = factory.CreateClient(ClientName);

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Empty(client.ExecuteUri().QueryVars.AllKeys);
	}

	[Fact]
	public void returns_RqliteClient()
	{
		// Arrange
		var (factory, _) = Setup(new() { Clients = Clients });

		// Act
		var result = factory.CreateClient(ClientName);

		// Assert
		Assert.IsType<RqliteClient>(result);
	}
}
