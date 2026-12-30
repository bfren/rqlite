// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Linq;

namespace Rqlite.Internal.Response;

/// <summary>
/// Common fields in Rqlite responses.
/// </summary>
/// <typeparam name="T">Result class type.</typeparam>
public sealed record class Response<T>
	where T : ResponseResult, new()
{
	/// <summary>
	/// Gets the error when the whole request failed, or <see langword="null"/> if it did not.
	/// Errors in individual results are in <see cref="Errors"/>.
	/// </summary>
	public string? Error { get; init; }

	/// <summary>
	/// Gets the errors in <see cref="Results"/>, where the key is the position of the result.
	/// </summary>
	// the position comes from Select, not IndexOf, which gives equal records the same index;
	// Results is null when rqlite sends "results":null (#117)
	public Dictionary<int, string> Errors =>
		(
			from x in (Results ?? []).Select((result, index) => (index, error: result.Error))
			where !string.IsNullOrEmpty(x.error)
			select x
		)
		.ToDictionary(x => x.index, x => x.error);

	/// <summary>
	/// Request results.
	/// </summary>
	public List<T> Results { get; init; } = [];

	/// <summary>
	/// If IncludeTimings is set, will include the time taken to execute the request.
	/// </summary>
	public double Time { get; init; }

	/// <summary>
	/// Create an empty response.
	/// </summary>
	public Response() { }

	/// <summary>
	/// Create a response with an error message.
	/// </summary>
	/// <param name="error">Error message.</param>
	public Response(string error) : this() =>
		Results =
		[
			new() { Error = error }
		];

	/// <summary>
	/// Create a response from an Exception.
	/// </summary>
	/// <param name="exception">Exception object.</param>
	public Response(Exception exception) : this(exception.ToString()) { }
}
