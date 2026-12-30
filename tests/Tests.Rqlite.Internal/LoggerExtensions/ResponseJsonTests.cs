// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Rqlite.Internal.LoggerExtensionsTests.RequestTests;

namespace Rqlite.Internal.LoggerExtensionsTests.ResponseJsonTests;

/// <see cref="LoggerExtensions.ResponseJson(ILogger, string)"/>

// rqlite escapes ESC and U+2028 in its JSON, but not the rest of these, so a stored value could change how the log
// displays (#149)
public class when_json_has_characters_that_change_how_the_log_displays
{
	[Theory]
	[InlineData(@"\u007F")]
	[InlineData(@"\u0085")]
	[InlineData(@"\u009B2J")]
	[InlineData(@"\u061C")]
	[InlineData(@"\u202Eabc")]
	[InlineData(@"\u2066abc\u2069")]
	public void escapes_them(string expected)
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Debug);
		// not a parameter, because the test's name would then put the characters themselves in the terminal
		var value = Regex.Unescape(expected);

		// Act
		logger.ResponseJson($$"""{"name":"{{value}}"}""");

		// Assert
		logger.Received(1).Log(LogLevel.Debug, $$"""Response JSON: {"name":"{{expected}}"}""");
	}
}

public class when_json_has_no_characters_that_change_how_the_log_displays
{
	[Theory]
	[InlineData("{\"name\":\"café 👨\u200D💻\"}")]
	[InlineData("""{"name":"\u001b[2J\n"}""")]
	public void logs_it_unchanged(string json)
	{
		// Arrange
		var logger = Substitute.ForPartsOf<LoggerMock>(LogLevel.Debug);

		// Act
		logger.ResponseJson(json);

		// Assert
		logger.Received(1).Log(LogLevel.Debug, $"Response JSON: {json}");
	}
}
