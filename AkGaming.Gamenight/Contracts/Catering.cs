using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AkGaming.Gamenight.Contracts;

public static class CateringIcons
{
    public static readonly string[] All = ["meal", "pizza", "doner", "durum"];
}
public sealed class CateringMenu
{
    public const int MaxCategories = 200;
    public const int MaxItems = 1000;

    public Guid EventId { get; set; }
    public Guid Version { get; set; }
    public bool OrdersOpen { get; set; }
    [Range(0, 100000)] public int DefaultDiscountCents { get; set; }
    public List<CateringCategory> Categories { get; set; } = [];
    public List<CateringItem> Items { get; set; } = [];
}
public sealed class CateringCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ParentId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    public int Position { get; set; }
}
public sealed class CateringItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CategoryId { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [StringLength(1000)] public string Description { get; set; } = "";
    [Range(0, 100000)] public int PriceCents { get; set; }
    public bool Available { get; set; } = true;
    public bool DiscountEligible { get; set; } = true;
    [Range(0, 100000)] public int? DiscountOverrideCents { get; set; }
    public string Icon { get; set; } = "meal";
    public int Position { get; set; }
    public List<CateringOptionGroup> OptionGroups { get; set; } = [];

    public List<CateringOptionSelection>? SelectOptions(IReadOnlyList<int>? choices)
    {
        if ((choices?.Count ?? 0) != OptionGroups.Count) return null;

        var selections = new List<CateringOptionSelection>();
        for (var index = 0; index < OptionGroups.Count; index++)
        {
            var group = OptionGroups[index];
            var choice = choices![index];
            if (choice < 0 || choice >= group.Choices.Count) return null;
            selections.Add(new(group.Name, group.Choices[choice]));
        }

        return selections;
    }
}
public sealed class CateringOptionGroup
{
    public const int MaxGroups = 10;
    public const int MaxChoices = 20;
    public const int MaxNameLength = 100;

    public string Name { get; set; } = "";
    public List<string> Choices { get; set; } = [];

    public static string? Validate(IReadOnlyList<CateringOptionGroup>? groups)
    {
        if (groups is null || groups.Count > MaxGroups)
            return $"Pro Gericht sind höchstens {MaxGroups} Optionsgruppen möglich.";

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups)
        {
            if (group is null || !ValidName(group.Name) || !names.Add(group.Name.Trim()))
                return $"Optionsgruppen brauchen eindeutige Namen mit 1 bis {MaxNameLength} Zeichen.";
            if (group.Choices is not { Count: >= 2 and <= MaxChoices })
                return $"Die Gruppe „{group.Name}“ braucht 2 bis {MaxChoices} Auswahlmöglichkeiten.";
            if (group.Choices.Any(choice => !ValidName(choice))
                || group.Choices.Select(choice => choice.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != group.Choices.Count)
                return $"Die Auswahlmöglichkeiten für „{group.Name}“ brauchen eindeutige Namen mit 1 bis {MaxNameLength} Zeichen.";
        }

        return null;
    }

    private static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) && name.Length <= MaxNameLength;
}
public sealed record CateringOptionSelection(string Group, string Choice)
{
    public static string Describe(IEnumerable<CateringOptionSelection> options) =>
        string.Join(" · ", options.Select(option => $"{option.Group}: {option.Choice}"));
}
public sealed class CateringLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = "";
    public List<CateringOptionSelection> SelectedOptions { get; set; } = [];
    [JsonIgnore] public string OptionDescription => CateringOptionSelection.Describe(SelectedOptions);
    public string CategoryName { get; set; } = "";
    public string Icon { get; set; } = "meal";
    public int UnitPriceCents { get; set; }
    public int Quantity { get; set; }
    public int PossibleDiscountCents { get; set; }
    public int DiscountCents { get; set; }
    public bool DiscountApplied { get; set; }
    public bool Paid { get; set; }
    public int CollectedQuantity { get; set; }
    public DateTime OrderedAt { get; set; }
    public int TotalCents => UnitPriceCents * Quantity - DiscountCents;
}
public sealed record CateringView(Guid RegistrationId, Guid Version, string Person, string Email,
    bool Cancelled, bool EarlyBird, bool? EligibilityOverride, List<CateringLine> Lines)
{
    public bool DiscountEligible => EligibilityOverride ?? EarlyBird;
    public int OutstandingCents => Lines.Where(l => !l.Paid).Sum(l => l.TotalCents);
}
public sealed record CateringQuantity(Guid ItemId, int Quantity, List<int>? OptionChoices = null)
{
    [JsonIgnore] public string OptionKey => OptionChoices is null ? "" : string.Join(",", OptionChoices);
}
public sealed record PlaceCateringOrder(Guid EventId, Guid MenuVersion, Guid Version,
    List<CateringQuantity> Items, bool AcknowledgeLocked = false);
public sealed record CateringAction(Guid EventId, Guid Version, string Action,
    Guid? LineId = null, int? Quantity = null, bool? EligibilityOverride = null, string? Reason = null);
public sealed record SettleVisitor(Guid EventId, Guid RegistrationVersion, Guid CateringVersion, int? ExpectedAdmissionCents = null);
