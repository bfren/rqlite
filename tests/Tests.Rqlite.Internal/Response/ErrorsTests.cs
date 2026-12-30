// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

namespace Rqlite.Internal.Response.ResponseTests.ErrorsTests;

/// <see cref="Response{T}.Errors"/>

public class when_no_results_have_errors
{
	[Fact]
	public void returns_empty_dictionary()
	{
		// Arrange
		var response = new Response<ExecuteResponseResult>
		{
			Results = [new() { RowsAffected = Rnd.Int }, new() { Error = string.Empty }]
		};

		// Act
		var result = response.Errors;

		// Assert
		Assert.Empty(result);
	}
}

public class when_results_have_different_errors
{
	[Fact]
	public void returns_each_error_with_its_position()
	{
		// Arrange
		var e0 = Rnd.Str;
		var e1 = Rnd.Str;
		var response = new Response<ExecuteResponseResult>
		{
			Results = [new() { Error = e0 }, new(), new() { Error = e1 }]
		};

		// Act
		var result = response.Errors;

		// Assert
		Assert.Equal(new Dictionary<int, string> { { 0, e0 }, { 2, e1 } }, result);
	}
}

public class when_results_have_identical_errors
{
	[Fact]
	public void returns_each_error_with_its_position()
	{
		// Arrange
		var error = Rnd.Str;
		var response = new Response<ExecuteResponseResult>
		{
			Results = [new(), new() { Error = error }, new(), new() { Error = error }]
		};

		// Act
		var result = response.Errors;

		// Assert
		Assert.Equal(new Dictionary<int, string> { { 1, error }, { 3, error } }, result);
	}
}
