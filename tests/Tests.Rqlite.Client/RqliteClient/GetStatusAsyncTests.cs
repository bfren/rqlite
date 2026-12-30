// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;
using Microsoft.Extensions.Logging;
using NSubstitute.ExceptionExtensions;

namespace Rqlite.Client.RqliteClientTests.GetStatusAsyncTests;

public class when_called : RqliteClientTests
{
	[Fact]
	public async Task requests_status()
	{
		// Arrange
		var (client, v) = Setup();

		// Act
		_ = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(m =>
			m.Method == HttpMethod.Get
			&& m.RequestUri!.PathAndQuery.Contains("/status")
		), Arg.Any<CancellationToken>());
	}
}

public class when_response_is_not_successful : RqliteClientTests
{
	[Fact]
	public async Task returns_none()
	{
		// Arrange
		var (client, _) = Setup(status: HttpStatusCode.ServiceUnavailable);

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		result.AssertNone();
	}
}

public class when_response_is_invalid_json : RqliteClientTests
{
	[Fact]
	public async Task returns_none()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent("{This is invalid JSON.}"));

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		result.AssertNone();
	}
}

public class when_connection_fails : RqliteClientTests
{
	[Fact]
	public async Task returns_none()
	{
		// Arrange
		var (client, v) = Setup();
		v.HttpMessageHandler.HandleAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
			.ThrowsAsync(new HttpRequestException(Rnd.Str));

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		result.AssertNone();
	}

	[Fact]
	public async Task logs_exception_once()
	{
		// Arrange
		var (client, v) = Setup();
		var exception = new HttpRequestException(Rnd.Str);
		v.HttpMessageHandler.HandleAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
			.ThrowsAsync(exception);

		// Act
		_ = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		v.Logger.Received(1).Log(LogLevel.Error, Arg.Any<string>(), Arg.Any<Exception?>());
		v.Logger.Received(1).Log(LogLevel.Error, "Exception while executing request.", exception);
	}
}

public class when_request_times_out : RqliteClientTests
{
	// HttpClient reports a timeout as a cancellation, so that has to give None too (#119)
	[Fact]
	public async Task returns_none()
	{
		// Arrange
		var (client, v) = Setup();
		v.HttpMessageHandler.HandleAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
			.ThrowsAsync(new TaskCanceledException(Rnd.Str, new TimeoutException()));

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		result.AssertNone();
	}
}

public class when_dir_size_is_over_int_max_value : RqliteClientTests
{
	[Fact]
	public async Task returns_size_in_bytes()
	{
		// Arrange
		var (client, _) = Setup(content: new StringContent("""{"store":{"dir_size":2147483648}}"""));

		// Act
		var result = await client.GetStatusAsync(TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(int.MaxValue + 1L, result.AssertSome().Store.SizeInBytes);
	}
}
