# Security notes

## Threat model

`Trysac.StronglyTypedIdsGenerator` is a pure library without I/O. It runs inside the compiler and emits C# source.

Defended:

- **Supply chain**: the only runtime dependency is `Microsoft.CodeAnalysis.CSharp` 5.x; packages are pinned in `packages.lock.json` and restored in locked mode. Dependencies are checked with `dotnet list package --vulnerable` and OSV-Scanner in the gates.
- **Leaked secrets**: `gitleaks` runs locally and in CI; `.env` files are git-ignored.
- **Insecure code**: the .NET analyzers (`latest-recommended`, including security rules) run with warnings as errors.
- **Invalid input**: `Parse` throws `FormatException` on invalid text and `TryParse` returns `false`; string ids are never null. Parsing is culture independent.

Not defended:

- The generator does not sandbox the code that uses it; it trusts the consuming project's source.
- `Parse` and the JSON converter accept any value of the backing type; the library does not check business rules for ids.
- Nothing is deserialized with `BinaryFormatter`; the library does not read files or the network.
- Packaging and publishing to NuGet are not implemented; the package is not published.

To report a vulnerability, see [SECURITY.md](../SECURITY.md).
