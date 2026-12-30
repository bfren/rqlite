// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client.RqliteClientTests.UnmappedMembersTests;

// An app sets Disallow to check its own types. rqlite sends members the client doesn't read, and new versions add more,
// so the client's own response types have to skip them (#147)
public class when_options_disallow_unmapped_members : RqliteClientTests
{
	private static (RqliteClient, Vars) Setup(string json) =>
		Setup(
			content: new StringContent(json),
			jsonOptions: new(Helpers.JsonOptions) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow }
		);

	[Fact]
	public async Task ExecuteAsync_returns_result()
	{
		// Arrange
		var (client, _) = Setup(
			"""{"results":[{"last_insert_id":3,"rows_affected":1,"time":0.01,"new":1}],"time":0.02,"new":1}"""
		);

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(3, Assert.Single(result.AssertOk()).LastInsertId);
	}

	[Fact]
	public async Task GetScalarAsync_returns_value()
	{
		// Arrange
		var (client, _) = Setup(
			"""{"results":[{"columns":["1"],"types":["integer"],"values":[[1]],"time":0.01}],"time":0.02,"new":1}"""
		);

		// Act
		var result = await client.GetScalarAsync<int>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(1, result.AssertOk());
	}

	[Fact]
	public async Task QueryAsync_returns_rows()
	{
		// Arrange
		var (client, _) = Setup(
			"""{"results":[{"types":{"id":"integer"},"rows":[{"id":1}],"time":0.01}],"time":0.02,"new":1}"""
		);

		// Act
		var result = await client.QueryAsync<Row>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(new(1), Assert.Single(result.AssertOk()));
	}

	[Fact]
	public async Task QueryAsync_still_checks_the_apps_own_type()
	{
		// Arrange
		var (client, _) = Setup("""{"results":[{"types":{},"rows":[{"id":1,"name":"Fred"}]}]}""");

		// Act
		var result = await client.QueryAsync<Row>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure("Exception while executing request.");
		_ = Assert.IsType<JsonException>(failure.Exception);
	}

	[Fact]
	public async Task GetStatusAsync_returns_status()
	{
		// Arrange
		var (client, _) = Setup(
			"""
			{
				"build": {"version":"v9","branch":"master"},
				"http": {"auth":"disabled","bind_addr":"[::]:4001","queue":{},"tls":{"enabled":"false","new":1}},
				"node": {"uptime":"1s","start_time":"now"},
				"os": {"pid":1},
				"store": {"dir_size":2,"raft":{}}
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
