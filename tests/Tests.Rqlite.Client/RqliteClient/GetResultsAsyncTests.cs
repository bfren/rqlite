// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Client.RqliteClientTests.GetResultsAsyncTests;

public class when_request_fails_as_a_whole : RqliteClientTests
{
	private const string Error = "leadership lost while committing log";

	// rqlite sends HTTP 200 with the error beside 'results', which may be empty, null or missing (#117)
	public static TheoryData<string> Responses =>
	[
		$$"""{"results":[],"error":"{{Error}}"}""",
		$$"""{"results":null,"error":"{{Error}}"}""",
		$$"""{"error":"{{Error}}"}""",
	];

	[Theory]
	[MemberData(nameof(Responses))]
	public async Task ExecuteAsync_returns_failure_with_rqlite_error(string json)
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.ExecuteAsync([Rnd.Str, Rnd.Str], TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal($"Errors: {Error}.", result.AssertFailure().ToString());
	}

	[Theory]
	[MemberData(nameof(Responses))]
	public async Task QueryAsync_returns_failure_with_rqlite_error(string json)
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.QueryAsync<Response>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal($"Errors: {Error}.", result.AssertFailure().ToString());
	}

	[Theory]
	[MemberData(nameof(Responses))]
	public async Task GetScalarAsync_returns_failure_with_rqlite_error(string json)
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.GetScalarAsync<int>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal($"Errors: {Error}.", result.AssertFailure().ToString());
	}

	[Fact]
	public async Task keeps_errors_in_results()
	{
		// Arrange
		var json = $$"""{"results":[{"rows_affected":1},{"error":"no such table: foo"}],"error":"{{Error}}"}""";
		var (client, _) = Setup(content: new StringContent(json));
		var expected = $"Errors: {Error}{Environment.NewLine}[1, no such table: foo].";

		// Act
		var result = await client.ExecuteAsync([Rnd.Str, Rnd.Str], TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(expected, result.AssertFailure().ToString());
	}
}

public class when_results_have_identical_errors : RqliteClientTests
{
	private const string Json = """{"results":[{"error":"no such table: foo"},{"error":"no such table: foo"}]}""";

	private static readonly string expected =
		$"Errors: [0, no such table: foo]{Environment.NewLine}[1, no such table: foo].";

	[Fact]
	public async Task ExecuteAsync_returns_failure_with_every_error()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(Json));

		// Act
		var result = await client.ExecuteAsync([Rnd.Str, Rnd.Str], TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(expected, result.AssertFailure().ToString());
	}

	[Fact]
	public async Task QueryAsync_returns_failure_with_every_error()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(Json));

		// Act
		var result = await client.QueryAsync<Response>([Rnd.Str, Rnd.Str], TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(expected, result.AssertFailure().ToString());
	}
}

public class when_results_is_null_without_an_error : RqliteClientTests
{
	[Fact]
	public async Task returns_failure()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent("""{"results":null}"""));

		// Act
		var result = await client.ExecuteAsync([Rnd.Str, Rnd.Str], TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure();
	}
}
