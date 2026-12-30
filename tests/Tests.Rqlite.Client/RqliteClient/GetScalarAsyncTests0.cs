// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using NSubstitute.ExceptionExtensions;
using UriBuilder = Rqlite.Internal.Request.UriBuilder;

namespace Rqlite.Client.RqliteClientTests.GetScalarAsyncTests;

public class when_called
{
	public class sends_request : RqliteClientTests
	{
		[Fact]
		public async Task with_content_serialised_as_json()
		{
			// Arrange
			var command = Rnd.Str;
			var builder = new UriBuilder(Rnd.Str);
			var send = Helpers.GetScalarSubstitute();
			var expected = Json(command);

			// Act
			_ = await RqliteClient.GetScalarAsync<string, int>(command, builder, Helpers.JsonOptions, send);

			// Assert
			await send.Received().Invoke(Arg.Is<HttpRequestMessage>(m =>
				expected == Helpers.ReadContent(m)
			));
		}

		[Fact]
		public async Task as_http_post()
		{
			// Arrange
			var builder = new UriBuilder(Rnd.Str);
			var send = Helpers.GetScalarSubstitute();

			// Act
			_ = await RqliteClient.GetScalarAsync<string, int>(Rnd.Str, builder, Helpers.JsonOptions, send);

			// Assert
			await send.Received().Invoke(Arg.Is<HttpRequestMessage>(m =>
				HttpMethod.Post == m.Method
			));
		}

		[Fact]
		public async Task with_built_uri()
		{
			// Arrange
			var path = Rnd.Str;
			var key = Rnd.Str;
			var builder = new UriBuilder(path);
			builder.AddQueryVar(key);
			var expected = $"/{path}?{key}";
			var send = Helpers.GetScalarSubstitute();

			// Act
			_ = await RqliteClient.GetScalarAsync<string, int>(Rnd.Str, builder, Helpers.JsonOptions, send);

			// Assert
			await send.Received().Invoke(Arg.Is<HttpRequestMessage>(m =>
				expected == m.RequestUri!.OriginalString
			));
		}

		[Fact]
		public async Task returns_correct_RqliteScalarResponse()
		{
			// Arrange
			var commands = new[] { Rnd.Str, Rnd.Str };
			var builder = new UriBuilder(Rnd.Str);
			var expected = Rnd.Int;
			var send = Helpers.GetScalarSubstitute(expected);

			// Act
			var result = await RqliteClient.GetScalarAsync<string[], int>(commands, builder, Helpers.JsonOptions, send);

			// Assert
			var actual = result.AssertOk();
			Assert.Equivalent(expected, actual);
		}
	}

	public class and_send_throws_exception
	{
		[Fact]
		public async Task returns_RqliteScalarResponse_with_error()
		{
			// Arrange
			var builder = new UriBuilder(Rnd.Str);
			var expected = new ArgumentNullException(Rnd.Str);
			var send = Helpers.GetScalarSubstitute();
			send.Invoke(default!).ThrowsAsyncForAnyArgs(expected);

			// Act
			var result = await RqliteClient.GetScalarAsync<string, int>(Rnd.Str, builder, Helpers.JsonOptions, send);

			// Assert
			_ = result.AssertFailure(expected);
		}
	}
}
