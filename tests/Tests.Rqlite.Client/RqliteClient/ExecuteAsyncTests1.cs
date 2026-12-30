// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Client.RqliteClientTests.ExecuteAsyncTests;

public class with_commands_as_string_params : RqliteClientTests
{
	[Fact]
	public async Task passes_commands_without_modification()
	{
		// Arrange
		var (client, v) = Setup();
		var commands = new[] { Rnd.Str, Rnd.Str };
		var expected = Json(commands);

		// Act
		_ = await WithoutToken(() => client.ExecuteAsync(commands));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task adds_transaction_to_QueryVars()
	{
		// Arrange
		var (client, v) = Setup();
		var commands = new[] { Rnd.Str, Rnd.Str };

		// Act
		_ = await WithoutToken(() => client.ExecuteAsync(commands));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => m.RequestUri!.OriginalString.Contains("transaction")
		), Arg.Any<CancellationToken>());
	}

	public class and_asSingleTransaction
	{
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public async Task passes_asSingleTransaction_value(bool asTransaction)
		{
			// Arrange
			var (client, v) = Setup();
			var commands = new[] { Rnd.Str, Rnd.Str };

			// Act
			_ = await WithoutToken(() => client.ExecuteAsync(asTransaction, commands));

			// Assert
			await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
				m => asTransaction == m.RequestUri!.OriginalString.Contains("transaction")
			), Arg.Any<CancellationToken>());
		}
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
		_ = await client.ExecuteAsync(command, param, TestContext.Current.CancellationToken);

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
		_ = await WithoutToken(() => client.ExecuteAsync((c0, v0), (c1, v1)));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => expected == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	// Adding parameters to a batch must not remove its all-or-nothing behaviour,
	// so this has the same default as the string overload (#118).
	[Fact]
	public async Task adds_transaction_to_QueryVars()
	{
		// Arrange
		var (client, v) = Setup();

		// Act
		_ = await WithoutToken(() => client.ExecuteAsync((Rnd.Str, Rnd.Guid), (Rnd.Str, Rnd.Double)));

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => m.RequestUri!.OriginalString.Contains("transaction")
		), Arg.Any<CancellationToken>());
	}

	public class and_asSingleTransaction
	{
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public async Task passes_asSingleTransaction_value(bool asTransaction)
		{
			// Arrange
			var (client, v) = Setup();

			// Act
			_ = await WithoutToken(() =>
				client.ExecuteAsync(asTransaction, (Rnd.Str, Rnd.Guid), (Rnd.Str, Rnd.Double))
			);

			// Assert
			await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
				m => asTransaction == m.RequestUri!.OriginalString.Contains("transaction")
			), Arg.Any<CancellationToken>());
		}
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
		var result = await client.ExecuteAsync(Rnd.Str, new { x = double.NaN }, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure("Exception while executing commands.");
		_ = Assert.IsType<ArgumentException>(failure.Exception);
	}
}
