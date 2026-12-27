# Emit the attribute with post-initialization output and cache a plain-data model

Status: accepted (generated, pending human review)

## Context

Strongly typed ids need an attribute the user writes, generated code for each marked struct, and a generator that stays fast in the IDE and in builds. The project file is fixed on net10.0 and the component runs through an Analyzer item in dotnet build.

## Decision

The attribute and Backing enum are emitted as internal source with RegisterPostInitializationOutput, so no runtime assembly is needed and types in different assemblies do not clash. ForAttributeWithMetadataName feeds a model that holds only strings, enums and bools (plus a span-based diagnostic record), so the pipeline cache compares by value. STI001 suppresses generation, STI002 does not. The rendered source comes from one template with per-backing fragments and no reflection. RS1041 is suppressed with a justification.

## Consequences

An edit in an unrelated file leaves the step Cached or Unchanged. The generated code compiles without warnings in nested, namespaced and global positions. Generic structs and record structs are ignored, and inside generic containing types the JsonConverter attribute is omitted (CS0416). Visual Studio's host and analyzers/dotnet/cs packaging are not covered because the assembly targets net10.0.
