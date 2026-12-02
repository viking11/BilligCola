using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BilligCola.Pricing;

/// <summary>Decides whether an offer's text is about a product such as "Pepsi Max" or "Coca-Cola".</summary>
public static partial class ProductMatcher
{
    // Flavour variants that are excluded unless IncludeVariants is set,
    // e.g. "Coca-Cola Zero" or "Pepsi Max Lime". "Coca-Cola eller Coca-Cola Zero" still matches.
    private static readonly string[] Variants =
    [
        "zero sugar", "zero", "light", "cherry", "vanilla", "vanilje", "lime", "mango", "citrus",
        "raspberry", "hindbær", "ginger", "uden sukker", "cream", "strawberry", "caffeine free", "koffeinfri",
    ];

    public static bool Matches(string product, string? text, bool includeVariants)
    {
        var p = Normalize(product);
        var t = Normalize(text ?? "");
        if (p.Length == 0)
            return false;

        var productRx = new Regex($@"\b{Regex.Escape(p)}\b");
        if (!productRx.IsMatch(t))
            return false;
        if (includeVariants)
            return true;

        var variantRx = new Regex($@"\b{Regex.Escape(p)}\s+(?:{string.Join("|", Variants.Select(Regex.Escape))})\b");
        return productRx.IsMatch(variantRx.Replace(t, " # "));
    }

    /// <summary>Lower-case, strip accents, treat hyphens as spaces and collapse whitespace.</summary>
    internal static string Normalize(string s)
    {
        var decomposed = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c == '-' ? ' ' : c);
        return Whitespace().Replace(sb.ToString().Normalize(NormalizationForm.FormC), " ").Trim();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
