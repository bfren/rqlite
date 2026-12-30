// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Client.RqliteClientTests.CancellationTokenTests;

public class when_cancelled : RqliteClientTests
{
	// HttpClient may link the token to its own, so the handler can't check that it has the same one. Instead, this
	// cancels while the handler is running: if the token wasn't passed on, the request succeeds and the test fails.
	private static async Task<T> CancelWhileSending<T>(Func<IRqliteClient, CancellationToken, Task<T>> call)
	{
		var (client, v) = Setup();
		using var cts = new CancellationTokenSource();
		v.HttpMessageHandler.HandleAsync(default!, default).ReturnsForAnyArgs(async x =>
		{
			await cts.CancelAsync();
			x.Arg<CancellationToken>().ThrowIfCancellationRequested();
			return new HttpResponseMessage { Content = Helpers.GetStatusHttpContent() };
		});

		return await call(client, cts.Token);
	}

	// Errors at request time are failures, so cancelling returns one instead of throwing (#124)
	private static async Task ReturnsCancelled<T>(Func<IRqliteClient, CancellationToken, Task<Result<T>>> call)
	{
		// Arrange

		// Act
		var result = await CancelWhileSending(call);

		// Assert
		Assert.Equal(FailureKind.Cancelled, result.AssertFailure().Kind);
	}

	private static async Task ReturnsNone<T>(Func<IRqliteClient, CancellationToken, Task<Maybe<T>>> call)
	{
		// Arrange

		// Act
		var result = await CancelWhileSending(call);

		// Assert
		result.AssertNone();
	}

	[Fact]
	public Task ExecuteAsync_with_command_returns_failure() =>
		ReturnsCancelled((client, token) => client.ExecuteAsync(Rnd.Str, token));

	[Fact]
	public Task ExecuteAsync_with_commands_returns_failure() =>
		ReturnsCancelled((client, token) => client.ExecuteAsync([Rnd.Str, Rnd.Str], token));

	[Fact]
	public Task ExecuteAsync_with_asSingleTransaction_and_commands_returns_failure() =>
		ReturnsCancelled((client, token) => client.ExecuteAsync(Rnd.Flip, [Rnd.Str, Rnd.Str], token));

	[Fact]
	public Task ExecuteAsync_with_parameterised_command_returns_failure() =>
		ReturnsCancelled((client, token) => client.ExecuteAsync(Rnd.Str, Rnd.Guid, token));

	[Fact]
	public Task ExecuteAsync_with_parameterised_commands_returns_failure() =>
		ReturnsCancelled((client, token) => client.ExecuteAsync([(Rnd.Str, Rnd.Guid), (Rnd.Str, Rnd.Int)], token));

	[Fact]
	public Task ExecuteAsync_with_asSingleTransaction_and_parameterised_commands_returns_failure() =>
		ReturnsCancelled((client, token) =>
			client.ExecuteAsync(Rnd.Flip, [(Rnd.Str, Rnd.Guid), (Rnd.Str, Rnd.Int)], token)
		);

	[Fact]
	public Task QueryAsync_with_query_returns_failure() =>
		ReturnsCancelled((client, token) => client.QueryAsync<int>(Rnd.Str, token));

	[Fact]
	public Task QueryAsync_with_queries_returns_failure() =>
		ReturnsCancelled((client, token) => client.QueryAsync<int>([Rnd.Str, Rnd.Str], token));

	[Fact]
	public Task QueryAsync_with_parameterised_query_returns_failure() =>
		ReturnsCancelled((client, token) => client.QueryAsync<int>(Rnd.Str, Rnd.Guid, token));

	[Fact]
	public Task QueryAsync_with_parameterised_queries_returns_failure() =>
		ReturnsCancelled((client, token) => client.QueryAsync<int>([(Rnd.Str, Rnd.Guid), (Rnd.Str, Rnd.Int)], token));

