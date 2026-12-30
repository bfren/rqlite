// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Specialized;
using System.Text;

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
	/// Gets the query vars collection.
	/// </summary>
	public NameValueCollection QueryVars { get; } = [];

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
		QueryVars.Add(key, null);

	/// <summary>
	/// Add a query var with a value.
	/// </summary>
	/// <param name="key">Query var key.</param>
	/// <param name="value">Query var value.</param>
	public void AddQueryVar(string key, string value) =>
		QueryVars.Add(key, value);

	/// <summary>
	/// Build relative URI.
	/// </summary>
	/// <returns>Relative URI built with <see cref="Path"/> and query from <see cref="QueryVars"/>.</returns>
	public Uri Build()
	{
		// Start URI with path
		var uri = new StringBuilder("/").Append(Path);

		// If there are query vars we need to add them
		if (QueryVars.Count > 0)
		{
			// Start with query
			_ = uri.Append('?');

			// Add each query var
			for (var i = 0; i < QueryVars.Count; i++)
			{
				// If this is not the first iteration, append &
				if (i > 0)
				{
					_ = uri.Append('&');
				}

				// Append key name
				var key = QueryVars.AllKeys[i];
				_ = uri.Append(key);

				// Append value with = if value is not null
				var values = QueryVars.Get(key);
				if (values is not null)
				{
					_ = uri.Append('=').Append(Uri.EscapeDataString(values));
				}
			}
		}

		// Return as relative URI - the base address is defined in the named HttpClient instances
		return new(uri.ToString(), UriKind.Relative);
	}
}
