// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;

namespace Rqlite.Client.RqliteClientTests.CaseSensitiveTests;

// If the client's own response types rely on PropertyNameCaseInsensitive, an app that turns it off reads nothing from
// rqlite's response, so a failed write returns OK (#151). Strict is case sensitive, and new() is less strict than it is.
public class when_options_are_case_sensitive : RqliteClientTests
{
	private static (RqliteClient, Vars) Setup(string json) =>
		Setup(
			content: new StringContent(json),
			jsonOptions: new(JsonSerializerOptions.Strict)
		);

	[Fact]
	public async Task ExecuteAsync_returns_failure_for_error_in_result()
	{
		// Arrange
		var error = Rnd.Str;
		var (client, _) = Setup($$"""{"results":[{"error":"{{error}}"}]}""");

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure("Errors: {errors}.", $"[0, {error}]");
	}

	[Fact]
	public async Task ExecuteAsync_returns_failure_for_error_in_whole_request()
	{
		// Arrange
		var error = Rnd.Str;
		var (client, _) = Setup($$"""{"results":[],"error":"{{error}}"}""");

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure("Errors: {errors}.", error);
	}

	[Fact]
	public async Task ExecuteAsync_returns_result()
	{
		// Arrange
		var (client, _) = Setup("""{"results":[{"last_insert_id":3,"rows_affected":1,"time":0.01}],"time":0.02}""");

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var single = Assert.Single(result.AssertOk());
		Assert.Equal(3, single.LastInsertId);
		Assert.Equal(1, single.RowsAffected);
	}

	[Fact]
	public async Task GetScalarAsync_returns_value()
	{
		// Arrange
		var (client, _) = Setup("""{"results":[{"columns":["1"],"types":["integer"],"values":[[1]]}]}""");

		// Act
		var result = await client.GetScalarAsync<int>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(1, result.AssertOk());
	}

	[Fact]
	public async Task QueryAsync_returns_rows()
	{
		// Arrange
		var (client, _) = Setup("""{"results":[{"types":{"Id":"integer"},"rows":[{"Id":1}]}]}""");

		// Act
		var result = await client.QueryAsync<Row>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(new(1), Assert.Single(result.AssertOk()));
	}

	[Fact]
	public async Task GetStatusAsync_returns_status()
	{
		// Arrange
		var (client, _) = Setup(
			"""
			{
				"build": {"version":"v9"},
				"http": {"auth":"disabled","bind_addr":"[::]:4001","tls":{"enabled":"false"}},
				"node": {"uptime":"1s"},
				"store": {"dir_size":2}
			}
			"""
		);

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(
			new(new("v9"), new("disabled", "[::]:4001", new("false")), new("1s"), new(2)),
			result.AssertSome()
		);
	}

	private sealed record class Row(int Id);
}