	[Fact]
	public Task GetScalarAsync_with_query_returns_failure() =>
		ReturnsCancelled((client, token) => client.GetScalarAsync<int>(Rnd.Str, token));

	[Fact]
	public Task GetScalarAsync_with_parameterised_query_returns_failure() =>
		ReturnsCancelled((client, token) => client.GetScalarAsync<int>(Rnd.Str, Rnd.Guid, token));

	[Fact]
	public Task GetStatusAsync_returns_none() =>
		ReturnsNone((client, token) => client.GetStatusAsync(token));

	[Fact]
	public Task GetVersionAsync_returns_none() =>
		ReturnsNone((client, token) => client.GetVersionAsync(token));
}

public class when_request_times_out : RqliteClientTests
{
	// HttpClient reports a timeout as a cancellation, so this checks that it isn't mistaken for the caller's (#124)
	private static async Task ReturnsTimeout<T>(Func<IRqliteClient, CancellationToken, Task<Result<T>>> call)
	{
		// Arrange
		var (client, v) = Setup();
		v.HttpClient.Timeout = TimeSpan.FromMilliseconds(50);
		v.HttpMessageHandler.HandleAsync(default!, default).ReturnsForAnyArgs(async x =>
		{
			await Task.Delay(Timeout.Infinite, x.Arg<CancellationToken>());
			return new HttpResponseMessage();
		});

		// Act
		var result = await call(client, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(FailureKind.Timeout, result.AssertFailure().Kind);
	}

	[Fact]
	public Task ExecuteAsync_returns_failure() =>
		ReturnsTimeout((client, token) => client.ExecuteAsync(Rnd.Str, token));

	[Fact]
	public Task QueryAsync_returns_failure() =>
		ReturnsTimeout((client, token) => client.QueryAsync<int>(Rnd.Str, token));

	[Fact]
	public Task GetScalarAsync_returns_failure() =>
		ReturnsTimeout((client, token) => client.GetScalarAsync<int>(Rnd.Str, token));
}

public class when_token_follows_sql : RqliteClientTests
{
	private static async Task Sends(object expected, Func<IRqliteClient, CancellationToken, Task> call)
	{
		// Arrange
		var (client, v) = Setup();
		var json = Json(expected);

		// Act
		await call(client, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => json == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}

	// Without the (string, CancellationToken) overloads, these calls pick 'object param', so the token is used as an
	// SQL parameter. It can't be serialised, so nothing is sent (#124).
	private static Task SendsOnlySql(Func<IRqliteClient, string, CancellationToken, Task> call)
	{
		var sql = Rnd.Str;
		return Sends(new[] { sql }, (client, token) => call(client, sql, token));
	}

	[Fact]
	public Task ExecuteAsync_does_not_send_token() =>
		SendsOnlySql((client, sql, token) => client.ExecuteAsync(sql, token));

	[Fact]
	public Task QueryAsync_does_not_send_token() =>
		SendsOnlySql((client, sql, token) => client.QueryAsync<int>(sql, token));

	[Fact]
	public Task GetScalarAsync_does_not_send_token() =>
		SendsOnlySql((client, sql, token) => client.GetScalarAsync<int>(sql, token));

	// Two separate strings don't compile, because the second would be run as SQL (#120), but with a token after them
	// they do, so the second must be sent as a parameter
	private static Task SendsParameter(Func<IRqliteClient, string, string, CancellationToken, Task> call)
	{
		var sql = Rnd.Str;
		var text = Rnd.Str;
		return Sends(new[] { new[] { sql, text } }, (client, token) => call(client, sql, text, token));
	}

	[Fact]
	public Task ExecuteAsync_sends_second_string_as_parameter() =>
		SendsParameter((client, sql, text, token) => client.ExecuteAsync(sql, text, token));

	[Fact]
	public Task QueryAsync_sends_second_string_as_parameter() =>
		SendsParameter((client, sql, text, token) => client.QueryAsync<int>(sql, text, token));
}
