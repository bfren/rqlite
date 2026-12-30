// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client.RqliteClientFactoryTests.SerialiserOptionsTests;

/// <see cref="RqliteClientFactory.JsonOptions"/>

public class default_value : RqliteClientFactoryTests
{
	[Fact]
	public void PropertyNameCaseInsensitive_is_true()
	{
		// Arrange
		var (factory, _) = Setup();

		// Act
		var result = factory.JsonOptions;

		// Assert
		Assert.True(result.PropertyNameCaseInsensitive);
	}
}

public class when_another_factory_has_been_used : RqliteClientFactoryTests
{
	[Fact]
	public void converters_can_be_added_to_this_factory_only()
	{
		// Arrange
		var (used, _) = Setup();
		var (factory, _) = Setup();
		var converter = new JsonStringEnumConverter();

		// options become read-only when they are first used, so factories can't share them - #108
		_ = JsonSerializer.Serialize(Rnd.Int, used.JsonOptions);

		// Act
		factory.JsonOptions.Converters.Add(converter);

		// Assert
		Assert.Contains(converter, factory.JsonOptions.Converters);
		Assert.DoesNotContain(converter, used.JsonOptions.Converters);
	}
}
