using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Trysac.StronglyTypedIdsGenerator;

/// <summary>Builds the cacheable model of an id from the syntax and semantic information.</summary>
internal static class IdModelFactory
{
    private const string EfConverterMetadataName = "Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter`2";

    internal static IdModel Create(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var syntax = (StructDeclarationSyntax)context.TargetNode;
        var symbol = (INamedTypeSymbol)context.TargetSymbol;

        var backing = Backing.Guid;
        var efCore = false;
        var attribute = context.Attributes[0];
        if (attribute.ConstructorArguments.Length > 0
            && attribute.ConstructorArguments[0].Value is int raw
            && Enum.IsDefined((Backing)raw))
        {
            backing = (Backing)raw;
        }

        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == "EfCore" && argument.Value.Value is true)
            {
                efCore = true;
            }
        }

        var headers = new List<string>();
        var genericContainer = false;
        for (var outer = symbol.ContainingType; outer is not null; outer = outer.ContainingType)
        {
            headers.Insert(0, Header(outer));
            genericContainer |= outer.TypeParameters.Length > 0;
        }

        var allPartial = IsPartial(syntax) && syntax.Ancestors().OfType<TypeDeclarationSyntax>().All(IsPartial);
        var hasEf = context.SemanticModel.Compilation.GetTypeByMetadataName(EfConverterMetadataName) is not null;

        DiagnosticInfo? problem = null;
        if (!allPartial)
        {
            problem = Describe(StronglyTypedIdGenerator.NotPartialId, syntax);
        }
        else if (efCore && !hasEf)
        {
            problem = Describe(StronglyTypedIdGenerator.EfCoreMissingId, syntax);
        }

        var ns = symbol.ContainingNamespace is { IsGlobalNamespace: false } containing ? containing.ToDisplayString() : null;
        return new IdModel(
            HintName(symbol.ToDisplayString()),
            ns,
            string.Join('\n', headers),
            symbol.Name,
            backing,
            efCore && hasEf,
            !genericContainer,
            problem);
    }

    private static string HintName(string display)
    {
        var hash = 2166136261u;
        var text = new System.Text.StringBuilder();
        foreach (var c in display)
        {
            hash = unchecked((hash ^ c) * 16777619u);
            text.Append(char.IsLetterOrDigit(c) ? c : '_');
        }

        return text + "_" + hash.ToString("x8", System.Globalization.CultureInfo.InvariantCulture) + ".g.cs";
    }

    private static bool IsPartial(TypeDeclarationSyntax declaration) => declaration.Modifiers.Any(SyntaxKind.PartialKeyword);

    private static DiagnosticInfo Describe(string id, StructDeclarationSyntax syntax)
    {
        var location = syntax.Identifier.GetLocation();
        var line = location.GetLineSpan();
        return new DiagnosticInfo(id, line.Path, location.SourceSpan, line.Span);
    }

    private static string Header(INamedTypeSymbol type)
    {
        var keyword = type.IsRecord
            ? (type.TypeKind == TypeKind.Struct ? "record struct" : "record")
            : type.TypeKind switch
            {
                TypeKind.Struct => "struct",
                TypeKind.Interface => "interface",
                _ => "class",
            };
        var name = type.TypeParameters.Length == 0
            ? type.Name
            : type.Name + "<" + string.Join(", ", type.TypeParameters.Select(parameter => parameter.Name)) + ">";
        return "partial " + keyword + " " + name;
    }
}
