// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;

namespace Rqlite.Client;

/// <summary>
/// Create <see cref="IRqliteClient"/> instances.
/// </summary>
public interface IRqliteClientFactory
{
	/// <summary>
	/// Allows custom JSON serialisation (e.g. type mapping, property naming).
	/// </summary>
	JsonSerializerOptions JsonOptions { get; set; }

	/// <summary>
	/// Create a new <see cref="IRqliteClient"/> using the default named HttpClient
	/// (see <see cref="RqliteOptions.DefaultClientName"/>), or the global values in <see cref="RqliteOptions"/>
	/// if there are no named clients.
	/// </summary>
	/// <returns>IRqliteClient instance.</returns>
	IRqliteClient CreateClient();

	/// <summary>
	/// Create a new <see cref="IRqliteClient"/> using named HttpClient <paramref name="httpClientName"/>.
	/// </summary>
	/// <param name="httpClientName">Name of a client in <see cref="RqliteOptions.Clients"/>.</param>
	/// <returns>IRqliteClient instance.</returns>
	IRqliteClient CreateClient(string httpClientName);

	/// <summary>
	/// Create a client using the built-in default base address, timeout and timings setting of
	/// <see cref="RqliteOptions"/>, ignoring any configured values.
	/// </summary>
	/// <remarks>
	/// <see cref="JsonOptions"/> still applies, as it does to every client.
	/// </remarks>
	/// <returns>Default RqliteClient instance.</returns>
	IRqliteClient CreateClientWithDefaults();
}
