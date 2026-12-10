# Changelog

All notable changes to Rqlite are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

Changes up to 2.0.0-beta.3 are in the [GitHub release notes](https://github.com/bfren/rqlite/releases).

## [Unreleased]

## [2.0.0-beta.4] - 2026-12-10

### Changed

- **Breaking:** Rqlite now depends on [Wrap 3.0.0-beta.2](https://github.com/bfren/wrap/releases/tag/v3.0.0-beta.2) (was 2.0.0-rc.2), whose `Result` types the client returns (#90).
- Microsoft.Extensions.Http and Microsoft.Extensions.Options.ConfigurationExtensions are updated to 11.0.1 (#90).
- The package copyright reads "2023-" plus the current year, and the LICENSE links to https://mit.bfren.dev/2023 (#82, #88).
- Property doc summaries start with "Gets", so the IntelliSense text reads consistently (#88).

[Unreleased]: https://github.com/bfren/rqlite/compare/v2.0.0-beta.4...HEAD
[2.0.0-beta.4]: https://github.com/bfren/rqlite/compare/v2.0.0-beta.3...v2.0.0-beta.4
