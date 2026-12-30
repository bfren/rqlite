// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Client.RqliteOptionsTests.IncludeTimingsTests;

/// <see cref="RqliteOptions.IncludeTimings"/>

public class default_value
{
	[Fact]
	public void is_false()
	{
		// Arrange
		var options = new RqliteOptions();

		// Act
		var result = options.IncludeTimings;

		// Assert
		Assert.False(result);
	}
}
