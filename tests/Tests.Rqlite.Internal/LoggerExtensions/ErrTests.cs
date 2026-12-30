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
