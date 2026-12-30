// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace Rqlite.Client;

/// <summary>
/// Rqlite configuration options.
/// </summary>
public sealed record class RqliteOptions
{
	/// <summary>
	/// The name of the default configured HttpClient instance.
	/// </summary>
	public string? DefaultClientName { get; init; }

	/// <summary>
	/// The default base address for all clients. It can include a path, such as <c>http://host/rqlite</c>, with or
	/// without a trailing slash.
	/// </summary>
	public string BaseAddress { get; init; } = "http://localhost:4001";

	/// <summary>
	/// If set to true, timings will be included with each request.
	/// </summary>
	public bool IncludeTimings { get; init; }

	/// <summary>
	/// The default timeout in seconds.
	/// </summary>
	public int TimeoutInSeconds { get; init; } = 30;

	/// <summary>
	/// Gets the JSON options used by every client. Add custom converters here when registering services,
	/// because the options become read-only once a client has made a request.
	/// </summary>
	/// <remarks>
	/// By default a <c>byte[]</c> is written as an array of numbers, which rqlite stores as a BLOB, and read from
	/// base64 or an array of numbers. A <see langword="bool"/> is read from <c>true</c> or <c>false</c>, or from
	/// <c>1</c> or <c>0</c>. A converter you add for either type is used instead.
	/// </remarks>
	public JsonSerializerOptions JsonOptions { get; } =
		new()
		{
			PropertyNameCaseInsensitive = true,
			Converters =
			{
				new DefaultConverterFactory<byte[]>(new ByteArrayConverter()),
				new DefaultConverterFactory<bool>(new BooleanConverter())
			}
		};

	/// <summary>
	/// Rqlite clients to be configured, by name. A name can't be empty, because .NET uses the empty name for the
	/// unnamed HttpClient.
	/// </summary>
	public Dictionary<string, Client> Clients { get; init; } = [];

	/// <summary>
	/// Rqlite client connection details.
	/// </summary>
	public sealed record class Client
	{
		/// <summary>
		/// Set to override the base address of the Rqlite database instance. It can include a path, such as
		/// <c>http://host/rqlite</c>, with or without a trailing slash.
		/// </summary>
		public string? BaseAddress { get; init; }

		/// <summary>
		/// Set to override the global setting to include timings with each request.
		/// </summary>
		public bool? IncludeTimings { get; init; }

		/// <summary>
		/// Set to override the global timeout in seconds for this client.
		/// </summary>
		public int? TimeoutInSeconds { get; init; }

		/// <summary>
		/// Set the basic auth info for the client as user:password combination.
		/// </summary>
		public string? AuthString { get; set; }

		// The generated ToString() would write the password in AuthString to any log these options are sent to (#113).
		// Add any new property here too.
		/// <summary>
		/// Return the connection details as text, with the value of <see cref="AuthString"/> hidden.
		/// </summary>
		/// <returns>
		/// The name and value of each property. The value of <see cref="AuthString"/> is <c>***</c> if it is set,
		/// or blank if it is <see langword="null"/> or empty.
		/// </returns>
		public override string ToString()
		{
			var auth = string.IsNullOrEmpty(AuthString) ? string.Empty : "***";
			return string.Create(
				CultureInfo.InvariantCulture,
				$"Client {{ BaseAddress = {BaseAddress}, IncludeTimings = {IncludeTimings}, "
				+ $"TimeoutInSeconds = {TimeoutInSeconds}, AuthString = {auth} }}"
			);
		}
	}
}
