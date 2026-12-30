// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Globalization;

namespace Rqlite.Client.RqliteOptionsTests.ClientTests.ToStringTests;

/// <see cref="RqliteOptions.Client.ToString"/>

public class when_auth_string_is_set
{
	[Fact]
	public void hides_username_and_password()
	{
		// Arrange
		var username = Rnd.Str;
		var password = Rnd.Str;
		var client = new RqliteOptions.Client { AuthString = $"{username}:{password}" };

		// Act
		var result = client.ToString();

		// Assert
		Assert.DoesNotContain(username, result, StringComparison.Ordinal);
		Assert.DoesNotContain(password, result, StringComparison.Ordinal);
		Assert.Contains("AuthString = ***", result, StringComparison.Ordinal);
	}
}

public class when_auth_string_is_not_set
{
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void shows_no_value(string? authString)
	{
		// Arrange
		var client = new RqliteOptions.Client { AuthString = authString };

		// Act
		var result = client.ToString();

		// Assert
		Assert.Equal("Client { BaseAddress = , IncludeTimings = , TimeoutInSeconds = , AuthString =  }", result);
	}
}

public class when_other_properties_are_set
{
	[Fact]
	public void shows_their_values()
	{
		// Arrange
		var baseAddress = Rnd.Str;
		var timeout = Rnd.Int;
		var client = new RqliteOptions.Client
		{
			BaseAddress = baseAddress,
			IncludeTimings = true,
			TimeoutInSeconds = timeout
		};

		var expected = string.Create(
			CultureInfo.InvariantCulture,
			$"Client {{ BaseAddress = {baseAddress}, IncludeTimings = True, "
			+ $"TimeoutInSeconds = {timeout}, AuthString =  }}"
		);

		// Act
		var result = client.ToString();

		// Assert
		Assert.Equal(expected, result);
	}
}
