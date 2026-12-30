// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text;
using System.Text.Json;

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
	[InlineData(@"\uD83D\uDC68\u200D\uD83D\uDCBB", "👨\u200D💻")]
	public void unescapes_it(string escaped, string expected)
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(Encoding.UTF8.GetBytes(escaped));

		// Assert
		Assert.Equal(expected, result);
	}
}

// user input could otherwise clear a terminal, look like a new line in some log viewers (#147), or show the text after
// it reversed (#149)
public class when_character_changes_how_the_log_displays
{
	[Theory]
	[InlineData(@"\u0000")]
	[InlineData(@"\u001B[2J")]
	[InlineData(@"\u007F")]
	[InlineData(@"\u0085")]
	[InlineData(@"\u009B2J")]
	[InlineData(@"\u061C")]
	[InlineData(@"\u200E")]
	[InlineData(@"\u200F")]
	[InlineData(@"\u2028")]
	[InlineData(@"\u2029")]
	[InlineData(@"\u202A")]
	[InlineData(@"\u202E")]
	[InlineData(@"\u2066")]
	[InlineData(@"\u2069")]
	public void leaves_the_escape(string escaped)
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(Encoding.UTF8.GetBytes(escaped));

		// Assert
		Assert.Equal(escaped, result);
	}

	// an app's own encoder or converter can send one unescaped
	[Fact]
	public void escapes_one_that_is_not_escaped()
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8("a\u009Bb\u202Ec"u8.ToArray());

		// Assert
		Assert.Equal(@"a\u009Bb\u202Ec", result);
	}
}

// a quote would end the string early, so user input could look like more JSON than was sent, and the second backslash
// of a pair isn't the start of an escape (#150)
public class when_character_is_part_of_the_json
{
	[Theory]
	[InlineData(@"\u0022")]
	[InlineData(@"\u005C")]
	[InlineData(@"\u005c")]
	[InlineData(@"\""")]
	[InlineData(@"\n")]
	[InlineData(@"\\")]
	[InlineData(@"\\u0041")]
	[InlineData(@"\\\\u0041")]
	public void leaves_the_escape(string escaped)
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(Encoding.UTF8.GetBytes(escaped));

		// Assert
		Assert.Equal(escaped, result);
	}

	[Fact]
	public void unescapes_a_character_after_an_escaped_backslash()
	{
		// Act
		var result = LoggerExtensions.UnescapeUTF8(@"\\\u00E9"u8.ToArray());

		// Assert
		Assert.Equal(@"\\é", result);
	}

	[Theory]
	[InlineData("x\",\"admin\":\"1")]
	[InlineData(@"C:\u0041")]
	[InlineData(@"C:\u0022\")]
	[InlineData("café 'a' <b>\r\n\t")]
	public void logged_json_has_the_value_that_was_sent(string value)
	{
		// Arrange
		var json = JsonSerializer.SerializeToUtf8Bytes(value);

		// Act
		var result = LoggerExtensions.UnescapeUTF8(json);

		// Assert
		Assert.Equal(value, JsonSerializer.Deserialize<string>(result));
	}
}
