// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Collections.Generic;
using System.Text.Json;

namespace Rqlite.Internal.Response;

/// <summary>
/// Result properties.
/// </summary>
public sealed record class ScalarResponseResult : ResponseResult
{
	/// <summary>
	/// List of matching values.
	/// </summary>
	// raw, so the client can check for a single NULL before converting it (#122)
	public List<List<JsonElement>>? Values { get; init; }
}
