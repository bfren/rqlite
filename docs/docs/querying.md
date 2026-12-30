# Querying

The library is fully asynchronous so the easiest way to interact with it is to use `async/await`.

## Passing Parameters

Use `:name` in the SQL, and pass the value in an object with a property of the same name:

```csharp
var items = await client.QueryAsync<Item>("SELECT * FROM item WHERE name = :name", new { name });
```

Don't pass a string on its own: `ExecuteAsync` and `QueryAsync` run each separate string as an SQL statement. Two separate strings don't compile, but **three or more do, and every one is run as SQL**. To run two statements, pass an array: `client.ExecuteAsync(["...", "..."])`.

## Cancelling

Every method takes a `CancellationToken` as its last argument. To pass one with several statements, put them in an array: `client.ExecuteAsync(["...", "..."], cancellationToken)`. In `client.ExecuteAsync("...", text, cancellationToken)`, `text` is sent as a parameter, not run as SQL.

Cancelling doesn't throw. It returns a failure whose `Kind` is `FailureKind.Cancelled` (`FailureKind.Timeout` for a timeout), or `None` from `GetStatusAsync` and `GetVersionAsync`. It doesn't undo a write: if rqlite has already received it, it still runs.
