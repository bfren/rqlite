# Querying

The library is fully asynchronous so the easiest way to interact with it is to use `async/await`.

## Passing Parameters

Use `:name` in the SQL, and pass the value in an object with a property of the same name:

```csharp
var items = await client.QueryAsync<Item>("SELECT * FROM item WHERE name = :name", new { name });
```

The names must match exactly, including upper and lower case. If one doesn't, such as `new { Name }` for `:name`, **rqlite uses NULL and returns no error**. A naming policy in the [JSON options](configuration.md#json-options) changes the names that are sent.

Don't pass a list of numbers for `IN (:ids)`: rqlite reads an array of numbers from 0 to 255 as [bytes](#bytes), so `IN` matches nothing, and **`NOT IN` matches every row**. Pass the list as JSON text instead:

```csharp
using System.Text.Json;

var ids = JsonSerializer.Serialize(new[] { 1, 2 });
var items = await client.QueryAsync<Item>("SELECT * FROM item WHERE id IN (SELECT value FROM json_each(:ids))", new { ids });
```

Don't pass a string on its own: `ExecuteAsync` and `QueryAsync` run each separate string as an SQL statement. Two separate strings don't compile, but **three or more do, and every one is run as SQL**. To run two statements, pass an array: `client.ExecuteAsync(["...", "..."])`.

## Bytes

A `byte[]` parameter is stored as a BLOB, which needs rqlite 8.31.0 or later: an older node rejects the request. Use a column declared `BLOB`, and it reads back as the same bytes:

```csharp
await client.ExecuteAsync("CREATE TABLE file (id INTEGER PRIMARY KEY, data BLOB)");

var data = new byte[] { 1, 2, 3 };
await client.ExecuteAsync("INSERT INTO file (data) VALUES (:data)", new { data });
var saved = await client.GetScalarAsync<byte[]>("SELECT data FROM file WHERE id = 1");
```

From a `TEXT` or untyped column, or an expression such as `MAX(data)`, rqlite returns a BLOB in a form that can't be read as `byte[]`: it fails, **or gives the wrong bytes without an error**. Use `hex()` there, and read it as a string:

```csharp
var hex = await client.GetScalarAsync<string>("SELECT hex(MAX(data)) FROM file");
var max = hex.Map(x => Convert.FromHexString(x));
```

Up to version 2.0.0-beta.7, `byte[]` was stored as base64 text. Those values still read as the same bytes (but not with `hex()`), and `WHERE data = :data` doesn't match them until you save them again.

Use `byte[]` and not another type that holds bytes. `Memory<byte>` and `ReadOnlyMemory<byte>` parameters are still stored as base64 text. `List<byte>` and `ImmutableArray<byte>` are stored as a BLOB, but reading them back returns a failure.

To keep storing base64 text, such as when your bytes are in a `TEXT` column or your node is older than 8.31.0, add .NET's own converter when you register Rqlite. Any converter you add for `byte[]` is used instead of the default one:

```csharp
using System.Text.Json;

services.Configure<RqliteOptions>(opt =>
    opt.JsonOptions.Converters.Add(JsonSerializerOptions.Default.GetConverter(typeof(byte[])))
);
```

## Booleans

SQLite has no boolean type.  rqlite sends `true` or `false` for a column declared `BOOLEAN`, but `1` or `0` for an expression.  Both read as a `bool`, on its own or as a property:

```csharp
var exists = await client.GetScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM file WHERE id = 1)");
```

Any other value, such as `2`, returns a failure.  A converter you add for `bool` is used instead of the default one.

## Cancelling

Every method takes a `CancellationToken` as its last argument. To pass one with several statements, put them in an array: `client.ExecuteAsync(["...", "..."], cancellationToken)`. In `client.ExecuteAsync("...", text, cancellationToken)`, `text` is sent as a parameter, not run as SQL.

With `asSingleTransaction`, put even one statement in an array: `client.ExecuteAsync(false, ["..."], cancellationToken)`.

If your own type converts to `string` implicitly, such as an ID type, `client.ExecuteAsync("...", id, cancellationToken)` sends that string, not the type's JSON. To send its JSON, name the argument: `param: id`.

Cancelling doesn't throw. It returns a failure whose `Kind` is `FailureKind.Cancelled` (`FailureKind.Timeout` for a timeout), or `None` from `GetStatusAsync` and `GetVersionAsync`. It doesn't undo a write: if rqlite has already received it, it still runs.
