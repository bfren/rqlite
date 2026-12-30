// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Client.RqliteClientTests.ConstructorTests;

public class when_includeTimings_is_true : RqliteClientTests
{
	[Fact]
	public void ExecuteUri_QueryVars_includes_timings()
	{
		// Arrange
		var (client, v) = Setup(true);

		// Act

		// Assert
		Assert.Contains("timings", client.ExecuteUri().QueryVars);
	}

	[Fact]
	public void QueryUri_QueryVars_includes_timings()
	{
		// Arrange
		var (client, v) = Setup(true);

		// Act

		// Assert
		Assert.Contains("timings", client.QueryUri().QueryVars);
	}
}


public class when_includeTimings_is_false : RqliteClientTests
{
	[Fact]
	public void ExecuteUri_QueryVars_does_not_include_timings()
	{
		// Arrange
		var (client, v) = Setup(false);

		// Act

		// Assert
		Assert.DoesNotContain("timings", client.ExecuteUri().QueryVars);
	}

	[Fact]
	public void QueryUri_QueryVars_does_not_include_timings()
	{
		// Arrange
		var (client, v) = Setup(false);

		// Act

		// Assert
		Assert.DoesNotContain("timings", client.QueryUri().QueryVars);
	}
}

public class when_HttpClient_has_no_base_address : RqliteClientTests
{
	[Fact]
	public void leaves_it_unset()
	{
		// Arrange
		var (_, v) = Setup();
		using var httpClient = new HttpClient();

		// Act
		using var client = new RqliteClient(httpClient, Helpers.JsonOptions, v.IncludeTimings, v.Logger);

		// Assert
		Assert.Null(client.HttpClient.BaseAddress);
	}
}

public class when_HttpClient_has_sent_a_request : RqliteClientTests
{
	// Setting BaseAddress then throws, even to the same value, so it mustn't be set when it needs no slash (#121)
	[Fact]
	public async Task does_not_set_base_address()
	{
		// Arrange
		var (first, v) = Setup();
		_ = await first.GetStatusAsync(TestContext.Current.CancellationToken);

		// Act
		var result = Record.Exception(
			() => new RqliteClient(v.HttpClient, Helpers.JsonOptions, v.IncludeTimings, v.Logger)
		);

		// Assert
		Assert.Null(result);
	}
}
