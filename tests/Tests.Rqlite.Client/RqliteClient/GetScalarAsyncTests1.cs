// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client.RqliteClientTests.GetScalarAsyncTests;

public class with_query : RqliteClientTests
{
	[Fact]
	public async Task passes_query_as_array()
	{
		// Arrange
		var (client, v) = Setup();
		var query = Rnd.Str;
		var expected = Json(new[] { query });

		// Act
		_ = await client.GetScalarAsync<int>(query, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}
}

public class with_parameterised_query : RqliteClientTests
{
	[Fact]
	public async Task passes_query_and_param_as_array()
	{
		// Arrange
		var (client, v) = Setup();
		var query = Rnd.Str;
		var param = Rnd.Guid;
		var expected = Json(new[] { new object[] { query, param } });

		// Act
		_ = await client.GetScalarAsync<int>(query, param, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}
}

public class with_param_that_cannot_be_serialised : RqliteClientTests
{
	[Fact]
	public async Task returns_failure_with_exception()
	{
		// Arrange
		var (client, _) = Setup();

		// Act
		var result = await client.GetScalarAsync<int>(
			Rnd.Str, new { x = double.NaN }, TestContext.Current.CancellationToken
		);

		// Assert
		var failure = result.AssertFailure("Exception while getting scalar.");
		_ = Assert.IsType<ArgumentException>(failure.Exception);
	}
}

public class when_single_value_is_null : RqliteClientTests
{
	// what rqlite sends for SELECT MAX(age) on an empty table
	private const string OneNull =
		"""{"results":[{"columns":["MAX(age)"],"types":["integer"],"values":[[null]]}]}""";

	[Fact]
	public Task string_returns_failure() =>
		ReturnsFailure<string>();

	[Fact]
	public Task nullable_int_returns_failure() =>
		ReturnsFailure<int?>();

	// not a JsonException, which is as misleading as the wrong number of values (#122)
	[Fact]
	public Task int_returns_failure() =>
		ReturnsFailure<int>();

	private static async Task ReturnsFailure<T>()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(OneNull));

		// Act
		var result = await client.GetScalarAsync<T>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure("The value received was NULL.");
	}

	// types that can hold a NULL get it, so there is a way to read a value that may be NULL (#122)
	[Fact]
	public Task Maybe_string_returns_None() =>
		ReturnsNone<string>();

	[Fact]
	public Task Maybe_int_returns_None() =>
		ReturnsNone<int>();

	private static async Task ReturnsNone<T>()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(OneNull));

		// Act
		var result = await client.GetScalarAsync<Maybe<T>>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		result.AssertOk().AssertNone();
	}

	[Fact]
	public async Task converter_that_handles_null_is_used()
	{
		// Arrange
		var options = new JsonSerializerOptions(Helpers.JsonOptions) { Converters = { new NullAsMinusOneConverter() } };
		var (client, _) = Setup(content: new StringContent(OneNull), jsonOptions: options);

		// Act
		var result = await client.GetScalarAsync<int>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(-1, result.AssertOk());
	}

	private sealed class NullAsMinusOneConverter : JsonConverter<int>
	{
		public override bool HandleNull =>
			true;

		public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
			reader.TokenType == JsonTokenType.Null ? -1 : reader.GetInt32();

		public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) =>
			writer.WriteNumberValue(value);
	}
}

public class when_there_is_not_exactly_one_value : RqliteClientTests
{
	// rqlite leaves out 'values' when a query has no rows
	public static TheoryData<string> Responses =>
	[
		"""{"results":[{"columns":["NULL","NULL"],"types":["",""],"values":[[null,null]]}]}""",
		"""{"results":[{"columns":["age"],"types":["integer"]}]}""",
	];

	[Theory]
	[MemberData(nameof(Responses))]
	public Task string_returns_failure(string json) =>
		ReturnsFailure<string>(json);

	[Theory]
	[MemberData(nameof(Responses))]
	public Task int_returns_failure(string json) =>
		ReturnsFailure<int>(json);

	private static async Task ReturnsFailure<T>(string json)
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.GetScalarAsync<T>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure("Zero or multiple values received - required exactly one.");
	}
}

public class when_value_cannot_be_converted : RqliteClientTests
{
	[Fact]
	public async Task returns_failure_with_exception()
	{
		// Arrange
		var json = """{"results":[{"columns":["name"],"types":["text"],"values":[["abc"]]}]}""";
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.GetScalarAsync<int>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure("Exception while getting scalar.");
		_ = Assert.IsType<JsonException>(failure.Exception);
	}
}
