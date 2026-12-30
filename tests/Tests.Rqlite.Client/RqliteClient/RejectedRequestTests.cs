// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;
using Microsoft.Extensions.Logging;

namespace Rqlite.Client.RqliteClientTests.RejectedRequestTests;

public class when_response_has_a_reason : RqliteClientTests
{
	private const string Message = "Request failed with status code {status}: {reason}.";

	// rqlite sends the reason as plain text and ends it with a new line, which isn't part of it (#153)
	private static (RqliteClient, Vars) Setup(HttpStatusCode status, string reason) =>
		Setup(status: status, content: new StringContent(reason + "\n"));

	// What rqlite 10.11.1 sends (#153). The braces in the second mustn't be read as a placeholder.
	public static TheoryData<HttpStatusCode, string> Responses =>
		new()
		{
			{ HttpStatusCode.BadRequest, "unsupported type 300" },
			{ HttpStatusCode.BadRequest, "unsupported type map[string]interface {}" },
			{ HttpStatusCode.BadRequest, "invalid request" },
			{ HttpStatusCode.ServiceUnavailable, "leader not found" }
		};

	[Theory]
	[MemberData(nameof(Responses))]
	public async Task ExecuteAsync_returns_failure_with_status_and_reason(HttpStatusCode status, string reason)
	{
		// Arrange
		var (client, _) = Setup(status, reason);

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure(Message, (int)status, reason);
		Assert.Equal($"Request failed with status code {(int)status}: {reason}.", failure.ToString());
	}

	[Fact]
	public async Task QueryAsync_returns_failure_with_status_and_reason()
	{
		// Arrange
		var reason = Rnd.Str;
		var (client, _) = Setup(HttpStatusCode.BadRequest, reason);

		// Act
		var result = await client.QueryAsync<Response>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure(Message, 400, reason);
	}

	[Fact]
	public async Task GetScalarAsync_returns_failure_with_status_and_reason()
	{
		// Arrange
		var reason = Rnd.Str;
		var (client, _) = Setup(HttpStatusCode.BadRequest, reason);

		// Act
		var result = await client.GetScalarAsync<int>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = result.AssertFailure(Message, 400, reason);
	}

	[Fact]
	public async Task GetStatusAsync_logs_status_and_reason_once_and_returns_none()
	{
		// Arrange
		var reason = Rnd.Str;
		var (client, v) = Setup(HttpStatusCode.InternalServerError, reason);

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		result.AssertNone();
		v.Logger.Received(1).Log(LogLevel.Error, Arg.Any<string>(), Arg.Any<Exception?>());
		v.Logger.Received(1).Log(
			LogLevel.Error,
			$"Error: Request failed with status code 500: {reason}.",
			Arg.Any<HttpRequestException>()
		);
	}

	// An app may already read the status code from the exception (#153)
	[Fact]
	public async Task failure_keeps_exception_with_status_code()
	{
		// Arrange
		var (client, _) = Setup(HttpStatusCode.BadRequest, Rnd.Str);

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure();
		var exception = Assert.IsType<HttpRequestException>(failure.Exception);
		Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
		Assert.Equal(FailureKind.Unexpected, failure.Kind);
	}

	[Fact]
	public async Task logs_reason()
	{
		// Arrange
		var reason = Rnd.Str;
		var (client, v) = Setup(HttpStatusCode.BadRequest, reason);

		// Act
		_ = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		v.Logger.Received(1).Log(LogLevel.Debug, $"Response JSON: {reason}");
	}
}

public class when_response_has_no_reason : RqliteClientTests
{
	// rqlite sends an empty body for a wrong password (#153)
	[Theory]
	[InlineData("")]
	[InlineData("\n")]
	public async Task returns_failure_with_exception_message(string body)
	{
		// Arrange
		var (client, _) = Setup(status: HttpStatusCode.Unauthorized, content: new StringContent(body));

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var failure = result.AssertFailure("Exception while executing request.");
		var exception = Assert.IsType<HttpRequestException>(failure.Exception);
		Assert.Equal(HttpStatusCode.Unauthorized, exception.StatusCode);
	}
}

public class when_response_has_an_unknown_character_set : RqliteClientTests
{
	// .NET can't read windows-1252, which a proxy may use for its error page, unless the app adds it (#153)
	private static StringContent Content()
	{
		var content = new StringContent(Rnd.Str);
		content.Headers.ContentType = new("text/html") { CharSet = "windows-1252" };
		return content;
	}

	[Fact]
	public async Task failure_keeps_exception_with_status_code()
	{
		// Arrange
		var (client, _) = Setup(status: HttpStatusCode.BadGateway, content: Content());

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		var exception = Assert.IsType<HttpRequestException>(result.AssertFailure().Exception);
		Assert.Equal(HttpStatusCode.BadGateway, exception.StatusCode);
	}

	[Fact]
	public async Task successful_response_keeps_the_exception()
	{
		// Arrange
		var (client, _) = Setup(content: Content());

		// Act
		var result = await client.ExecuteAsync(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		_ = Assert.IsType<InvalidOperationException>(result.AssertFailure().Exception);
	}
}
