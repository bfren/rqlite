// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json.Serialization;
using static Rqlite.Client.RqliteStatus;
using static Rqlite.Client.RqliteStatus.RqliteStatusHttp;

namespace Rqlite.Client;

/// <summary>
/// Rqlite status values.
/// </summary>
/// <param name="Build">Build values.</param>
/// <param name="Http">HTTP values.</param>
/// <param name="Node">Node values.</param>
/// <param name="Store">Store values.</param>
// rqlite sends many more values than these, and an app may set Disallow in RqliteOptions.JsonOptions, so every type
// here has to skip the ones it doesn't have (#147). Each value is named, because an app can also make those options
// case sensitive (#151)
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
public sealed record class RqliteStatus(
	[property: JsonPropertyName("build")] RqliteStatusBuild Build,
	[property: JsonPropertyName("http")] RqliteStatusHttp Http,
	[property: JsonPropertyName("node")] RqliteStatusNode Node,
	[property: JsonPropertyName("store")] RqliteStatusStore Store
)
{
	/// <summary>
	/// Rqlite build values.
	/// </summary>
	/// <param name="Version">Rqlite version.</param>
	[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
	public sealed record class RqliteStatusBuild(
		[property: JsonPropertyName("version")] string Version
	);

	/// <summary>
	/// Rqlite HTTP values.
	/// </summary>
	/// <param name="Auth">Whether auth is enabled or disabled.</param>
	/// <param name="BindAddr">The bind address of the connected instance.</param>
	/// <param name="Tls">Whether TLS is enabled or disabled.</param>
	[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
	public sealed record class RqliteStatusHttp(
		[property: JsonPropertyName("auth")] string Auth,
		[property: JsonPropertyName("bind_addr")] string BindAddr,
		[property: JsonPropertyName("tls")] RqliteStatusHttpTls Tls
	)
	{
		/// <summary>
		/// Rqlite TLS values.
		/// </summary>
		/// <param name="Enabled">Whether TLS is enabled or disabled.</param>
		[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
		public sealed record class RqliteStatusHttpTls(
			[property: JsonPropertyName("enabled")] string Enabled
		);
	}

	/// <summary>
	/// Rqlite node values.
	/// </summary>
	/// <param name="Uptime">The length of time this node has been up.</param>
	[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
	public sealed record RqliteStatusNode(
		[property: JsonPropertyName("uptime")] string Uptime
	);

	/// <summary>
	/// Rqlite store values.
	/// </summary>
	/// <param name="SizeInBytes">The size of the node's data directory in bytes.</param>
	[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
	public sealed record RqliteStatusStore(
		[property: JsonPropertyName("dir_size")] long SizeInBytes
	);
}
