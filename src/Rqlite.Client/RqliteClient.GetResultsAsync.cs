// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Rqlite.Internal.Response;

namespace Rqlite.Client;

public sealed partial class RqliteClient : IRqliteClient
{
	/// <summary>
	/// Send a request and deserialise the JSON response.
	/// </summary>
	/// <typeparam name="T">Response type.</typeparam>
	/// <param name="request">Request message</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	/// <returns>Deserialised JSON response.</returns>
	/// <exception cref="JsonException">If the JSON response returns a null value.</exception>
	internal async Task<Result<List<T>>> GetResultsAsync<T>(
		HttpRequestMessage request, CancellationToken cancellationToken
	)
		where T : ResponseResult
	{
		try
		{
			return await
				SendAsync<Response<T>>(
					request, cancellationToken
				)
				.BindAsync(
					x => GetErrorText(x) switch
					{
						"" =>
							R.Wrap(x.Results),

						string errors =>
							ErrorsWhileExecutingRequest(errors)
								.WithContext(nameof(RqliteClient), nameof(GetResultsAsync))
					}
				);
		}
		catch (Exception ex)
		{
			return ExceptionWhileExecutingRequest(ex);
		}
	}

	/// <summary>
	/// Join the error for the whole request, if there is one, and any errors in its results.
	/// </summary>
	/// <typeparam name="T">Result class type.</typeparam>
	/// <param name="response">Response from rqlite.</param>
	/// <returns>The errors, each on its own line, or an empty string if there are none.</returns>
	private static string GetErrorText<T>(Response<T> response)
		where T : ResponseResult
	{
		var resultErrors = string.Join(Environment.NewLine, response.Errors);
		return string.IsNullOrEmpty(response.Error) || resultErrors.Length == 0
			? response.Error + resultErrors
			: response.Error + Environment.NewLine + resultErrors;
	}

	[Failure("Errors: {errors}")]
	private static partial Failure ErrorsWhileExecutingRequest(string errors);

	[Failure("Exception while executing request.")]
	private static partial Failure ExceptionWhileExecutingRequest(Exception ex);
}
