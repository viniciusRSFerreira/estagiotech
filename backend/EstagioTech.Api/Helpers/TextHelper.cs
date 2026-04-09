using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EstagioTech.Api.Helpers;

public static partial class TextHelper
{
    private static readonly string[] BadDescriptionFragments =
    [
        "o maior portal de vagas",
        "noticias e dicas de carreira",
        "observacoes do estagio:",
        "porte da empresa:",
        "area de atuacao:",
        "ramo da empresa:"
    ];

    private static readonly string[] GenericRequirementLabels =
    [
        "idiomas:",
        "requisitos obrigatorios:",
        "registro profissional:",
        "carteira de habilitacao:",
        "requisitos:",
        "requisitos especificos:",
        "conhecimentos:",
        "cnh:",
        "idioma:"
    ];

    public static string CleanTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return string.Empty;

        return TitleIdSuffixRegex().Replace(title, string.Empty).Trim();
    }

    public static string CleanDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return string.Empty;

        var cleaned = NormalizeWhitespace(description);
        if (cleaned.Length < 40)
            return string.Empty;

        var normalized = NormalizeForComparison(cleaned);
        if (BadDescriptionFragments.Any(fragment => normalized.Contains(fragment, StringComparison.Ordinal)))
            return string.Empty;

        var labelMatches = DescriptionLabelRegex().Matches(normalized).Count;
        if (labelMatches >= 3)
            return string.Empty;

        var separators = cleaned.Count(character => character == ':' || character == '|');
        if (separators >= 4 && cleaned.Length < 220)
            return string.Empty;

        return cleaned;
    }

    public static List<string> CleanRequirements(List<string> requirements)
    {
        if (requirements == null || requirements.Count == 0)
            return [];

        return requirements
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(NormalizeWhitespace)
            .Where(item => item.Length >= 6)
            .Where(item => !IsGenericRequirementLabel(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string NormalizeWhitespace(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return string.Join(" ", value
            .Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Trim();
    }

    public static string NormalizeForComparison(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var buffer = new char[normalized.Length];
        var index = 0;

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            buffer[index++] = char.ToLowerInvariant(character);
        }

        return new string(buffer, 0, index);
    }

    private static bool IsGenericRequirementLabel(string requirement)
    {
        var normalized = NormalizeForComparison(requirement);
        return GenericRequirementLabels.Any(label => normalized.Equals(label, StringComparison.Ordinal) || normalized.StartsWith(label, StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\s*-\s*\d{5,}$", RegexOptions.Compiled)]
    private static partial Regex TitleIdSuffixRegex();

    [GeneratedRegex(@"(porte da empresa:|observacoes do estagio:|area de atuacao:|ramo da empresa:|atividades:)", RegexOptions.Compiled)]
    private static partial Regex DescriptionLabelRegex();
}
