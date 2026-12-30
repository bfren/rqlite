// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Reflection;

namespace Rqlite.Client.RqliteClientTests.TwoStringsTests;

public class when_strings_are_separate_arguments
{
	// Don't remove these overloads as dead code: without them, C# picks 'params string[]' when a string is passed as a
	// parameter, and rqlite runs that string as its own SQL statement. A build can't contain a call that doesn't
	// compile, so this checks for the overloads that stop it compiling (#120).
	[Theory]
	[InlineData(typeof(IRqliteClient), nameof(RqliteClient.ExecuteAsync), typeof(string), typeof(string))]
	[InlineData(typeof(IRqliteClient), nameof(RqliteClient.ExecuteAsync), typeof(bool), typeof(string), typeof(string))]
	[InlineData(typeof(IRqliteClient), nameof(RqliteClient.QueryAsync), typeof(string), typeof(string))]
	[InlineData(typeof(RqliteClient), nameof(RqliteClient.ExecuteAsync), typeof(string), typeof(string))]
	[InlineData(typeof(RqliteClient), nameof(RqliteClient.ExecuteAsync), typeof(bool), typeof(string), typeof(string))]
	[InlineData(typeof(RqliteClient), nameof(RqliteClient.QueryAsync), typeof(string), typeof(string))]
	public void does_not_compile(Type client, string name, params Type[] parameters)
	{
		// Arrange
		var overload = Assert.Single(client.GetMethods(), m =>
			m.Name == name && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters)
		);

		// Act
		var result = overload.GetCustomAttribute<ObsoleteAttribute>();

		// Assert
		Assert.True(result?.IsError);
	}
}

public class when_strings_are_in_an_array : RqliteClientTests
{
	// Called through the interface, as apps do (#120)
	private static async Task SendsBoth(Func<IRqliteClient, string, string, Task> send)
	{
		// Arrange
		var (client, v) = Setup();
		var s0 = Rnd.Str;
		var s1 = Rnd.Str;
		var expected = Json(new[] { s0, s1 });

		// Act
		await send(client, s0, s1);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	[Fact]
	public Task ExecuteAsync_sends_both_statements() =>
		SendsBoth((client, s0, s1) => client.ExecuteAsync([s0, s1]));

	[Fact]
	public Task ExecuteAsync_with_asSingleTransaction_sends_both_statements() =>
		SendsBoth((client, s0, s1) => client.ExecuteAsync(Rnd.Flip, [s0, s1]));

	[Fact]
	public Task QueryAsync_sends_both_statements() =>
		SendsBoth((client, s0, s1) => client.QueryAsync<int>([s0, s1]));
}

public class when_second_string_is_named_param : RqliteClientTests
{
	// These calls were always safe, so the overloads that don't compile must not have an argument called 'param':
	// if one does, these calls pick it and this project stops compiling (#120)
	private static async Task SendsParameter(Func<IRqliteClient, string, string, Task> send)
	{
		// Arrange
		var (client, v) = Setup();
		var sql = Rnd.Str;
		var text = Rnd.Str;
		var expected = Json(new[] { new[] { sql, text } });

		// Act
		await send(client, sql, text);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	[Fact]
	public Task ExecuteAsync_sends_text_as_parameter() =>
		SendsParameter((client, sql, text) => client.ExecuteAsync(sql, param: text));

	[Fact]
	public Task QueryAsync_sends_text_as_parameter() =>
		SendsParameter((client, sql, text) => client.QueryAsync<int>(sql, param: text));
}
