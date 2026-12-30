// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Threading;
using System.Threading.Tasks;

namespace Rqlite.Client;

public sealed partial class RqliteClient : IRqliteClient
{
	/// <inheritdoc/>
	public Task<Maybe<string>> GetVersionAsync(CancellationToken cancellationToken = default) =>
		GetStatusAsync(cancellationToken).MapAsync(x => x.Build.Version);
}
