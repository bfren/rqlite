# Rqlite - Development Guidelines for Claude Code

## Project Overview

**Rqlite** is an unofficial .NET client for [rqlite](https://rqlite.io):

- **Rqlite.Client** (NuGet package `Rqlite`) - `IRqliteClientFactory` and `IRqliteClient`, registered with `services.AddRqlite()`; execute, query and scalar calls with parameters and transactions, returning Wrap `Result` values
- **Rqlite.Internal** - request and response types shared by the client (visible to `Rqlite.Client` through `InternalsVisibleTo`)

Published on [NuGet](https://www.nuget.org/packages/rqlite/). User documentation is at [bfren.github.io/rqlite](https://bfren.github.io/rqlite), built from `docs/` by docfx.

## Shared rules

The shared bfren .NET rules come from the `dotnet` plugin in [bfren/dotnet](https://github.com/bfren/dotnet), turned on in `.claude/settings.json`. This file adds only what is specific to Rqlite.

- The solution is `Rqlite.slnx`.
- File header: `// Rqlite: Client for .NET` / `// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023`.
- Rqlite targets **.NET 11** only (`net11.0`, set in each folder's `Directory.Build.props`). `global.json` pins the .NET 11 SDK (11.0.100, `rollForward: latestFeature`).

## Rqlite-specific notes

- `apps/ConsoleApp` and `apps/ReadmeApp` need a running rqlite node: `./run.sh` starts one in Docker on port 4001. `jeebsconfig-secrets.json` is git-ignored and optional.
- xUnit1051 is off in `tests`: it fires on NSubstitute `Received().SendAsync(...)` checks, where passing a token would stop the call matching.
