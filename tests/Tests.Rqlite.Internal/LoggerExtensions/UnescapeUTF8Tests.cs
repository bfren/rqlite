// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text;

namespace Rqlite.Internal.LoggerExtensionsTests.UnescapeUTF8Tests;

/// <see cref="LoggerExtensions.UnescapeUTF8(byte[])"/>

public class when_bytes_are_null_or_empty
{
	[Theory]
	[InlineData(null)]
	[InlineData(new byte[] { })]
	public void returns_empty_string(byte[]? bytes)
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(bytes);

		// Assert
		Assert.Empty(result);
	}
}

public class when_character_can_be_shown
{
	[Theory]
	[InlineData(@"caf\u00E9", "café")]
	[InlineData(@"caf\u00e9", "café")]
	[InlineData(@"\u0027 \u00A0", "' \u00A0")]
	[InlineData(@"\uD83D\uDE00", "😀")]
	public void unescapes_it(string escaped, string expected)
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(Encoding.UTF8.GetBytes(escaped));

		// Assert
		Assert.Equal(expected, result);
	}
}

// user input could otherwise clear a terminal, or look like a new line in some log viewers (#147)
public class when_character_is_a_control_character_or_separator
{
	[Theory]
	[InlineData(@"\u0000")]
	[InlineData(@"\u001B[2J")]
	[InlineData(@"\u001b[2J")]
	[InlineData(@"\u007F")]
	[InlineData(@"\u0085")]
	[InlineData(@"\u009B2J")]
	[InlineData(@"\u2028")]
	[InlineData(@"\u2029")]
	public void leaves_the_escape(string escaped)
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(Encoding.UTF8.GetBytes(escaped));

		// Assert
		Assert.Equal(escaped, result);
	}
}
