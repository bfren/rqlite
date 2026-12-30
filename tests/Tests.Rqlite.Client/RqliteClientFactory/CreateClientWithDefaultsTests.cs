// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Client.RqliteClientFactoryTests.CreateClientWithDefaultTests;

/// <see cref="RqliteClientFactory.CreateClientWithDefaults"/>

public class when_called : RqliteClientFactoryTests
{
	[Fact]
	public void ignores_global_options()
	{
		// Arrange
		// this is the only way to get a client without any configured values - #111
		var defaults = new RqliteOptions();
		var (factory, _) = Setup(new()
		{
			BaseAddress = "http://db:4001",
			IncludeTimings = true,
			TimeoutInSeconds = 5
		});

		// Act
		var result = factory.CreateClientWithDefaults();

		// Assert
		var client = Assert.IsType<RqliteClient>(result);
		Assert.Equal($"{defaults.BaseAddress}/", client.HttpClient.BaseAddress!.AbsoluteUri);
		Assert.Equal(TimeSpan.FromSeconds(defaults.TimeoutInSeconds), client.HttpClient.Timeout);
		Assert.Empty(client.ExecuteUri().QueryVars.AllKeys);
	}
}
