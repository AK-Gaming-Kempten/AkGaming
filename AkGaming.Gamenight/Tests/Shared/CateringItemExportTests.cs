using System.Text.Json;
using AkGaming.Gamenight.Contracts;
using AkGaming.Gamenight.Shared.Components;
using NUnit.Framework;

namespace AkGaming.Gamenight.Tests.Shared;

public sealed class CateringItemExportTests
{
    [Test, Description("JSON preserves menu order, nested categories, empty categories, and named item fields.")]
    public void ExportUsesImportFormat()
    {
        // Arrange
        var pizza = new CateringCategory { Name = "Pizza" };
        var vegan = new CateringCategory { Name = "Vegan", ParentId = pizza.Id };
        var desserts = new CateringCategory { Name = "Desserts", Position = 1 };
        var menu = new CateringMenu
        {
            Categories = [desserts, vegan, pizza],
            Items =
            [
                new() { CategoryId = pizza.Id, Name = "Salami", PriceCents = 890, Position = 2 },
                new() { CategoryId = pizza.Id, Name = "Margherita", PriceCents = 750, Position = 1 }
            ]
        };

        // Act
        using var export = JsonDocument.Parse(CateringItemText.Format(menu));

        // Assert
        var categories = export.RootElement.GetProperty("categories");
        Assert.That(categories.EnumerateArray().Select(category => category.GetProperty("name").GetString()),
            Is.EqualTo(new[] { "Pizza", "Desserts" }));
        Assert.That(categories[0].GetProperty("categories")[0].GetProperty("name").GetString(), Is.EqualTo("Vegan"));
        Assert.That(categories[1].TryGetProperty("items", out _), Is.False);
        var items = categories[0].GetProperty("items");
        Assert.That(items.EnumerateArray().Select(item => (item.GetProperty("name").GetString(), item.GetProperty("priceEuro").GetDecimal())),
            Is.EqualTo(new[] { ("Margherita", 7.50m), ("Salami", 8.90m) }));
    }

    [Test, Description("Re-import retains all editable item settings and creates fresh IDs under the imported category hierarchy.")]
    public void ExportedTextRoundTrips()
    {
        // Arrange
        var parent = new CateringCategory { Name = "Hauptgerichte" };
        var child = new CateringCategory { Name = "Pizza", ParentId = parent.Id };
        var source = new CateringItem
        {
            CategoryId = child.Id,
            Name = " Menü | \"Spezial\" ",
            PriceCents = 100000,
            Description = " Mit Gemüse\r\n\r\nWahlweise Reis | Brot \\ Beilage ",
            Icon = "pizza",
            Available = false,
            DiscountEligible = false,
            DiscountOverrideCents = 175,
            OptionGroups = [new() { Name = "Schärfe", Choices = ["Nicht scharf", "Scharf"] }]
        };
        var menu = new CateringMenu { Categories = [parent, child], Items = [source] };

        // Act
        var text = CateringItemText.Format(menu);
        var (import, error) = CateringItemText.Parse(text, new CateringMenu(), null);

        // Assert
        Assert.That(error, Is.Null);
        Assert.That(import, Is.Not.Null);
        var importedParent = import!.Categories.Single(category => category.ParentId is null);
        var importedChild = import.Categories.Single(category => category.ParentId == importedParent.Id);
        var item = import.Items.Single();
        Assert.That(importedChild.Name, Is.EqualTo(child.Name));
        Assert.That(importedChild.Id, Is.Not.EqualTo(child.Id));
        Assert.That(item.Id, Is.Not.EqualTo(source.Id));
        Assert.That(item.CategoryId, Is.EqualTo(importedChild.Id));
        Assert.That((item.Name, item.PriceCents, item.Description, item.Icon, item.Available, item.DiscountEligible, item.DiscountOverrideCents),
            Is.EqualTo((source.Name, source.PriceCents, source.Description, source.Icon, source.Available, source.DiscountEligible, source.DiscountOverrideCents)));
        var options = item.OptionGroups.Single();
        Assert.That(options.Name, Is.EqualTo("Schärfe"));
        Assert.That(options.Choices, Is.EqualTo(new[] { "Nicht scharf", "Scharf" }));
    }
}
