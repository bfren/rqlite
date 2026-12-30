// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Internal.Response;

/// <summary>
/// Result properties.
/// </summary>
// rqlite always sends 'columns', which isn't read, and an app may set Disallow in RqliteOptions.JsonOptions (#147)
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
public sealed record class ScalarResponseResult : ResponseResult
{
	/// <summary>
	/// List of matching values.
	/// </summary>
	// raw, so the client can check for a single NULL before converting it (#122)
	[JsonPropertyName("values")]
	public List<List<JsonElement>>? Values { get; init; }
}
