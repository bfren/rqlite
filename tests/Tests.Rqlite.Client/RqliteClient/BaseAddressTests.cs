// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Rqlite.Client.RqliteClientTests.BaseAddressTests;

// HttpClient drops a path in the base address if a request path starts with a slash, and drops its last part if the
// base address doesn't end with one. These check the address that the handler receives, for every way to make a
// client (#121)
public class when_requests_are_sent
{
	private const string ClientName =
		"db";

	/// <summary>
	/// Base addresses, and what every request to them starts with.
	/// </summary>
	public static TheoryData<string, string> BaseAddresses { get; } =
		new()
		{
			{ "http://host:4001", "http://host:4001/" },
			{ "http://host:4001/", "http://host:4001/" },
			{ "http://host/rqlite", "http://host/rqlite/" },
			{ "http://host/rqlite/", "http://host/rqlite/" },
			{ "http://host/data/rqlite", "http://host/data/rqlite/" },
			// the slash has to go after the path, not at the end of the text
			{ "http://host/rqlite?key=/", "http://host/rqlite/" }
		};

	private static IServiceCollection GetServices(params (string key, string value)[] settings)
	{
		var config = new ConfigurationBuilder()
			.AddInMemoryCollection(settings.ToDictionary(x => $"Rqlite:{x.key}", x => (string?)x.value))
			.Build();
		var services = new ServiceCollection();
		_ = services.AddLogging();
		_ = services.AddSingleton<IConfiguration>(config);
		return services.AddRqlite();
	}

	private static async Task SendsTo(
		string expected, IServiceCollection services, Func<IRqliteClientFactory, IRqliteClient> createClient
	)
	{
		// Arrange
		var token = TestContext.Current.CancellationToken;
		var handler = new RecordingHandler();
		_ = services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => handler));
		using var provider = services.BuildServiceProvider();
		using var client = createClient(provider.GetRequiredService<IRqliteClientFactory>());

		// Act
		_ = await client.ExecuteAsync(Rnd.Str, token);
		_ = await client.QueryAsync<int>(Rnd.Str, token);
		_ = await client.GetScalarAsync<int>(Rnd.Str, token);
		_ = await client.GetStatusAsync(token);

		// Assert
		Assert.Equal(
			[
				$"{expected}db/execute?transaction",
				$"{expected}db/query?associative",
				$"{expected}db/query",
				$"{expected}status"
			],
			handler.Addresses
		);
	}

	[Theory]
	[MemberData(nameof(BaseAddresses))]
	public Task named_client_keeps_path_in_its_own_address(string baseAddress, string expected) =>
		SendsTo(
			expected,
			GetServices(("BaseAddress", "http://global/path"), ($"Clients:{ClientName}:BaseAddress", baseAddress)),
			factory => factory.CreateClient(ClientName)
		);

	[Theory]
	[MemberData(nameof(BaseAddresses))]
	public Task named_client_keeps_path_in_global_address(string baseAddress, string expected) =>
		SendsTo(
			expected,
			GetServices(("BaseAddress", baseAddress), ($"Clients:{ClientName}:TimeoutInSeconds", "5")),
			factory => factory.CreateClient(ClientName)
		);

	// Settings an app makes with AddHttpClient() win (#116), so the slash can't be added only to Rqlite's own settings
	[Theory]
	[MemberData(nameof(BaseAddresses))]
	public Task named_client_keeps_path_in_address_set_by_app(string baseAddress, string expected)
	{
		var services = GetServices(($"Clients:{ClientName}:BaseAddress", "http://client/path"));
		_ = services.AddHttpClient(ClientName, http => http.BaseAddress = new(baseAddress));
		return SendsTo(expected, services, factory => factory.CreateClient(ClientName));
	}

	[Theory]
	[MemberData(nameof(BaseAddresses))]
	public Task unnamed_client_keeps_path_in_global_address(string baseAddress, string expected) =>
		SendsTo(expected, GetServices(("BaseAddress", baseAddress)), factory => factory.CreateClient());

	// The built-in default address has no path, and is used whatever the settings say
	[Fact]
	public Task client_with_defaults_uses_default_address() =>
		SendsTo(
			"http://localhost:4001/",
			GetServices(("BaseAddress", "http://global/path")),
			factory => factory.CreateClientWithDefaults()
		);

	private sealed class RecordingHandler : HttpMessageHandler
	{
		public List<string> Addresses { get; } = [];

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request, CancellationToken cancellationToken
		)
		{
			Addresses.Add(request.RequestUri!.AbsoluteUri);
			return Task.FromResult(new HttpResponseMessage { Content = new StringContent("{}") });
		}
	}
}
