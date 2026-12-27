# Testing

## Running

```sh
dotnet test Library.sln                # xUnit and FsCheck tests
dotnet run --project scripts/Check --  # every gate, as CI runs it
```

## Tests that exist

- `tests/Harness.cs`: shared helper. Builds compilations from the runtime's reference assemblies, runs the generator with step tracking and loads the emitted assembly to call probe methods.
- `tests/GenerationTests.cs`: generator output, diagnostics `STI001` and `STI002`, incremental step status, and the `CS0019` cross-type comparison.
- `tests/BehaviorTests.cs`: behavior of the generated types (parsing, equality, ordering, JSON, dictionary keys, EF Core round trip in SQLite, nested and global-namespace types compiled with `TreatWarningsAsErrors`).
- `tests/IdPropertiesTests.cs`: property-based tests (FsCheck) of invariants such as round trips.
- `ReadmeExampleRuns` mirrors the README usage example.

## Policy

- Tests exercise the public API and assert returned values, thrown exceptions and messages.
- Tests are deterministic: no network, no wall clock, no dependence on test order.

## Layout

Tests live in `tests/` in the namespace `Trysac.StronglyTypedIdsGenerator.Tests`. Fixtures go in `tests/fixtures/` and are copied next to the test assembly.
