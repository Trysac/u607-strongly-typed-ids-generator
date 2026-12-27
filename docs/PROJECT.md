# Project record

## Objective

Give C# developers strongly typed identifiers through one attribute: a `partial struct` becomes its own value type over `Guid`, `Int64`, `Int32` or `String`, with equality, parsing, a JSON converter and an optional EF Core converter, without reflection in the generated code.

## Scope

- In scope: the public API documented in [README.md](../README.md): `StronglyTypedIdAttribute`, `Backing`, and the generator `StronglyTypedIdGenerator`.
- Out of scope: composite ids, generic structs, record structs, and converters for other serializers or data mappers.

## Timeline

| Date | Event                                                 |
| ---- | ----------------------------------------------------- |
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric                  | Value               |
| ----------------------- | ------------------- |
| Tokens (input / output) | 456829 / 101733     |
| Hours (human)           | pending measurement |
| Cost (USD)              | 0.7498              |
