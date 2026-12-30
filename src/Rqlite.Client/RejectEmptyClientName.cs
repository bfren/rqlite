// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using Microsoft.Extensions.Options;

namespace Rqlite.Client;

// "" is also the name of the unnamed HttpClient, so a client with that name would give its address and login to every
// unnamed HttpClient in the app. Other names, even ones made of spaces, don't clash with it - #134
/// <summary>
/// Check that no client in <see cref="RqliteOptions.Clients"/> has an empty name.
/// </summary>
internal sealed class RejectEmptyClientName() : ValidateOptions<RqliteOptions>(
	name: Options.DefaultName,
	validation: options => !options.Clients.ContainsKey(Options.DefaultName),
	failureMessage: "A client in Rqlite settings (RqliteOptions.Clients) has an empty name. Give it a name: "
		+ ".NET uses the empty name for the unnamed HttpClient, so every unnamed HttpClient in the app would get "
		+ "this client's address and login."
);
