# Changelog

All notable changes to Rqlite are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

Changes up to 1.1.11 are in the [GitHub release notes](https://github.com/bfren/rqlite/releases). Prereleases are not listed: each entry covers every change since the last stable release.

Rqlite 1.x is maintained on the `v1` branch: releases after 1.1.11 are listed in its [changelog](https://github.com/bfren/rqlite/blob/v1/CHANGELOG.md).

## [Unreleased]

## [2.0.0] - 2027-01-01

### Added

- Every method of `IRqliteClient` now takes a `CancellationToken`, which returns a failure whose `Kind` is `Cancelled`, or `None` from `GetStatusAsync` and `GetVersionAsync`, and doesn't throw. To pass one with several commands or queries, put them in an array: see [Cancelling](https://bfren.github.io/rqlite/docs/querying.html#cancelling) (#124).
- `RqliteOptions.JsonOptions` sets the JSON options for every client, so custom converters can be added when registering services: see [JSON Options](https://bfren.github.io/rqlite/docs/configuration.html#json-options) (#108).
- `1` and `0` from rqlite can now be read as a `bool`, so `GetScalarAsync<bool>("SELECT EXISTS(...)")` works, and so do `bool` properties in `QueryAsync`. Before, only a column declared `BOOLEAN` did (#147).
- The NuGet packages now have an icon, which is Rqlite's new logo (#159).

### Changed

- **Breaking:** Rqlite targets .NET 11 only, and no longer supports .NET 8, 9 or 10 (#74).
- **Breaking:** Rqlite now depends on [Wrap 3.0.0](https://github.com/bfren/wrap/releases/tag/v3.0.0) (was 1.x), whose `Result` types the client returns. [Moving from Wrap 2.x to 3.0](https://github.com/bfren/wrap/blob/main/docs/migration-v3.md) lists what version 3 changed (#74, #90, #99, #104, #110, #128, #169).
- **Breaking:** `ExecuteAsync` and `QueryAsync` no longer compile with exactly two separate strings, because the second was run as SQL, not sent as a parameter. Use `:name` in the SQL and pass `new { name }`, or pass an array to run two statements: see [Passing Parameters](https://bfren.github.io/rqlite/docs/querying.html#passing-parameters) (#120).
- **Breaking:** a `byte[]` parameter is now stored as a BLOB (was base64 text), which needs rqlite 8.31.0 or later and a column declared `BLOB`. Values already stored still read as the same bytes, but `WHERE data = :data` won't match them until they are saved again: see [Bytes](https://bfren.github.io/rqlite/docs/querying.html#bytes), which also says how to keep storing text (#123).
- **Breaking:** classes that implement `IRqliteClient` need the new `CancellationToken` parameters and overloads. Passing a method that gained an optional token as a delegate now needs a lambda, such as `() => client.GetVersionAsync()` (#124).
- **Breaking:** `RqliteStatusStore.SizeInBytes` is now a `long` (was an `int`), so the status of a node with over 2 GB of data can be read (#119).
- **Breaking:** Rqlite.Internal no longer has `IUriBuilder` (use `UriBuilder`), `UriBuilder.AddQueryVar(string key, string value)`, `QueryResponseResult<T>.Types`, the `Version` logging extension, or the `Response<T>` constructors that take an error message or an exception (#127, #147).
- **Breaking:** in Rqlite.Internal, the `Err` logging extension takes a Wrap `Failure` (was a `FailureValue`), `UriBuilder.QueryVars` is a `List<string>` of keys, and `ScalarResponseResult<T>` is now `ScalarResponseResult`, with `JsonElement` values (#74, #122, #127).
- **Behaviour:** `ExecuteAsync` now runs multiple parameterised commands in a single transaction by default, so if one fails, none are executed. To keep the old behaviour, pass `asSingleTransaction: false` as the first argument (#118).
- **Behaviour:** some failure messages have changed, so check any code that matches their text. Errors from rqlite start with `Errors:`, and exceptions have a fixed message such as `Exception while executing request.`, or `Exception while getting scalar.` when `GetScalarAsync` can't convert the value (#74, #122).
- **Behaviour:** a path in `BaseAddress` is now used, so if yours has one that isn't part of the node's address, remove it. In Rqlite.Internal, `UriBuilder.Build()` returns a path without a `/` at the start (#121).
- **Behaviour:** a client with an empty name in `RqliteOptions.Clients` now throws an `OptionsValidationException` when `IRqliteClientFactory` is first resolved, or any `HttpClient` is first created through `IHttpClientFactory`. Before, every unnamed `HttpClient` in the app was given that client's address and login (#134).
- **Behaviour:** a configuration value that can't be read, such as a timeout that isn't a number, no longer throws in `AddRqlite()`. It throws when `IRqliteClientFactory` is first resolved, or any `HttpClient` is first created through `IHttpClientFactory` (#116).
- **Behaviour:** `RqliteOptions` can no longer be configured using `IHttpClientFactory`, such as with `AddOptions<RqliteOptions>().Configure<IHttpClientFactory>(...)`, because it throws a circular dependency error. Use your own `HttpClient` there instead (#116).
- **Behaviour:** if you write an `RqliteStatus` as JSON, its property names are now the ones rqlite uses, such as `build` (was `Build`), unless your options already changed them (#151).
- **Behaviour:** `ExecuteAsync` no longer sends `wait`, which rqlite ignores on writes that aren't queued. Writes still finish before it returns, as before (#127).
- Microsoft.Extensions.Http and Microsoft.Extensions.Options.ConfigurationExtensions are updated to 11.0.1 (#74, #90).
- The package copyright reads "2023-" plus the current year, and the LICENSE links to https://mit.bfren.dev/2023 (#82, #88).
- Property doc summaries start with "Gets", so the IntelliSense text reads consistently (#88).

### Fixed

- `AuthString` now works: the `Authorization` header is sent with the `Basic` scheme, so clients can connect to a node that has basic auth turned on (#110).
- `RqliteOptions.Client.ToString()` no longer shows the username and password in `AuthString`: a set value is written as `***`. Serialising the options, or logging them with a destructuring placeholder such as `{@Client}`, still does (#113).
- A request that fails as a whole, such as when leadership is lost during a write, now returns a failure with the error from rqlite, instead of OK with an empty list (#117).
- A failed request no longer returns OK, and `QueryAsync` no longer returns no rows, when `JsonOptions` is case sensitive, such as `new()` or `JsonSerializerOptions.Strict` (#151).
- When rqlite rejects a whole request, the failure and the Debug log now give rqlite's reason, such as `Request failed with status code 400: unsupported type 300.` The failure still holds the `HttpRequestException` (#153).
- When several results have the same error, the failure now shows every error from rqlite, instead of an unrelated exception (#117).
- `GetStatusAsync()` and `GetVersionAsync()` now log the error and return `None` when the request fails or times out, such as when a node is down, instead of throwing (#119).
- `GetVersionAsync()` now returns `None` when the response has no `build` section, instead of throwing a `NullReferenceException` (#147).
- `ExecuteAsync`, `QueryAsync` and `GetScalarAsync` now return a failure holding the exception when a parameter can't be serialised, such as `double.NaN`, instead of throwing (#122).
- `GetScalarAsync` now fails with `The value received was NULL.` when the only value is NULL, instead of a message about the number of values or a JSON error. `GetScalarAsync<Maybe<T>>` returns `None` (#122).
- `AddRqlite()` no longer disposes the app's configuration, so `appsettings.json` still reloads when it changes, and more sources can be added to `builder.Configuration` (#116).
- `AddRqlite()` now registers `IHttpClientFactory` when there are no named clients, so `IRqliteClientFactory` can be resolved without calling `AddHttpClient()` first (#111).
- `CreateClient()` now uses the global `BaseAddress`, `IncludeTimings` and `TimeoutInSeconds` when there are no named clients, instead of the built-in defaults. `CreateClientWithDefaults()` still ignores the configuration (#111).
- Clients added in code with `services.Configure<RqliteOptions>(...)` now have their base address and other settings, instead of every request failing (#116).
- Requests now keep any path in `BaseAddress`, with or without a trailing slash, so clients can reach a node behind a reverse proxy that uses a path, such as `http://proxy/rqlite` (#121).
- Client factories no longer share one set of JSON options, so using one factory doesn't stop converters being added to another (#108).
- Setting `UnmappedMemberHandling.Disallow` in `JsonOptions` no longer makes calls fail on rqlite's own response. It still applies to your own types (#147).
- Request bodies are no longer copied and decoded for logging when Debug logging is off, so large inserts use less memory (#125).
- Control characters, line and paragraph separators, and characters that change text direction are now written as `\uXXXX` in the Debug log. A value can no longer clear a terminal, look like a new line, or show the text after it reversed (#147, #149).
- Escaped quotes and backslashes in a request now stay escaped in the Debug log, so it always shows the same JSON values that were sent (#150).
- The `Err` logging extension in Rqlite.Internal now logs the failure's exception, and escapes the same characters as the Debug log (#147, #153).
- The README, which is also shown on NuGet, now has an example that compiles and logs the errors from rqlite, and setup steps that work (#126).

[Unreleased]: https://github.com/bfren/rqlite/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/bfren/rqlite/compare/v1.1.11...v2.0.0
