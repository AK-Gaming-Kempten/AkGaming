using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AkGaming.Gamenight.Contracts;

namespace AkGaming.Gamenight.Shared.Components;

internal static partial class CateringItemText
{
    internal sealed record Import(List<CateringCategory> Categories, List<CateringItem> Items);

    public static (Import? Additions, string? Error) Parse(string text, CateringMenu menu, Guid? selectedCategory)
    {
        var trimmed = text.AsSpan().TrimStart();
        if (trimmed.IsEmpty) return (null, "Füge Kategorien oder Gerichte ein.");
        return trimmed[0] is '{' or '[' ? ParseJson(text, menu) : ParseLegacy(text, menu, selectedCategory);
    }

    private static (Import? Additions, string? Error) ParseLegacy(string text, CateringMenu menu, Guid? selectedCategory)
    {
        if (selectedCategory is not { } categoryId || !menu.Categories.Any(category => category.Id == categoryId))
            return (null, "Wähle für den Import von Zeilen mit | zuerst eine Kategorie aus.");

        var remainingItems = CateringMenu.MaxItems - menu.Items.Count;
        var items = new List<CateringItem>();
        using var reader = new StringReader(text);
        for (var lineNumber = 1; reader.ReadLine() is { } line; lineNumber++)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (items.Count >= remainingItems)
                return (null, ItemLimitError);

            var fields = ReadFields(line);
            if (fields is null || fields.Count < 2)
                return (null, $"Zeile {lineNumber}: Verwende das Format Name | Preis | Beschreibung.");
            if (string.IsNullOrWhiteSpace(fields[0]) || fields[0].Length > 120)
                return (null, $"Zeile {lineNumber}: Der Name muss 1 bis 120 Zeichen lang sein.");

            var priceText = fields[1].Replace(',', '.');
            var decimalPoint = priceText.IndexOf('.');
            var decimalPlaces = decimalPoint < 0 ? 0 : priceText.Length - decimalPoint - 1;
            if ((decimalPoint >= 0 && decimalPlaces is < 1 or > 2)
                || !decimal.TryParse(priceText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)
                || price > 1000)
                return (null, $"Zeile {lineNumber}: Gib einen Preis von 0 bis 1.000 Euro mit höchstens zwei Nachkommastellen ein.");

            var description = fields.Count == 3 ? fields[2] : "";
            if (description.Length > 1000)
                return (null, $"Zeile {lineNumber}: Die Beschreibung darf höchstens 1.000 Zeichen lang sein.");

            items.Add(new CateringItem
            {
                CategoryId = categoryId,
                Name = fields[0],
                PriceCents = (int)(price * 100),
                Description = description
            });
        }

        return (new Import([], items), null);
    }

    // Match one field at the current position. Quoted fields can contain the delimiter.
    [GeneratedRegex("""\G\s*("(?:[^"\\]|\\.)*"|[^|]*)\s*(\||\z)""")]
    private static partial Regex FieldPattern();

    private static List<string>? ReadFields(string line)
    {
        var fields = new List<string>(3);
        for (var match = FieldPattern().Match(line); match.Success; match = match.NextMatch())
        {
            var value = match.Groups[1].Value.Trim();
            if (value.StartsWith('"'))
            {
                try { value = JsonSerializer.Deserialize<string>(value)!; }
                catch (JsonException) { return null; }
            }

            fields.Add(value);
            if (match.Groups[2].Length == 0) return fields;
            if (fields.Count == 3) return null;
        }

        return null;
    }
}
