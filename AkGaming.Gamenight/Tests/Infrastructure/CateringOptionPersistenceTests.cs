using AkGaming.Gamenight.Application;
using AkGaming.Gamenight.Contracts;
using NUnit.Framework;

namespace AkGaming.Gamenight.Tests.Infrastructure;

public sealed class CateringOptionPersistenceTests : CateringFixture
{
    [SetUp]
    public async Task AddOptions()
    {
        Doner.OptionGroups =
        [
            new() { Name = "Schärfe", Choices = ["Nicht scharf", "Scharf"] },
            new() { Name = "Knoblauch", Choices = ["Mit Knoblauch", "Ohne Knoblauch"] }
        ];
        Menu = await Catering.SaveMenuAsync(Menu, Admin, default);
    }

    [Test, Description("Different selections for the same meal persist as separate lines and retain their original labels after menu edits.")]
    public async Task OrdersKeepAnOptionSnapshot()
    {
        // Arrange
        var mild = new CateringQuantity(Doner.Id, 1, [0, 0]);
        var spicy = new CateringQuantity(Doner.Id, 2, [1, 1]);

        // Act
        await Order(mild, spicy);
        Doner.OptionGroups[1].Choices[1] = "Kein Knoblauch";
        await Catering.SaveMenuAsync(Menu, Admin, default);
        var view = (await Catering.OrdersAsync(Owner, true, default)).Single();

        // Assert
        Assert.That(view.Lines.Select(line => (line.Quantity, line.OptionDescription)), Is.EqualTo(new[]
        {
            (1, "Schärfe: Nicht scharf · Knoblauch: Mit Knoblauch"),
            (2, "Schärfe: Scharf · Knoblauch: Ohne Knoblauch")
        }));
        Assert.That(view.Lines.All(line => line.UnitPriceCents == 600), Is.True);
    }

    [TestCase(-1)]
    [TestCase(2)]
    [Description("Missing or out-of-range options reject the whole order, including any otherwise valid line.")]
    public async Task InvalidOptionRejectsOrder(int choice)
    {
        // Arrange
        var valid = new CateringQuantity(Pizza.Id, 1);
        var invalid = new CateringQuantity(Doner.Id, 1, choice < 0 ? null : [choice, 0]);

        // Act
        var error = Assert.ThrowsAsync<GamenightException>(() => Order(valid, invalid));
        var view = (await Catering.OrdersAsync(Owner, true, default)).Single();

        // Assert
        Assert.That(error!.Status, Is.EqualTo(400));
        Assert.That(view.Lines, Is.Empty);
    }

    [Test, Description("An order cannot repeat the same meal with the same option choices in multiple request lines.")]
    public void DuplicateSelectionIsRejected()
    {
        // Arrange
        var quantity = new CateringQuantity(Doner.Id, 1, [1, 0]);

        // Act
        var error = Assert.ThrowsAsync<GamenightException>(() => Order(quantity, quantity));

        // Assert
        Assert.That(error!.Status, Is.EqualTo(400));
    }
}
