// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;

namespace Rqlite.Internal.Request;

/// <summary>
/// Enables building relative URIs with expandable query vars.
/// </summary>
/// <param name="path">URI path.</param>
public sealed class UriBuilder(string path)
{
	/// <summary>
	/// Gets the URI path, without a slash at the start.
	/// </summary>
	public string Path { get; } = path.TrimStart('/');

	/// <summary>
	/// Gets the keys of the query vars, which have no values.
	/// </summary>
	public List<string> QueryVars { get; } = [];

	/// <summary>
	/// Create builder and optionally include timings with all requests.
	/// </summary>
	/// <param name="path">URI path.</param>
	/// <param name="includeTimings">Whether or not to include timings with each request.</param>
	public UriBuilder(string path, bool includeTimings) : this(path)
	{
		if (includeTimings)
		{
			AddQueryVar("timings");
		}
	}

	/// <summary>
	/// Add a query var without a value.
	/// </summary>
	/// <param name="key">Query var key.</param>
	public void AddQueryVar(string key) =>
		QueryVars.Add(key);

	/// <summary>
	/// Build relative URI.
	/// </summary>
	/// <returns>Relative URI built with <see cref="Path"/> and the keys in <see cref="QueryVars"/>.</returns>
	public Uri Build()
	{
		// If there are query vars we need to add them
		var query = QueryVars.Count > 0 ? "?" + string.Join('&', QueryVars) : string.Empty;

		// Return as relative URI - the base address is defined in the named HttpClient instances.
		// Don't add a slash at the start: it would replace any path in the base address - #121
		return new(Path + query, UriKind.Relative);
	}
}
