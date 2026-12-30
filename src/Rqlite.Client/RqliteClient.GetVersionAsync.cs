// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Threading;
using System.Threading.Tasks;

namespace Rqlite.Client;

public sealed partial class RqliteClient : IRqliteClient
{
	/// <inheritdoc/>
	public Task<Maybe<string>> GetVersionAsync(CancellationToken cancellationToken = default) =>
		// Build is null if the response has no 'build' section - #147
		GetStatusAsync(cancellationToken).BindAsync(x => M.Wrap(x.Build?.Version));
}
