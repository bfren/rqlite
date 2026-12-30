// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Rqlite.Internal.Response;

/// <summary>
/// Common fields in Rqlite responses.
/// </summary>
/// <typeparam name="T">Result class type.</typeparam>
// a new rqlite version can send members not read here, and an app may set Disallow in RqliteOptions.JsonOptions (#147)
// Every member is named, here and in the result types, because an app can also make those options case sensitive. If
// 'results' and 'error' aren't found, it looks like a response with no errors, so a failed write returns OK (#151)
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
public sealed record class Response<T>
	where T : ResponseResult
{
	/// <summary>
	/// Gets the error when the whole request failed, or <see langword="null"/> if it did not.
	/// Errors in individual results are in <see cref="Errors"/>.
	/// </summary>
	[JsonPropertyName("error")]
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
	[JsonPropertyName("results")]
	public List<T> Results { get; init; } = [];

	/// <summary>
	/// If IncludeTimings is set, will include the time taken to execute the request.
	/// </summary>
	[JsonPropertyName("time")]
	public double Time { get; init; }
}
