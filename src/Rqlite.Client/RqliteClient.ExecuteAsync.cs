// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Rqlite.Internal.Request;
using Rqlite.Internal.Response;
using UriBuilder = Rqlite.Internal.Request.UriBuilder;

namespace Rqlite.Client;

public sealed partial class RqliteClient : IRqliteClient
{
	/// <summary>
	/// Execute multiple commands and return results.
	/// </summary>
	/// <typeparam name="TCommand">Command type.</typeparam>
	/// <param name="commands">Commands to execute.</param>
	/// <param name="asSingleTransaction">If true, commands will be executed together as a single transaction.</param>
	/// <param name="uriBuilder">URI builder.</param>
	/// <param name="jsonOptions">JsonSerializerOptions.</param>
	/// <param name="send">Asynchronous send method.</param>
	/// <returns>Command results.</returns>
	internal static async Task<Result<List<RqliteCommandResult>>> ExecuteAsync<TCommand>(
		TCommand[] commands,
		bool asSingleTransaction,
		UriBuilder uriBuilder,
		JsonSerializerOptions jsonOptions,
		Func<HttpRequestMessage, Task<Result<List<ExecuteResponseResult>>>> send
	)
	{
		if (commands.Length == 0)
		{
			return NoCommandsPassed();
		}

		// See https://rqlite.io/docs/api/bulk-api/#transaction-support
		if (asSingleTransaction)
		{
			uriBuilder.AddQueryVar("transaction");
		}

		try
		{
			var request = new HttpRequestMessage
			{
				Content = new JsonContent(commands, jsonOptions),
				Method = HttpMethod.Post,
				RequestUri = uriBuilder.Build(),
			};

			return await
				send(
					request
				)
				.MapAsync(
					x => x.Select(RqliteCommandResult.Create).ToList()
				);
		}
		catch (Exception ex)
		{
			return ExceptionWhileExecutingCommands(ex);
		}
	}

	[Failure("You must pass at least one command.")]
	private static partial Failure NoCommandsPassed();

	[Failure("Exception while executing commands.")]
	private static partial Failure ExceptionWhileExecutingCommands(Exception ex);

	/// <inheritdoc/>
	public Task<Result<RqliteCommandResult>> ExecuteAsync(
		string command, object param, CancellationToken cancellationToken = default
	) =>
		ExecuteAsync(true, [(command, param)], cancellationToken).GetSingleAsync(x => x.Value<RqliteCommandResult>());

	/// <inheritdoc/>
	[OverloadResolutionPriority(1)]
	public Task<Result<RqliteCommandResult>> ExecuteAsync(
		string command, string value, CancellationToken cancellationToken
	) =>
		ExecuteAsync(command, param: value, cancellationToken);

	/// <inheritdoc/>
	[Obsolete(IRqliteClient.TwoStrings, error: true)]
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(string command, string value) =>
		throw new NotSupportedException(IRqliteClient.TwoStrings);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(params string[] commands) =>
		ExecuteAsync(commands, CancellationToken.None);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		string[] commands, CancellationToken cancellationToken
	) =>
		ExecuteAsync(true, commands, cancellationToken);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(string command, CancellationToken cancellationToken) =>
		ExecuteAsync([command], cancellationToken);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(bool asSingleTransaction, params string[] commands) =>
		ExecuteAsync(asSingleTransaction, commands, CancellationToken.None);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, string[] commands, CancellationToken cancellationToken
	) =>
		ExecuteAsync(
			commands: commands,
			asSingleTransaction: asSingleTransaction,
			uriBuilder: ExecuteUri(),
			jsonOptions: JsonOptions,
			send: request => GetResultsAsync<ExecuteResponseResult>(request, cancellationToken)
		);

	/// <inheritdoc/>
	[Obsolete(IRqliteClient.TwoStringsAfterBool, error: true)]
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, string command, string value
	) =>
		throw new NotSupportedException(IRqliteClient.TwoStringsAfterBool);

	/// <inheritdoc/>
	[Obsolete(IRqliteClient.TwoStringsAfterBool, error: true)]
	[OverloadResolutionPriority(1)]
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, string command, string value, CancellationToken cancellationToken
	) =>
		throw new NotSupportedException(IRqliteClient.TwoStringsAfterBool);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(params (string command, object param)[] commands) =>
		ExecuteAsync(commands, CancellationToken.None);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		(string command, object param)[] commands, CancellationToken cancellationToken
	) =>
		ExecuteAsync(true, commands, cancellationToken);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(bool asSingleTransaction, params (string command, object param)[] commands) =>
		ExecuteAsync(asSingleTransaction, commands, CancellationToken.None);

	/// <inheritdoc/>
	public Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, (string command, object param)[] commands, CancellationToken cancellationToken
	) =>
		ExecuteAsync(
			commands: (from c in commands select new[] { c.command, c.param }).ToArray(),
			asSingleTransaction: asSingleTransaction,
			uriBuilder: ExecuteUri(),
			jsonOptions: JsonOptions,
			send: request => GetResultsAsync<ExecuteResponseResult>(request, cancellationToken)
		);
}
