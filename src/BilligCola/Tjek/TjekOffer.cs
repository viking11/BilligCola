using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BilligCola.Tjek;

// Subset of the offer objects returned by https://squid-api.tjek.com/v2/offers/search
// (the API behind etilbudsavis.dk / eTilbudsavisen). Property names are snake_case.

public sealed record TjekOffer(
    string Id,
    string? Heading,
    string? Description,
    TjekPricing? Pricing,
    TjekQuantity? Quantity,
    [property: JsonConverter(typeof(TjekDateConverter))] DateTimeOffset? RunFrom,
    [property: JsonConverter(typeof(TjekDateConverter))] DateTimeOffset? RunTill,
    TjekDealer? Dealer);

public sealed record TjekPricing(decimal? Price, decimal? PrePrice, string? Currency);

public sealed record TjekQuantity(TjekUnit? Unit, TjekRange? Size, TjekRange? Pieces);

public sealed record TjekUnit(string? Symbol);

public sealed record TjekRange(decimal? From, decimal? To);

public sealed record TjekDealer(string? Name, TjekCountry? Country, IReadOnlyList<TjekMarket>? Markets);

public sealed record TjekCountry(string? Id);

public sealed record TjekMarket(string? Slug, string? CountryCode);

/// <summary>Parses timestamps like "2026-11-30T23:00:00+0000" (offset without a colon).</summary>
public sealed class TjekDateConverter : JsonConverter<DateTimeOffset?>
{
    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        var s = reader.GetString();
        if (string.IsNullOrWhiteSpace(s))
            return null;

        // Insert the colon in a trailing +hhmm / -hhmm offset so it parses as ISO 8601.
        if (s.Length > 5 && (s[^5] == '+' || s[^5] == '-') && s[^4..].All(char.IsAsciiDigit))
            s = s[..^2] + ":" + s[^2..];

        return DateTimeOffset.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value is { } v) writer.WriteStringValue(v.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture));
        else writer.WriteNullValue();
    }
}

public static class TjekJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };
}
