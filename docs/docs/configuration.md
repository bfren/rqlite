# Configuration

Technically you don't need to add any configuration to use the library, if your Rqlite client instance is running on `localhost` on the default port `4001`.  This is like including the following in your `appsettings.json` file:

```json
{
    "Rqlite": {
        "DefaultClientName": "localhost",
        "Clients": {
            "localhost": {
                "BaseAddress": "http://localhost:4001",
                "IncludeTimings": false,
                "TimeoutInSeconds": 30
            }
        }
    }
}
```

With this config the following are functionally equivalent:

```csharp
using var client = factory.CreateClient();
using var client = factory.CreateClient("localhost");
// BaseAddress: http://localhost:4001
// IncludeTimings: false
// TimeoutInSeconds: 30
```

## Global Options

You can set global values for the base address, whether or not to include timings with each request, and the network timeout, which will affect all clients, e.g.

```json
{
    "Rqlite": {
        "BaseAddress": "http://db:4001",
        "IncludeTimings": true,
        "TimeoutInSeconds": 5
    }
}
```

With this config (i.e. no named clients) you would need to use:

```csharp
using var client = factory.CreateClient();
// BaseAddress: http://db:4001
// IncludeTimings: true
// TimeoutInSeconds: 5
```

If your node is behind a reverse proxy that uses a path, include the path in `BaseAddress`, with or without a trailing slash, e.g. `http://proxy/rqlite`.  Requests then go to `http://proxy/rqlite/db/query` and so on, so the proxy needs to remove `/rqlite` before it passes them to the node.

## Defining Clients

You can define named clients with different options:

```json
{
    "Rqlite": {
        "DefaultClientName": "default",
        "Clients": {
            "default": { },
            "auth": {
                "BaseAddress": "http://auth:4001",
                "TimeoutInSeconds": 10
            },
            "with_timings": {
                "IncludeTimings": true
            },
            "short_timeout": {
                "TimeoutInSeconds": 5,
            }
        }
    }
}
```

Hopefully by now it is fairly obvious what values these clients will have:

```csharp
using var clientDefault = factory.CreateClient();
// BaseAddress: http://localhost:4001
// IncludeTimings: false
// TimeoutInSeconds: 30

using var clientAuth = factory.CreateClient("auth");
// BaseAddress: http://auth:4001
// IncludeTimings: false
// TimeoutInSeconds: 10

using var clientAuth = factory.CreateClient("with_timings");
// BaseAddress: http://localhost:4001
// IncludeTimings: true
// TimeoutInSeconds: 30

using var clientAuth = factory.CreateClient("short_timeout");
// BaseAddress: http://localhost:4001
// IncludeTimings: false
// TimeoutInSeconds: 5
```

## JSON Options

To change how values are read and written as JSON, such as by adding a custom converter, configure `RqliteOptions.JsonOptions` when you register Rqlite:

```csharp
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Rqlite.Client;

services.AddRqlite();
services.Configure<RqliteOptions>(opt =>
    opt.JsonOptions.Converters.Add(new JsonStringEnumConverter())
);
```

These options are used by every client. You can call `Configure` more than once, and each call adds to the same options.

They apply to parameters as well as to your own types, so a naming policy also renames parameters. With `JsonNamingPolicy.SnakeCaseLower`, `new { firstName }` is sent as `first_name`: use `:first_name` in the SQL, because **rqlite uses NULL for `:firstName` and returns no error**.

Add converters here and not through `IRqliteClientFactory.JsonOptions`: the options become read-only once a client has made a request, so adding a converter after that throws an `InvalidOperationException`.
