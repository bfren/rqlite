// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Rqlite.Internal;

namespace Rqlite.Client;

public sealed partial class RqliteClient : IRqliteClient
{
	/// <inheritdoc/>
	public async Task<Maybe<RqliteStatus>> GetStatusAsync(CancellationToken cancellationToken = default)
	{
		var request = new HttpRequestMessage
		{
			Method = HttpMethod.Get,
			RequestUri = new Uri("/status", UriKind.Relative)
		};

		try
		{
			return await SendAsync<RqliteStatus>(request, cancellationToken).MatchAsync(
				fFail: e =>
				{
					Logger.Err(e);
					return M.None;
				},
				fOk: M.Wrap
			);
		}
		catch (Exception ex)
		{
			// Log, not Err, because Err leaves out the exception
			Logger.Log(ExceptionWhileExecutingRequest(ex));
			return M.None;
		}
	}
}
