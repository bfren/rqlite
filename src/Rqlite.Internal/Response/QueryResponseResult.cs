// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Rqlite.Internal.Response;

/// <summary>
/// Result properties.
/// </summary>
// rqlite always sends 'types', which isn't read, and an app may set Disallow in RqliteOptions.JsonOptions (#127)
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
public sealed record class QueryResponseResult<T> : ResponseResult
{
	/// <summary>
	/// List of values.
	/// </summary>
	[JsonPropertyName("rows")]
	public List<T>? Rows { get; init; }
}
