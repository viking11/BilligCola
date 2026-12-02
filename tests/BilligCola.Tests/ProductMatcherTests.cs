using BilligCola.Pricing;

namespace BilligCola.Tests;

public class ProductMatcherTests
{
    [Theory]
    [InlineData("Coca-Cola", "Coca-Cola, Fanta eller Squash sodavand", true)]
    [InlineData("Coca-Cola", "COCA-COLA/ SPRITE/FANTA Sodavand", true)]
    [InlineData("Coca-Cola", "Coca Cola el. Coca Cola Zero Flasker", true)]
    [InlineData("Coca-Cola", "Coca-Cola, Coca-Cola Zero eller Fanta", true)]
    [InlineData("Coca-Cola", "Coca Cola, Cherry eller Vanilla. Sprite eller Fanta", true)]
    [InlineData("Coca-Cola", "Coca Cola Zero - Varianter el. PET", false)]
    [InlineData("Coca-Cola", "COCA-COLA ZERO, FANTA ZERO ELLER SPRITE ZERO", false)]
    [InlineData("Coca-Cola", "Med Hamburger, hot-dog og cola.", false)]
    [InlineData("Pepsi Max", "Faxe Kondi eller Pepsi Max sodavand", true)]
    [InlineData("Pepsi Max", "Pepsi Max Pet", true)]
    [InlineData("Pepsi Max", "PEPSI MAX LIME", false)]
    [InlineData("Pepsi Max", "Pepsi, Faxe Kondi eller Mirinda", false)]
    public void Matches_products_and_excludes_variants(string product, string text, bool expected)
    {
        Assert.Equal(expected, ProductMatcher.Matches(product, text, includeVariants: false));
    }

    [Fact]
    public void Includes_variants_when_asked()
    {
        Assert.True(ProductMatcher.Matches("Coca-Cola", "Coca Cola Zero - Varianter", includeVariants: true));
    }
}
