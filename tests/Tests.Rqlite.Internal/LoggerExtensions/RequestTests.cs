// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;
using Microsoft.Extensions.Logging;

namespace Rqlite.Internal.LoggerExtensionsTests.RequestTests;

/// <see cref="LoggerExtensions.Request(ILogger, HttpRequestMessage)"/>

public class when_debug_is_off
{
	[Fact]
	public void does_not_read_content()
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Information);
		var content = new RecordingContent();
		var request = new HttpRequestMessage(HttpMethod.Post, $"http://{Rnd.Str}/") { Content = content };

		// Act
		logger.Request(request);

		// Assert
		// reading copies the whole body, which is wasted on a message that is never written - #125
		Assert.False(content.WasRead);
	}

	private sealed class RecordingContent : HttpContent
	{
		public bool WasRead { get; private set; }

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
		{
			WasRead = true;
			return Task.CompletedTask;
		}

		protected override bool TryComputeLength(out long length)
		{
			length = 0;
			return true;
		}
	}
}

public class when_debug_is_on
{
	[Fact]
	public void logs_content()
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Debug);
		var content = Rnd.Str;
		var uri = $"http://{Rnd.Str.ToLowerInvariant()}/";
		var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(content) };

		// Act
		logger.Request(request);

		// Assert
		logger.Received(1).Log(LogLevel.Debug, $"POST {uri}: {content}");
	}
}

public abstract class LoggerMock(LogLevel minimum) : ILogger
{
	public abstract IDisposable? BeginScope<TState>(TState state) where TState : notnull;

	public bool IsEnabled(LogLevel logLevel) =>
		logLevel >= minimum;

	public void Log<TState>(
		LogLevel logLevel,
		EventId eventId,
		TState state,
		Exception? exception,
		Func<TState, Exception?, string> formatter
	) =>
		Log(logLevel, formatter(state, exception), exception);

	public abstract void Log(LogLevel logLevel, string message, Exception? exception = null);
}
