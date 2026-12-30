// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client.RqliteClientTests.BooleanTests;

// SQLite has no boolean type: rqlite sends true or false for a column declared BOOLEAN, but 1 or 0 for an expression,
// such as SELECT EXISTS(...) (#147)
public class when_value_is_a_boolean : RqliteClientTests
{
	[Theory]
	[InlineData("1", true)]
	[InlineData("0", false)]
	[InlineData("true", true)]
	[InlineData("false", false)]
	public async Task GetScalarAsync_reads_it(string value, bool expected)
	{
		// Arrange
		var (client, _) = Setup(content: Scalar(value));

		// Act
		var result = await client.GetScalarAsync<bool>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(expected, result.AssertOk());
	}

	[Fact]
	public async Task GetScalarAsync_reads_nullable()
	{
		// Arrange
		var (client, _) = Setup(content: Scalar("1"));

		// Act
		var result = await client.GetScalarAsync<bool?>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.True(result.AssertOk());
	}

	[Fact]
	public async Task GetScalarAsync_reads_Maybe()
	{
		// Arrange
		var (client, _) = Setup(content: Scalar("1"));

		// Act
		var result = await client.GetScalarAsync<Maybe<bool>>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.True(result.AssertOk().AssertSome());
	}

	[Fact]
	public async Task QueryAsync_reads_properties()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent(
			"""{"results":[{"rows":[{"a":1,"b":null},{"a":false,"b":0},{"a":true,"b":true}]}]}"""
		));

		// Act
		var result = await client.QueryAsync<Row>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal([new(true, null), new(false, false), new(true, true)], result.AssertOk());
	}

	private sealed record class Row(bool A, bool? B);
}

public class when_value_is_not_a_boolean : RqliteClientTests
{
	[Theory]
	[InlineData("2")]
	[InlineData("-1")]
	[InlineData("1.5")]
	[InlineData("99999999999")]
	[InlineData("\"true\"")]
	[InlineData("\"1\"")]
	public async Task GetScalarAsync_returns_failure_with_exception(string value)
	{
		// Arrange
		var (client, _) = Setup(content: Scalar(value));

		// Act
		var result = await client.GetScalarAsync<bool>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure("Exception while getting scalar.");
		_ = Assert.IsType<JsonException>(failure.Exception);
	}

	[Fact]
	public async Task GetScalarAsync_returns_failure_for_NULL()
	{
		// Arrange
		var (client, _) = Setup(content: Scalar("null"));

		// Act
		var result = await client.GetScalarAsync<bool>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure("The value received was NULL.");
	}
}

public class when_param_is_a_boolean : RqliteClientTests
{
	[Theory]
	[InlineData(true, "true")]
	[InlineData(false, "false")]
	public async Task sends_true_or_false(bool active, string json)
	{
		// Arrange
		var (client, v) = Setup();

		// Act
		_ = await client.ExecuteAsync("SQL", new { active }, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => $$"""[["SQL",{"active":{{json}}}]]""" == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}
}

// the default converter comes first in the list, so it has to give way, or an app's own would stop being used (#147)
public class when_app_adds_its_own_converter : RqliteClientTests
{
	[Fact]
	public async Task converter_is_used()
	{
		// Arrange
		var opt = new RqliteOptions();
		opt.JsonOptions.Converters.Add(new YesNoConverter());
		var (client, _) = Setup(content: Scalar("\"yes\""), jsonOptions: opt.JsonOptions);

		// Act
		var result = await client.GetScalarAsync<bool>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.True(result.AssertOk());
	}

	private sealed class YesNoConverter : JsonConverter<bool>
	{
		public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
			reader.GetString() == "yes";

		public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
			writer.WriteStringValue(value ? "yes" : "no");
	}
}
