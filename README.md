# strongly-typed-ids-generator

[![CI](https://github.com/Trysac/u607-strongly-typed-ids-generator/actions/workflows/ci.yml/badge.svg)](https://github.com/Trysac/u607-strongly-typed-ids-generator/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Passing an order id where a customer id is expected compiles when both are `Guid`. This Roslyn incremental source generator turns one attribute on a `partial struct` into its own value type over `Guid`, `Int64`, `Int32` or `String`, with equality, ordering, `IParsable<T>`, a `System.Text.Json` converter and an optional EF Core `ValueConverter`. The generated code uses no reflection.

## Install

The package is not published. Build the generator from the repository and reference the built DLL as an analyzer:

```bash
git clone https://github.com/Trysac/u607-strongly-typed-ids-generator.git
dotnet build u607-strongly-typed-ids-generator/src/Library.csproj -c Release
```

```xml
<ItemGroup>
  <Analyzer Include="path/to/u607-strongly-typed-ids-generator/src/bin/Release/net10.0/Trysac.StronglyTypedIdsGenerator.dll" />
</ItemGroup>
```

This runs the generator inside `dotnet build` with the .NET 10 SDK compiler. Not covered: Visual Studio's own analyzer host, which needs a `netstandard2.0` assembly, and packaging under `analyzers/dotnet/cs` in a NuGet package. The project targets `net10.0`, so that host cannot load it.

The attribute and the `Backing` enum are emitted into your compilation as internal types (via `RegisterPostInitializationOutput`) in the namespace `Trysac.StronglyTypedIdsGenerator`.

## Usage

```csharp
using Trysac.StronglyTypedIdsGenerator;

[StronglyTypedId] public readonly partial struct OrderId;

var order = OrderId.New();
System.Console.WriteLine(order == OrderId.Parse(order.ToString()));
```

## Public API summary

- `[StronglyTypedId]`, `[StronglyTypedId(Backing.Int64)]`, `Backing.Int32`, `Backing.String`. The default backing is `Guid`.
- Generated members: `Value`, `Empty`, `==`/`!=`, `IEquatable`, `IComparable`, culture-independent `ToString()`, `Parse`, `TryParse` (`IParsable<T>`).
- `New()` exists only for `Guid` backing.
- `Parse` throws `FormatException` on invalid text; `TryParse` returns `false`. Parsing is culture independent. String ids are ordinal and never null.
- The JSON converter writes the plain value (`{"Id":7}` for an `Int64` id), reads it back and works as a dictionary key.
- `[StronglyTypedId(EfCore = true)]` generates `OrderId.EfValueConverter` when EF Core is referenced; otherwise the compilation gets diagnostic `STI002` and the type is still generated without the converter.
- A type, or a type containing it, that is not `partial` gets `STI001` on its name and nothing is generated.
- Different id types never compare: `new OrderId(a) == new CustomerId(a)` fails with `CS0019`. There are no implicit conversions.
- Public types of the library: `Backing` (enum). `StronglyTypedIdAttribute` exists only as emitted source.

Limits: composite ids, generic structs and record structs are skipped without a diagnostic. In a generic containing type the `JsonConverter` attribute is omitted, because C# does not allow type parameters in attribute arguments. Converters for other serializers or data mappers are not provided.

## Why not Vogen

Vogen is a widely used alternative that also generates value object wrappers with converters. This generator is smaller in scope: it covers the four backings above, `IParsable<T>` and the EF Core converter, and it uses no reflection in generated code.

## How to verify

```bash
dotnet restore Library.sln --locked-mode
dotnet test Library.sln
dotnet run --project scripts/Check --
```

The tests drive the real Roslyn compiler in memory and run the emitted code; the EF Core test uses an in-memory SQLite database. No network is used.

## Security

See [docs/SECURITY.md](docs/SECURITY.md) for the threat model and limits.

## License

MIT.
