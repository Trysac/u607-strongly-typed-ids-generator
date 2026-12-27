using Microsoft.CodeAnalysis.Text;

namespace Trysac.StronglyTypedIdsGenerator;

/// <summary>A value-equatable description of a diagnostic, so that the pipeline can cache it.</summary>
internal sealed record DiagnosticInfo(string Id, string Path, TextSpan Span, LinePositionSpan LineSpan);

/// <summary>A value-equatable description of one strongly typed id to generate.</summary>
internal sealed record IdModel(
    string Hint,
    string? Namespace,
    string Containers,
    string Name,
    Backing Backing,
    bool EfConverter,
    bool EmitJsonAttribute,
    DiagnosticInfo? Problem);
