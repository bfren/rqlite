// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Rqlite.Client;

/// <summary>
/// Makes requests to Rqlite instance using HttpClient.
/// </summary>
public interface IRqliteClient : IDisposable
{
	// A string is a better match for 'params string[]' than for 'object param', so without the overloads that use these
	// messages a string passed as a parameter is run as its own SQL statement (#120). Their last argument isn't called
	// 'param', so that 'param: text' still picks 'object param', which sends the text as a parameter.
	// They have bodies here so that other classes that implement this interface don't need to change.
	internal const string TwoStrings =
		"The second string would be run as SQL. To pass a value, use :name in the SQL and pass new { name }. "
		+ "To run two statements, pass an array: [\"...\", \"...\"].";

	// There is no (bool, string, object) overload, so a value has to go in a tuple. The tuple is in an array because a
	// token can follow an array, but not a separate tuple (#124).
	internal const string TwoStringsAfterBool =
		"The second string would be run as SQL. To pass a value, use :name in the SQL and pass "
		+ "[(\"...\", new { name })]. To run two statements, pass an array: [\"...\", \"...\"].";

	/// <summary>
	/// Set by RqliteClientFactory to customise JSON serialisation (e.g. type mapping, property naming).
	/// </summary>
	JsonSerializerOptions JsonOptions { get; }

	/// <summary>
	/// Use /status endpoint to check Rqlite is running and return the version of the connected instance.
	/// </summary>
	/// <param name="cancellationToken">Cancels the request, which returns <c>None</c>.</param>
	/// <returns>Rqlite version string, or <c>None</c> if <see cref="GetStatusAsync"/> returns <c>None</c>.</returns>
	Task<Maybe<string>> GetVersionAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Use /status endpoint to get the status of the connected Rqlite instance.
	/// </summary>
	/// <param name="cancellationToken">Cancels the request, which returns <c>None</c>.</param>
	/// <returns>
	/// RqliteStatus values, or <c>None</c> if the request fails or its response can't be read (the error is logged), or
	/// if the request is cancelled (no error is logged).
	/// </returns>
	Task<Maybe<RqliteStatus>> GetStatusAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Execute commands and return results, using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <remarks>
	/// To execute commands without a transaction, pass <c>asSingleTransaction: false</c> as the first argument.
	/// </remarks>
	/// <param name="commands">Rqlite commands - each string is run as SQL, so don't pass parameter values here.</param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(params string[] commands);

	/// <summary>
	/// Execute commands and return results, using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <remarks>
	/// To execute commands without a transaction, pass <c>asSingleTransaction: false</c> as the first argument.
	/// </remarks>
	/// <param name="commands">Rqlite commands - each string is run as SQL, so don't pass parameter values here.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(string[] commands, CancellationToken cancellationToken);

	// Without this overload, and the same one of QueryAsync, a call with one string and a token picks 'object param',
	// so the token is used as an SQL parameter, and the call always fails (#124).
	/// <summary>
	/// Execute command and return results.
	/// </summary>
	/// <param name="command">Rqlite command.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(string command, CancellationToken cancellationToken);

	/// <summary>
	/// Execute commands and return results, optionally using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <param name="asSingleTransaction">If true, commands will be executed together as a single transaction.</param>
	/// <param name="commands">Rqlite commands - each string is run as SQL, so don't pass parameter values here.</param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(bool asSingleTransaction, params string[] commands);

