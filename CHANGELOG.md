# Changelog

All notable changes to Rqlite are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

Changes up to 1.1.11 are in the [GitHub release notes](https://github.com/bfren/rqlite/releases).

## [Unreleased]

### Added

- Every method of `IRqliteClient` now takes a `CancellationToken`: to pass one with several commands or queries, put them in an array, such as `client.ExecuteAsync(["...", "..."], cancellationToken)`. Cancelling doesn't throw: it returns a failure whose `Kind` is `Cancelled`, or `None` from `GetStatusAsync` and `GetVersionAsync` (#124).

- `1` and `0` from rqlite can now be read as a `bool`, so `GetScalarAsync<bool>("SELECT EXISTS(...)")` works, and so do `bool` properties in `QueryAsync`. Before, only a column declared `BOOLEAN` did. A converter you add for `bool` is still used instead (#147).

- The NuGet packages now have an icon, which is Rqlite's new logo (#159).

### Changed

- Rqlite now depends on [Wrap 3.0.0-rc.8](https://github.com/bfren/wrap/releases/tag/v3.0.0-rc.8) (was 3.0.0-rc.7) (#128).
- **Breaking:** Rqlite.Internal no longer has `IUriBuilder` (use `UriBuilder`), `QueryResponseResult<T>.Types`, or the `Response<T>` constructors that take an error message or an exception (#127).
- **Breaking:** Rqlite.Internal no longer has the `Version` logging extension, which nothing used (#147).
- **Breaking:** query vars in `UriBuilder` no longer have values: `AddQueryVar(string key, string value)` is removed, and `QueryVars` is a `List<string>` of keys (#127).
- **Breaking:** `ExecuteAsync` (with or without `asSingleTransaction`) and `QueryAsync` no longer compile with exactly two separate strings, such as `client.QueryAsync<Foo>("SELECT * FROM foo WHERE name = ?", input)`, because the second string was run as SQL, not sent as a parameter. To pass a value, use `:name` in the SQL and pass `new { name }`, or the tuple `("...", new { name })` after `asSingleTransaction`. To run two statements, pass an array: `["...", "..."]` (#120).
- **Breaking:** `RqliteStatusStore.SizeInBytes` is now a `long` (was an `int`), so the status of a node with over 2 GB of data can be read (#119).
- **Breaking:** classes that implement `IRqliteClient` need the new `CancellationToken` parameters and overloads. Passing `GetStatusAsync`, `GetVersionAsync`, `GetScalarAsync`, or `ExecuteAsync` or `QueryAsync` with `param`, as a delegate now needs a lambda, such as `() => client.GetVersionAsync()` (#124).
- **Breaking:** in Rqlite.Internal, `ScalarResponseResult<T>` is now `ScalarResponseResult`, and its `Values` are `JsonElement` values (#122).
- **Breaking:** a `byte[]` parameter is now stored as a BLOB (was base64 text). This needs rqlite 8.31.0 or later, and a column declared `BLOB`: from a `TEXT` or untyped column, or an expression such as `MAX(data)`, reading it fails or gives the wrong bytes. Values already stored stay as text and still read as the same bytes, but `WHERE data = :data` won't match them until they are saved again. To keep storing base64 text, or to use an older node, add `JsonSerializerOptions.Default.GetConverter(typeof(byte[]))` to `RqliteOptions.JsonOptions.Converters`: see [Bytes](https://bfren.github.io/rqlite/docs/querying.html#bytes) (#123).
- **Behaviour:** `ExecuteAsync` no longer sends `wait`, which rqlite ignores on writes that aren't queued. Writes still finish before it returns, as before (#127).
- **Behaviour:** a client with an empty name in `RqliteOptions.Clients` now throws an `OptionsValidationException` when `IRqliteClientFactory` is first resolved, or any `HttpClient` is first created through `IHttpClientFactory`. .NET uses the empty name for the unnamed `HttpClient`, so every unnamed `HttpClient` in the app was given that client's address and login (#134).
- **Behaviour:** `ExecuteAsync` now runs multiple parameterised commands in a single transaction by default, so if one fails, none are executed: to keep the old behaviour, pass `asSingleTransaction: false` as the first argument. Multiple commands without parameters already used a transaction, although the doc comment said they didn't (#118).
- **Behaviour:** when `GetScalarAsync` can't convert the value to the type asked for, the failure's message is now `Exception while getting scalar.` (was `Exception while executing request.`). It still holds the exception (#122).
- **Behaviour:** if you write an `RqliteStatus` as JSON, its property names are now the ones rqlite uses, such as `build` (was `Build`), unless your options already changed them (#151).
- **Behaviour:** a path in `BaseAddress` is now used. If yours has a path that isn't part of the node's address, remove it, because it was ignored until now. In Rqlite.Internal, `UriBuilder.Build()` returns a path without a `/` at the start (#121).

### Fixed

- `GetStatusAsync()` and `GetVersionAsync()` now log the error and return `None` when the request fails or times out, such as when a node is down, instead of throwing (#119).
- `ExecuteAsync`, `QueryAsync` and `GetScalarAsync` now return a failure holding the exception when a parameter can't be serialised, such as `double.NaN`, instead of throwing (#122).
- `GetScalarAsync` now fails with `The value received was NULL.` when the only value is NULL, instead of `Zero or multiple values received - required exactly one.` or a JSON error. `GetScalarAsync<Maybe<T>>` still returns `None` (#122).
- Requests now keep any path in `BaseAddress`, with or without a trailing slash, so clients can reach a node behind a reverse proxy that uses a path, such as `http://proxy/rqlite` (#121).
- Request bodies are no longer copied and decoded for logging when Debug logging is off, so large inserts use less memory (#125).
- `GetVersionAsync()` now returns `None` when the response has no `build` section, instead of throwing a `NullReferenceException` (#147).
- Setting `UnmappedMemberHandling.Disallow` in `RqliteOptions.JsonOptions` no longer makes calls fail on rqlite's own response. It still applies to your own types (#147).
- A failed request no longer returns OK, and `QueryAsync` no longer returns no rows, when `JsonOptions` is case sensitive, such as `new()` or `JsonSerializerOptions.Strict`. The client now reads rqlite's response the same way whatever the options are (#151).
- When rqlite rejects a whole request, the failure now gives the status code and rqlite's reason, such as `Request failed with status code 400: unsupported type 300.` (was `Exception while executing request.`), and the Debug log shows the reason. The failure still holds the `HttpRequestException`. If rqlite gives no reason, such as for a wrong password, nothing changes (#153).
- Control characters, line and paragraph separators, and characters that change text direction are now written as `\uXXXX` in the Debug log, for requests and responses. A value can no longer clear a terminal, look like a new line, or show the text after it reversed (#147, #149).
- Escaped quotes and backslashes in a request now stay escaped in the Debug log, so it always shows the same JSON values that were sent (#150).
- The `Err` logging extension in Rqlite.Internal now logs the failure's exception, and escapes the same characters as the Debug log (#147, #153).
- The README, which is also shown on NuGet, now has an example that compiles and logs the errors from rqlite, instead of `Errors: {errors}.`, and setup steps that work (#126).

## [2.0.0-beta.7] - 2026-12-30

### Added

- `RqliteOptions.JsonOptions` sets the JSON options for every client, so custom converters can be added when registering services (#108).

### Changed

- Rqlite now depends on [Wrap 3.0.0-rc.7](https://github.com/bfren/wrap/releases/tag/v3.0.0-rc.7) (was 3.0.0-rc.6) (#110).
- **Behaviour:** `RqliteOptions` can no longer be configured using `IHttpClientFactory`, such as with `AddOptions<RqliteOptions>().Configure<IHttpClientFactory>(...)`, because it throws a circular dependency error. Use your own `HttpClient` there instead (#116).
- **Behaviour:** a configuration value that can't be read, such as a timeout that isn't a number, no longer throws in `AddRqlite()`. It throws when `IRqliteClientFactory` is first resolved, or any `HttpClient` is first created through `IHttpClientFactory` (#116).

### Fixed

- Client factories no longer share one set of JSON options, so using one factory doesn't stop converters being added to another (#108).
- `AuthString` now works: the `Authorization` header is sent with the `Basic` scheme, so clients can connect to a node that has basic auth turned on (#110).
- `RqliteOptions.Client.ToString()` no longer shows the username and password in `AuthString`: a set value is written as `***`. Serialising the options, or logging them with a destructuring placeholder such as `{@Client}`, still does (#113).
- `AddRqlite()` now registers `IHttpClientFactory` when there are no named clients, so `IRqliteClientFactory` can be resolved without calling `AddHttpClient()` first (#111).
- `CreateClient()` now uses the global `BaseAddress`, `IncludeTimings` and `TimeoutInSeconds` when there are no named clients, instead of the built-in defaults. `CreateClientWithDefaults()` still ignores the configuration (#111).
- `AddRqlite()` no longer disposes the app's configuration, so `appsettings.json` still reloads when it changes, and more sources can be added to `builder.Configuration` (#116).
- Clients added in code with `services.Configure<RqliteOptions>(...)` now have their base address and other settings, instead of every request failing (#116).
- A request that fails as a whole, such as when leadership is lost during a write, now returns a failure with the error from rqlite, instead of OK with an empty list (#117).
- When several results have the same error, the failure now shows every error from rqlite, instead of `Exception while executing request.` (#117).

## [2.0.0-beta.5] - 2026-12-29

### Changed

- **Breaking:** Rqlite targets .NET 11 only, and no longer supports .NET 8, 9 or 10 (#74).
- **Breaking:** Rqlite now depends on [Wrap 3.0.0-rc.6](https://github.com/bfren/wrap/releases/tag/v3.0.0-rc.6) (was 1.3.0), whose `Result` types the client returns (#74, #90, #99, #104).
- **Breaking:** the `Err` logging extension in Rqlite.Internal takes a Wrap `Failure` instead of a `FailureValue` (#74).
- **Behaviour:** some failure messages have changed, so check any code that matches their text: errors from rqlite start with `Errors:`, and exceptions have a fixed message such as `Exception while executing request.` (#74).
- Microsoft.Extensions.Http and Microsoft.Extensions.Options.ConfigurationExtensions are updated to 11.0.1 (#74, #90).
- The package copyright reads "2023-" plus the current year, and the LICENSE links to https://mit.bfren.dev/2023 (#82, #88).
- Property doc summaries start with "Gets", so the IntelliSense text reads consistently (#88).

[Unreleased]: https://github.com/bfren/rqlite/compare/v2.0.0-beta.7...HEAD
[2.0.0-beta.7]: https://github.com/bfren/rqlite/compare/v2.0.0-beta.5...v2.0.0-beta.7
[2.0.0-beta.5]: https://github.com/bfren/rqlite/compare/v1.1.11...v2.0.0-beta.5
