// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Rqlite.Client.RqliteClientTests;

public abstract class RqliteClientTests
{
	protected static (RqliteClient, Vars) Setup(
		bool? withTimings = null,
		HttpStatusCode? status = null,
		HttpContent? content = null,
		JsonSerializerOptions? jsonOptions = null
	)
	{
		var handler = Substitute.ForPartsOf<HttpMessageHandlerMock>(status);
		handler.HandleAsync(default!, default).ReturnsForAnyArgs(x =>
		{
			var status = handler.Status;
			var value = handler.Value;
			return Task.FromResult(new HttpResponseMessage(status) { Content = content ?? new Internal.Request.JsonContent(value, Helpers.JsonOptions) });
		});

		var httpClient = new HttpClient(handler) { BaseAddress = new("http://localhost:4001") };

		var includeTimings = withTimings ?? Rnd.Flip;

		var logger = Substitute.ForPartsOf<LoggerMock>();

		return (
			new(httpClient, jsonOptions ?? Helpers.JsonOptions, includeTimings, logger),
			new(httpClient, handler, includeTimings, logger)
		);
	}

	/// <summary>
	/// Make a call that doesn't pass a token, to test an overload with 'params', which can't take one. In a test
	/// method, xUnit1051 asks for a token, which picks another overload, but it doesn't check lambdas (#124).
	/// </summary>
	protected static Task<T> WithoutToken<T>(Func<Task<T>> call) =>
		call();

	protected static string Json<T>(T obj) =>
		JsonSerializer.Serialize(obj, Helpers.JsonOptions);

	/// <summary>
	/// What rqlite sends for a query with one value.
	/// </summary>
	/// <param name="value">The value, as JSON.</param>
	protected static HttpContent Scalar(string value) =>
		new StringContent($$"""{"results":[{"columns":["x"],"types":[""],"values":[[{{value}}]]}]}""");

	public sealed record class Vars(
		HttpClient HttpClient,
		HttpMessageHandlerMock HttpMessageHandler,
		bool IncludeTimings,
		LoggerMock Logger
	);

	public sealed record class Response(
		Guid Foo,
		int Bar
	);

	public abstract class HttpMessageHandlerMock : HttpMessageHandler
	{
		public HttpStatusCode Status { get; private init; }

		public Response Value { get; private init; }

		public HttpMessageHandlerMock(HttpStatusCode? status = null) =>
			(Status, Value) = (status ?? HttpStatusCode.OK, new(Rnd.Guid, Rnd.Int));

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			HandleAsync(request, cancellationToken);

		public abstract Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken);
	}

	public abstract class LoggerMock : ILogger<RqliteClient>
	{
		public abstract IDisposable? BeginScope<TState>(TState state) where TState : notnull;

		public bool IsEnabled(LogLevel logLevel) => true;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
			Log(logLevel, formatter(state, exception), exception);

		public abstract void Log(LogLevel logLevel, string message, Exception? exception = null);
	}
}
