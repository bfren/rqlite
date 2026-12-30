// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client.RqliteClientTests.QueryAsyncTests;

public class with_commands_as_string_params : RqliteClientTests
{
	[Fact]
	public async Task passes_commands_without_modification()
	{
		// Arrange
		var (client, v) = Setup();
		var queries = new[] { Rnd.Str, Rnd.Str };
		var expected = Json(queries);

		// Act
		_ = await WithoutToken(() => client.QueryAsync<int>(queries));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task does_not_add_transaction_to_QueryVars()
	{
		// Arrange
		var (client, v) = Setup();
		var queries = new[] { Rnd.Str, Rnd.Str };

		// Act
		_ = await WithoutToken(() => client.QueryAsync<int>(queries));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => !m.RequestUri!.OriginalString.Contains("transaction")
		), Arg.Any<CancellationToken>());
	}
}

public class with_parameterised_command : RqliteClientTests
{
	[Fact]
	public async Task passes_command_as_object_array()
	{
		// Arrange
		var (client, v) = Setup();
		var command = Rnd.Str;
		var param = Rnd.Guid;
		var expected = Json(new[] { new object[] { command, param } });

		// Act
		_ = await client.QueryAsync<int>(command, param, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}
}

public class with_parameterised_commands_as_tuple_params : RqliteClientTests
{
	[Fact]
	public async Task passes_commands_as_object_array()
	{
		// Arrange
		var (client, v) = Setup();
		var c0 = Rnd.Str;
		var v0 = Rnd.Guid;
		var c1 = Rnd.Str;
		var v1 = Rnd.DateTime;
		var expected = Json(new[] { new object[] { c0, v0 }, [c1, v1] });

		// Act
		_ = await WithoutToken(() => client.QueryAsync<int>((c0, v0), (c1, v1)));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task does_not_add_transaction_to_QueryVars()
	{
		// Arrange
		var (client, v) = Setup();

		// Act
		_ = await WithoutToken(() => client.QueryAsync<int>((Rnd.Str, Rnd.Guid), (Rnd.Str, Rnd.Double)));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => !m.RequestUri!.OriginalString.Contains("transaction")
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
		var result = await client.QueryAsync<int>(
			Rnd.Str, new { x = double.NaN }, TestContext.Current.CancellationToken
		);

		// Assert
		var failure = result.AssertFailure("Exception while executing queries.");
		_ = Assert.IsType<ArgumentException>(failure.Exception);
	}
}

public class when_JsonOptions_disallows_unmapped_members : RqliteClientTests
{
	private static JsonSerializerOptions Strict =>
		new(Helpers.JsonOptions) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

	// rqlite sends 'types' with every associative result, and the client doesn't read it (#127)
	[Fact]
	public async Task ignores_types_sent_by_rqlite()
	{
		// Arrange
		var expected = new Response(Rnd.Guid, Rnd.Int);
		var json = $$"""{"results":[{"types":{"foo":"text","bar":"integer"},"rows":[{{Json(expected)}}]}]}""";
		var (client, _) = Setup(content: new StringContent(json), jsonOptions: Strict);

		// Act
		var result = await client.QueryAsync<Response>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var single = Assert.Single(result.AssertOk());
		Assert.Equal(expected, single);
	}

	// only rqlite's own wrapper ignores them, so the app's setting still applies to its models
	[Fact]
	public async Task returns_failure_when_row_has_unmapped_column()
	{
		// Arrange
		var json = $$"""{"results":[{"rows":[{"foo":"{{Rnd.Guid}}","bar":1,"baz":2}]}]}""";
		var (client, _) = Setup(content: new StringContent(json), jsonOptions: Strict);

		// Act
		var result = await client.QueryAsync<Response>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var ex = Assert.IsType<JsonException>(result.AssertFailure().Exception);
		Assert.Contains("'baz'", ex.Message);
	}
}
