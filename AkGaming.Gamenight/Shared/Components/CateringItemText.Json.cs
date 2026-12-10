using System.Text.Json;
using System.Text.Json.Serialization;
using AkGaming.Gamenight.Contracts;

namespace AkGaming.Gamenight.Shared.Components;

internal static partial class CateringItemText
{
    private static readonly JsonSerializerOptions TextOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        MaxDepth = CateringMenu.MaxCategories * 2 + 4
    };

    private static string ItemLimitError => $"Die Speisekarte darf höchstens {CateringMenu.MaxItems} Gerichte enthalten.";

    public static string Format(CateringMenu menu)
    {
        var categoriesByParent = menu.Categories.OrderBy(category => category.Position).ToLookup(category => category.ParentId);
        var itemsByCategory = menu.Items.OrderBy(item => item.Position).ToLookup(item => item.CategoryId);
        return JsonSerializer.Serialize(new TextMenu { Categories = CategoriesUnder(null) }, TextOptions);

        List<TextCategory> CategoriesUnder(Guid? parentId) => categoriesByParent[parentId].Select(category =>
        {
            var children = CategoriesUnder(category.Id);
            var items = itemsByCategory[category.Id].Select(item => new TextItem
            {
                Name = item.Name,
                PriceEuro = item.PriceCents / 100m,
                Description = item.Description,
                Icon = item.Icon,
                Available = item.Available,
                DiscountEligible = item.DiscountEligible,
                DiscountOverrideEuro = item.DiscountOverrideCents / 100m,
                OptionGroups = item.OptionGroups.Count == 0 ? null : item.OptionGroups
            }).ToList();
            return new TextCategory
            {
                Name = category.Name,
                Items = items.Count == 0 ? null : items,
                Categories = children.Count == 0 ? null : children
            };
        }).ToList();
    }

    private static (Import? Additions, string? Error) ParseJson(string text, CateringMenu menu)
    {
        TextMenu? source;
        try { source = JsonSerializer.Deserialize<TextMenu>(text, TextOptions); }
        catch (JsonException error)
        {
            var location = error.LineNumber is { } line ? $"Zeile {line + 1}" : "JSON";
            return (null, $"{location}: Prüfe die JSON-Struktur, Feldnamen und Werte bei {error.Path ?? "$"}.");
        }

        if (source is null || source.Categories.Count == 0)
            return (null, "Gib mindestens eine Kategorie in categories an.");

        var additions = new Import([], []);
        var categoriesByParent = menu.Categories.OrderBy(category => category.Position).ToLookup(category => category.ParentId);
        var matchedCategories = new HashSet<Guid>();
        var errorMessage = AddCategories(source.Categories, null, "$.categories");
        return errorMessage is null ? (additions, null) : (null, errorMessage);

        string? AddCategories(List<TextCategory> categories, Guid? parentId, string path)
        {
            for (var index = 0; index < categories.Count; index++)
            {
                var location = $"{path}[{index}]";
                var category = categories[index];
                if (category is null || string.IsNullOrWhiteSpace(category.Name) || category.Name.Length > 100)
                    return $"{location}.name: Der Kategoriename muss 1 bis 100 Zeichen lang sein.";

                var target = categoriesByParent[parentId].FirstOrDefault(existing =>
                    existing.Name == category.Name && !matchedCategories.Contains(existing.Id));
                if (target is not null)
                {
                    matchedCategories.Add(target.Id);
                }
                else
                {
                    if (menu.Categories.Count + additions.Categories.Count >= CateringMenu.MaxCategories)
                        return $"Die Speisekarte darf höchstens {CateringMenu.MaxCategories} Kategorien enthalten.";

                    target = new CateringCategory { Name = category.Name, ParentId = parentId };
                    additions.Categories.Add(target);
                }

                if (category.Items is { } items)
                {
                    if (items.Count > CateringMenu.MaxItems - menu.Items.Count - additions.Items.Count)
                        return ItemLimitError;

                    for (var itemIndex = 0; itemIndex < items.Count; itemIndex++)
                    {
                        var (item, error) = ReadItem(items[itemIndex], target.Id);
                        if (item is null) return $"{location}.items[{itemIndex}]{error}";
                        additions.Items.Add(item);
                    }
                }

                if (category.Categories is { } children && AddCategories(children, target.Id, location + ".categories") is { } childError)
                    return childError;
            }

            return null;
        }
    }

    private static (CateringItem? Item, string? Error) ReadItem(TextItem? item, Guid categoryId)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 120)
            return (null, ".name: Der Name muss 1 bis 120 Zeichen lang sein.");
        if (item.Description.Length > 1000)
            return (null, ".description: Die Beschreibung darf höchstens 1.000 Zeichen lang sein.");
        if (!IsValidEuroAmount(item.PriceEuro))
            return (null, ".priceEuro: Gib einen Preis von 0 bis 1000 Euro mit höchstens zwei Nachkommastellen ein.");
        if (item.DiscountOverrideEuro is { } discount && !IsValidEuroAmount(discount))
            return (null, ".discountOverrideEuro: Gib einen Rabatt von 0 bis 1000 Euro mit höchstens zwei Nachkommastellen oder null ein.");
        var icon = item.Icon == "sandwich" ? "doner" : item.Icon;
        if (!CateringIcons.All.Contains(icon))
            return (null, $".icon: Wähle eines dieser Symbole: {string.Join(", ", CateringIcons.All)}.");
        var optionGroups = item.OptionGroups ?? [];
        if (CateringOptionGroup.Validate(optionGroups) is { } optionError)
            return (null, $".optionGroups: {optionError}");

        return (new CateringItem
        {
            CategoryId = categoryId,
            Name = item.Name,
            Description = item.Description,
            PriceCents = (int)(item.PriceEuro * 100),
            Icon = icon,
            OptionGroups = optionGroups,
            Available = item.Available,
            DiscountEligible = item.DiscountEligible,
            DiscountOverrideCents = (int?)(item.DiscountOverrideEuro * 100)
        }, null);
    }

    private static bool IsValidEuroAmount(decimal value) => value is >= 0 and <= 1000 && value == decimal.Round(value, 2);

    private sealed class TextMenu
    {
        public required List<TextCategory> Categories { get; init; }
    }

    private sealed class TextCategory
    {
        public required string Name { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TextItem>? Items { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TextCategory>? Categories { get; init; }
    }

    private sealed class TextItem
    {
        public required string Name { get; init; }
        public required decimal PriceEuro { get; init; }
        public string Description { get; init; } = "";
        public string Icon { get; init; } = "meal";
        public bool Available { get; init; } = true;
        public bool DiscountEligible { get; init; } = true;
        public decimal? DiscountOverrideEuro { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<CateringOptionGroup>? OptionGroups { get; init; }
    }
}
