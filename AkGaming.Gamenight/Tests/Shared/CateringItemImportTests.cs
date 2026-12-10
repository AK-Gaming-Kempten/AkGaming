using AkGaming.Gamenight.Contracts;
using AkGaming.Gamenight.Shared.Components;
using NUnit.Framework;

namespace AkGaming.Gamenight.Tests.Shared;

public sealed class CateringItemImportTests
{
    private CateringCategory Category { get; set; } = default!;
    private CateringMenu Menu { get; set; } = default!;

    [SetUp]
    public void SetUp()
    {
        Category = new CateringCategory { Name = "Pizza" };
        Menu = new CateringMenu { Categories = [Category] };
    }

    [Test, Description("Pasted rows keep their order and category and convert both decimal separators to exact cents.")]
    public void ParseMenuRows()
    {
        // Arrange
        const string text = " Pizza Margherita | 7,50 | Tomaten und Mozzarella \r\n\r\nPizza Salami | 8.90";

        // Act
        var (import, error) = CateringItemText.Parse(text, Menu, Category.Id);

        // Assert
        Assert.That(error, Is.Null);
        Assert.That(import, Is.Not.Null);
        Assert.That(import!.Items.Select(item => (item.Name, item.PriceCents, item.Description, item.CategoryId)), Is.EqualTo(new[]
        {
            ("Pizza Margherita", 750, "Tomaten und Mozzarella", Category.Id),
            ("Pizza Salami", 890, "", Category.Id)
        }));
    }

    [TestCase("Pizza Salami | 8,999")]
    [TestCase("Pizza Salami | 1.000,00")]
    [TestCase("Pizza Salami | -8")]
    [TestCase(" | 8")]
    [TestCase("Pizza Salami")]
    [TestCase("Pizza Salami | 8 | \"Nicht geschlossen")]
    [Description("An invalid row reports its physical line number and rejects the whole batch.")]
    public void InvalidRowRejectsWholeBatch(string invalidRow)
    {
        // Arrange
        var text = $"Pizza Margherita | 7,50\n\n{invalidRow}";

        // Act
        var (import, error) = CateringItemText.Parse(text, Menu, Category.Id);

        // Assert
        Assert.That(import, Is.Null);
        Assert.That(error, Does.StartWith("Zeile 3:"));
    }

    [Test, Description("An import that exceeds the remaining menu capacity adds no items.")]
    public void CapacityLimitRejectsWholeBatch()
    {
        // Arrange
        const string text = "Pizza Margherita | 7,50\nPizza Salami | 8,90";
        Menu.Items.AddRange(Enumerable.Range(0, CateringMenu.MaxItems - 1).Select(_ => new CateringItem()));

        // Act
        var (import, error) = CateringItemText.Parse(text, Menu, Category.Id);

        // Assert
        Assert.That(import, Is.Null);
        Assert.That(error, Does.Contain("1000"));
    }

    [Test, Description("JSON reuses matching categories and creates nested categories with the correct parents and default item settings.")]
    public void ImportJsonIntoExistingCategory()
    {
        // Arrange
        const string text = """
            {"categories":[{"name":"Pizza","items":[{"name":"Margherita","priceEuro":7.50}],
              "categories":[{"name":"Vegan","items":[{"name":"Verdure","priceEuro":8,"icon":"pizza"}]}]}]}
            """;

        // Act
        var (import, error) = CateringItemText.Parse(text, Menu, null);

        // Assert
        Assert.That(error, Is.Null);
        Assert.That(import, Is.Not.Null);
        var child = import!.Categories.Single();
        Assert.That((child.Name, child.ParentId), Is.EqualTo(("Vegan", (Guid?)Category.Id)));
        Assert.That(import.Items.Select(item => (item.Name, item.CategoryId)), Is.EqualTo(new[]
        {
            ("Margherita", Category.Id),
            ("Verdure", child.Id)
        }));
        var item = import.Items[0];
        Assert.That((item.PriceCents, item.Icon, item.Available, item.DiscountEligible, item.DiscountOverrideCents),
            Is.EqualTo((750, "meal", true, true, (int?)null)));
    }

    [TestCase("""{"name":"Ungültig","priceEuro":2,"icon":"unknown"}""", "icon")]
    [TestCase("""{"name":"Ungültig","priceEuro":2.001}""", "priceEuro")]
    [TestCase("""{"name":"Ungültig","priceEuro":2,"discountOverrideEuro":-1}""", "discountOverrideEuro")]
    [TestCase("""{"name":"Ungültig","priceEuro":2,"discountEligble":false}""", "discountEligble")]
    [TestCase("""{"name":"Ungültig","priceEuro":2,"available":null}""", "available")]
    [TestCase("""{"name":"Ungültig | 7 | Zusatz","priceEuro":2,"icon":"unknown"}""", "icon")]
    [Description("Invalid JSON item fields reject the entire import, including otherwise valid categories and items.")]
    public void InvalidJsonItemRejectsWholeImport(string invalidItem, string field)
    {
        // Arrange
        var text = $$"""
            {"categories":[{"name":"Neu","items":[{"name":"Gültig","priceEuro":2},{{invalidItem}}]}]}
            """;

        // Act
        var (import, error) = CateringItemText.Parse(text, Menu, Category.Id);

        // Assert
        Assert.That(import, Is.Null);
        Assert.That(error, Does.Contain(field));
        Assert.That(Menu.Categories, Is.EqualTo(new[] { Category }));
        Assert.That(Menu.Items, Is.Empty);
    }

    [Test, Description("The category limit is enforced before newly imported categories are applied.")]
    public void CategoryLimitRejectsWholeImport()
    {
        // Arrange
        Menu.Categories.AddRange(Enumerable.Range(0, CateringMenu.MaxCategories - 1).Select(index =>
            new CateringCategory { Name = $"Kategorie {index}" }));
        const string text = """{"categories":[{"name":"Pizza","categories":[{"name":"Neu"}]}]}""";

        // Act
        var (import, error) = CateringItemText.Parse(text, Menu, null);

        // Assert
        Assert.That(import, Is.Null);
        Assert.That(error, Does.Contain(CateringMenu.MaxCategories.ToString()));
    }
}