	/// <summary>
	/// Execute commands and return results, optionally using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <param name="asSingleTransaction">If true, commands will be executed together as a single transaction.</param>
	/// <param name="commands">Rqlite commands - each string is run as SQL, so don't pass parameter values here.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, string[] commands, CancellationToken cancellationToken
	);

	/// <summary>
	/// Not supported: calls with two separate strings don't compile, because the second would be run as SQL.
	/// </summary>
	/// <param name="asSingleTransaction">Not used.</param>
	/// <param name="command">Not used.</param>
	/// <param name="value">Not used.</param>
	/// <returns>Nothing, because it always throws.</returns>
	/// <exception cref="NotSupportedException">Always thrown.</exception>
	[Obsolete(TwoStringsAfterBool, error: true)]
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(bool asSingleTransaction, string command, string value) =>
		throw new NotSupportedException(TwoStringsAfterBool);

	/// <summary>
	/// Not supported: calls with two separate strings don't compile, because the second would be run as SQL.
	/// </summary>
	/// <param name="asSingleTransaction">Not used.</param>
	/// <param name="command">Not used.</param>
	/// <param name="value">Not used.</param>
	/// <param name="cancellationToken">Not used.</param>
	/// <returns>Nothing, because it always throws.</returns>
	/// <exception cref="NotSupportedException">Always thrown.</exception>
	[Obsolete(TwoStringsAfterBool, error: true)]
	[OverloadResolutionPriority(1)]
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, string command, string value, CancellationToken cancellationToken
	) =>
		throw new NotSupportedException(TwoStringsAfterBool);

	/// <summary>
	/// Execute parameterised command and return results.
	/// </summary>
	/// <param name="command">Rqlite parameterised command.</param>
	/// <param name="param">Command parameters - property names must match parameter names.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	Task<Result<RqliteCommandResult>> ExecuteAsync(
		string command, object param, CancellationToken cancellationToken = default
	);

	// 'default' can also be a string, so a call with two strings and 'default' as the token would pick
	// 'params string[]', which sends the second string as SQL. This overload, the same one of QueryAsync, and the one
	// above that stops these calls compiling after asSingleTransaction are picked instead. They need the priority
	// because the call is ambiguous without it (#124).
	/// <summary>
	/// Execute parameterised command and return results.
	/// </summary>
	/// <param name="command">Rqlite parameterised command.</param>
	/// <param name="value">Command parameter - it is sent as a value, not run as SQL.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	[OverloadResolutionPriority(1)]
	Task<Result<RqliteCommandResult>> ExecuteAsync(string command, string value, CancellationToken cancellationToken);

	/// <summary>
	/// Not supported: calls with two separate strings don't compile, because the second would be run as SQL.
	/// </summary>
	/// <param name="command">Not used.</param>
	/// <param name="value">Not used.</param>
	/// <returns>Nothing, because it always throws.</returns>
	/// <exception cref="NotSupportedException">Always thrown.</exception>
	[Obsolete(TwoStrings, error: true)]
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(string command, string value) =>
		throw new NotSupportedException(TwoStrings);

	/// <summary>
	/// Execute parameterised commands and return results, using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <remarks>
	/// To execute commands without a transaction, pass <c>asSingleTransaction: false</c> as the first argument.
	/// </remarks>
	/// <param name="commands">Rqlite parameterised commands - property names must match parameter names.</param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(params (string command, object param)[] commands);

	/// <summary>
	/// Execute parameterised commands and return results, using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <remarks>
	/// To execute commands without a transaction, pass <c>asSingleTransaction: false</c> as the first argument.
	/// </remarks>
	/// <param name="commands">Rqlite parameterised commands - property names must match parameter names.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		(string command, object param)[] commands, CancellationToken cancellationToken
	);

	/// <summary>
	/// Execute parameterised commands and return results, optionally using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <param name="asSingleTransaction">If true, commands will be executed together as a single transaction.</param>
	/// <param name="commands">Rqlite parameterised commands - property names must match parameter names.</param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(bool asSingleTransaction, params (string command, object param)[] commands);

	/// <summary>
	/// Execute parameterised commands and return results, optionally using a single transaction
	/// (i.e. if one fails, none will be executed).
	/// </summary>
	/// <param name="asSingleTransaction">If true, commands will be executed together as a single transaction.</param>
	/// <param name="commands">Rqlite parameterised commands - property names must match parameter names.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>. Commands that rqlite
	/// has already received still run.
	/// </param>
	/// <returns>Command results.</returns>
	Task<Result<List<RqliteCommandResult>>> ExecuteAsync(
		bool asSingleTransaction, (string command, object param)[] commands, CancellationToken cancellationToken
	);

	/// <summary>
	/// Execute queries and return strongly-typed results. Warning: each query MUST have the same return value or columns,
	/// or the deserialisation to <typeparamref name="T"/> will fail.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="queries">Rqlite queries - each string is run as SQL, so don't pass parameter values here.</param>
	/// <returns>Query results.</returns>
	Task<Result<List<T>>> QueryAsync<T>(params string[] queries);

	/// <summary>
	/// Execute queries and return strongly-typed results. Warning: each query MUST have the same return value or
	/// columns, or the deserialisation to <typeparamref name="T"/> will fail.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="queries">Rqlite queries - each string is run as SQL, so don't pass parameter values here.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>Query results.</returns>
	Task<Result<List<T>>> QueryAsync<T>(string[] queries, CancellationToken cancellationToken);

	/// <summary>
	/// Execute query and return strongly-typed results.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="query">Rqlite query.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>Query results.</returns>
	Task<Result<List<T>>> QueryAsync<T>(string query, CancellationToken cancellationToken);

	/// <summary>
	/// Execute parameterised query and return results.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="query">Rqlite parameterised query.</param>
	/// <param name="param">Query parameters - property names must match parameter names.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>Query results.</returns>
	Task<Result<List<T>>> QueryAsync<T>(string query, object param, CancellationToken cancellationToken = default);

	/// <summary>
	/// Execute parameterised query and return results.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="query">Rqlite parameterised query.</param>
	/// <param name="value">Query parameter - it is sent as a value, not run as SQL.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>Query results.</returns>
	[OverloadResolutionPriority(1)]
	Task<Result<List<T>>> QueryAsync<T>(string query, string value, CancellationToken cancellationToken);

	/// <summary>
	/// Not supported: calls with two separate strings don't compile, because the second would be run as SQL.
	/// </summary>
	/// <typeparam name="T">Not used.</typeparam>
	/// <param name="query">Not used.</param>
	/// <param name="value">Not used.</param>
	/// <returns>Nothing, because it always throws.</returns>
	/// <exception cref="NotSupportedException">Always thrown.</exception>
	[Obsolete(TwoStrings, error: true)]
	Task<Result<List<T>>> QueryAsync<T>(string query, string value) =>
		throw new NotSupportedException(TwoStrings);

	/// <summary>
	/// Execute parameterised queries and return results. Warning: each query MUST have the same return value or columns,
	/// or the deserialisation to <typeparamref name="T"/> will fail.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="queries">Rqlite parameterised queries and parameters - property names must match parameter names.</param>
	/// <returns>Query results.</returns>
	Task<Result<List<T>>> QueryAsync<T>(params (string query, object param)[] queries);

	/// <summary>
	/// Execute parameterised queries and return results. Warning: each query MUST have the same return value or
	/// columns, or the deserialisation to <typeparamref name="T"/> will fail.
	/// </summary>
	/// <typeparam name="T">Return model type.</typeparam>
	/// <param name="queries">
	/// Rqlite parameterised queries and parameters - property names must match parameter names.
	/// </param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>Query results.</returns>
	Task<Result<List<T>>> QueryAsync<T>(
		(string query, object param)[] queries, CancellationToken cancellationToken
	);

	/// <summary>
	/// Execute a query and return a strongly-typed value.
	/// </summary>
	/// <remarks>
	/// A NULL is a failure. If the value may be NULL, use <c>Maybe&lt;T&gt;</c> as the type, which returns <c>None</c>,
	/// or <c>COALESCE</c> in the SQL.
	/// </remarks>
	/// <typeparam name="T">Return value type.</typeparam>
	/// <param name="query">Rqlite query.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>
	/// Query value, or a failure if the request fails or doesn't return exactly one value that
	/// <typeparamref name="T"/> can hold.
	/// </returns>
	Task<Result<T>> GetScalarAsync<T>(string query, CancellationToken cancellationToken = default);

	/// <summary>
	/// Execute parameterised query and return a strongly-typed value.
	/// </summary>
	/// <remarks>
	/// A NULL is a failure. If the value may be NULL, use <c>Maybe&lt;T&gt;</c> as the type, which returns <c>None</c>,
	/// or <c>COALESCE</c> in the SQL.
	/// </remarks>
	/// <typeparam name="T">Return value type.</typeparam>
	/// <param name="query">Rqlite parameterised query.</param>
	/// <param name="param">Query parameters - property names must match parameter names.</param>
	/// <param name="cancellationToken">
	/// Cancels the request, which returns a failure of kind <see cref="FailureKind.Cancelled"/>.
	/// </param>
	/// <returns>
	/// Query value, or a failure if the request fails or doesn't return exactly one value that
	/// <typeparamref name="T"/> can hold.
	/// </returns>
	Task<Result<T>> GetScalarAsync<T>(string query, object param, CancellationToken cancellationToken = default);
}
