using BilligCola.Pricing;
using static BilligCola.Tests.TestData;

namespace BilligCola.Tests;

public class OfferNormalizerTests
{
    [Fact]
    public void Uses_structured_quantity_when_it_matches_the_stated_litre_price()
    {
        var u = OfferNormalizer.Normalize(Offer("Coca-Cola", 59, "SPOT\n24 x 33 cl. + pant.\nPr. liter 7,45"))!;

        Assert.Equal(new Volume(24, 0.33m), u.Volume);
        Assert.Equal(7.45m, Math.Round(u.PricePerLitre, 2));
    }

    [Fact]
    public void Prefers_pack_in_text_when_structured_quantity_says_one_can()
    {
        // LET-KØB: structured says 33 cl x 1, but the price is for a 24-pack.
        var u = OfferNormalizer.Normalize(Offer("Coca-Cola eller Fanta", 75,
            "Literpris 9,47. Sælges kun i hele rammer + pant 24 x 33 cl", pieces: 1))!;

        Assert.Equal(new Volume(24, 0.33m), u.Volume);
        Assert.Equal(9.47m, Math.Round(u.PricePerLitre, 2));
    }

    [Fact]
    public void Treats_33_ml_as_33_cl()
    {
        var u = OfferNormalizer.Normalize(Offer("COCA-COLA/FANTA Sodavand", 69,
            "Ekskl. pant. 24 x 33 ml. Pr. l 8,71", unit: "ml"))!;

        Assert.Equal(new Volume(24, 0.33m), u.Volume);
    }

    [Fact]
    public void Per_bottle_price_with_pack_in_text_picks_the_single_bottle()
    {
        // Calle: 6.66 per bottle, the text describes the 6-pack.
        var u = OfferNormalizer.Normalize(Offer("Coca Cola Flasker", 6.66m,
            "6 x 1,25 l. Pr. pk. 39,99. Pr. liter 5,33.", unit: "l", size: 1.25m, pieces: 1))!;

        Assert.Equal(new Volume(1, 1.25m), u.Volume);
        Assert.Equal(5.33m, Math.Round(u.PricePerLitre, 2));
    }

    [Fact]
    public void Range_with_max_litre_price_uses_the_smaller_pack()
    {
        var u = OfferNormalizer.Normalize(Offer("Coca-Cola, Carlsberg eller Tuborg", 99,
            "15-24 x 33 cl. Literpris maks. 20,00 + pant.", pieces: 15))!;

        Assert.Equal(new Volume(15, 0.33m), u.Volume);
    }

    [Fact]
    public void Parses_pack_from_text_when_unit_is_pieces()
    {
        var u = OfferNormalizer.Normalize(Offer("Pepsi Max 📦 24 x 33 cl PET-flasker", 64.99m,
            "KUN 64,99 KR. PR. KASSE + PANT", unit: "pcs", size: 1, pieces: 1))!;

        Assert.Equal(new Volume(24, 0.33m), u.Volume);
    }

    [Fact]
    public void Parses_decimal_litre_pack_without_matching_inside_the_number()
    {
        var u = OfferNormalizer.Normalize(Offer("Pepsi Max", 49.99m, "6 x 1,5 liter*", unit: null, size: null, pieces: null))!;

        Assert.Equal(new Volume(6, 1.5m), u.Volume);
    }

    [Fact]
    public void Combines_pak_count_with_single_size()
    {
        var u = OfferNormalizer.Normalize(Offer("Pepsi Max 20-pak (PET)", 80, "0,5 l", unit: "pcs", size: 20, pieces: 1))!;

        Assert.Equal(new Volume(20, 0.5m), u.Volume);
        Assert.Equal(8m, u.PricePerLitre);
    }

    [Fact]
    public void Falls_back_to_stated_litre_price_when_no_volume_fits()
    {
        var u = OfferNormalizer.Normalize(Offer("Coca-Cola", 50, "Pr. liter 6,25", unit: "pcs", size: 1, pieces: 1))!;

        Assert.Null(u.Volume);
        Assert.Equal(6.25m, u.PricePerLitre);
    }

    [Fact]
    public void Returns_null_when_volume_is_unknown()
    {
        Assert.Null(OfferNormalizer.Normalize(Offer("Coca cola pet flasker", 54.99m, "24 FLASKER PR. RAMME", unit: "pcs", size: 1, pieces: 1)));
    }

    [Theory]
    [InlineData("Pr. liter 7,45", 7.45)]
    [InlineData("Literpris maks. 20,00 + pant", 20.00)]
    [InlineData("24 x 0,33 l (7,92 l) 1 l = 7,58 DKK", 7.58)]
    [InlineData("Pakke à 6 x 1,25 liter Liter = kr. 5,33", 5.33)]
    [InlineData("150 cl | Pr ltr 4,66", 4.66)]
    [InlineData("24 x 0,33 liter* Literpris kr. 9,09", 9.09)]
    [InlineData("1,5 liter fl. Pr. liter 10,-", 10)]
    [InlineData("Ekskl. pant. 1,5 l. Pr. l 4,67 Maks. 3 stk.", 4.67)]
    public void Finds_stated_litre_price(string text, double expected)
    {
        Assert.Equal((decimal)expected, OfferNormalizer.FindStatedLitrePrice(text));
    }
}
