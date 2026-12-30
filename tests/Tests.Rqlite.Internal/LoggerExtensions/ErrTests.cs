// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using Microsoft.Extensions.Logging;
using Rqlite.Internal.LoggerExtensionsTests.RequestTests;

namespace Rqlite.Internal.LoggerExtensionsTests.ErrTests;

/// <see cref="LoggerExtensions.Err(ILogger, Failure)"/>

public class when_failure_has_an_exception
{
	[Fact]
	public void logs_the_exception()
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Error);
		var exception = new InvalidOperationException(Rnd.Str);

		// Act
		logger.Err(R.Fail(exception));

		// Assert
		logger.Received(1).Log(LogLevel.Error, Arg.Any<string>(), exception);
	}
}

public class when_failure_has_no_exception
{
	[Fact]
	public void logs_the_message()
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Error);
		var message = Rnd.Str;

		// Act
		logger.Err(R.Fail(message));

		// Assert
		logger.Received(1).Log(LogLevel.Error, Arg.Is<string>(x => x.Contains(message)), null);
	}
}

public class when_message_has_unsafe_characters
{
	// The message can hold rqlite's reason for rejecting a request, or a proxy's error page (#153)
	[Fact]
	public void escapes_them()
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Error);

		// Act
		logger.Err(R.Fail("{reason}", "down\nError: forged\u001b[2J"));

		// Assert
		logger.Received(1).Log(LogLevel.Error, @"Error: down\u000AError: forged\u001B[2J", null);
	}
}
