# Architecture

`Trysac.StronglyTypedIdsGenerator` is a Roslyn incremental source generator (`IIncrementalGenerator`), class `StronglyTypedIdGenerator`.

## Pipeline

1. `RegisterPostInitializationOutput` emits the internal `Backing` enum and the `StronglyTypedIdAttribute` into the consuming compilation.
2. `ForAttributeWithMetadataName` selects non-generic struct declarations carrying the attribute (`IdModelFactory`). The transform reads the backing, the `EfCore` flag, the namespace and the chain of containing types, checks that every declaration is `partial`, and whether EF Core's `ValueConverter<,>` is referenced. It returns a value-equatable `IdModel` record (strings, enums and bools only, no symbols or locations). The step is named `StronglyTypedIds`, so an edit in an unrelated file leaves it `Cached` or `Unchanged`.
3. `RegisterSourceOutput` reports `STI001` (not partial: nothing is generated) or `STI002` (`EfCore = true` without EF Core: the type is still generated without the converter) and renders the source with `IdRenderer`.

## Generated code

A partial struct with a readonly field, a constructor, `Value`, `Empty`, `IEquatable`, `IComparable`, `==`/`!=`, culture-independent `ToString`, `Parse`/`TryParse` (`IParsable<T>`), a nested `System.Text.Json` converter (value and property-name forms) and optionally `EfValueConverter`. There are no implicit conversions.

## Project target

The project is fixed to `net10.0`. Rule `RS1041` is suppressed in source with a justification. The generator runs in `dotnet build` through an `Analyzer` item; Visual Studio's host and `analyzers/dotnet/cs` packaging are not covered.

## Tests

`tests/Harness.cs` builds compilations from the runtime's reference assemblies, runs the generator with step tracking, and loads the emitted assembly to call probe methods. Nothing uses the network.
