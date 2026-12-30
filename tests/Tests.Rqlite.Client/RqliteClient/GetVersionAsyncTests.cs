// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Net;

namespace Rqlite.Client.RqliteClientTests.GetVersionAsyncTests;

public class when_called : RqliteClientTests
{
	[Fact]
	public async Task requests_status()
	{
		// Arrange
		var (client, v) = Setup(content: Helpers.GetStatusHttpContent());

		// Act
		_ = await client.GetVersionAsync(TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(m =>
			m.Method == HttpMethod.Get
			&& m.RequestUri!.PathAndQuery.Contains("/status")
		), Arg.Any<CancellationToken>());
	}
}

public class when_status_returns_build_version : RqliteClientTests
{
	[Fact]
	public async Task returns_version_string()
	{
		// Arrange
		var version = Rnd.Str;
		var (client, _) = Setup(content: Helpers.GetStatusHttpContent(version));

		// Act
		var result = await client.GetVersionAsync(TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(version, result);
	}
}

public class when_response_is_not_successful : RqliteClientTests
{
	[Fact]
	public async Task returns_none()
	{
		// Arrange
		var (client, _) = Setup(status: HttpStatusCode.ServiceUnavailable);

		// Act
		var result = await client.GetVersionAsync(TestContext.Current.CancellationToken);

		// Assert
		result.AssertNone();
	}
}
