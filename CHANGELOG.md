# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Added `StronglyTypedIdGenerator`, a Roslyn incremental generator that turns `[StronglyTypedId]` partial structs into Guid, Int64, Int32 or String backed ids with equality, `IParsable`, a System.Text.Json converter and an optional EF Core value converter, with diagnostics `STI001` and `STI002`.
- Initial project structure from the factory utility template.
