using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;
namespace AkGaming.Gamenight.Shared.Components;
public partial class CateringOrderDialog
{
    [Inject] private GamenightClient Client { get; set; } = default!;
    [Parameter, EditorRequired] public CateringMenu Menu { get; set; } = default!;
    [Parameter, EditorRequired] public CateringView Account { get; set; } = default!;
    [Parameter] public EventCallback OnClose { get; set; }
    [Parameter] public EventCallback Changed { get; set; }
    private sealed record DraftLine(CateringItem Item, CateringQuantity Request, string Options)
    {
        public int Subtotal => Item.PriceCents * Request.Quantity;
    }

    private readonly Dictionary<(Guid ItemId, string OptionKey), DraftLine> _selection = [];
    private readonly string _selectionId = $"catering-selection-{Guid.NewGuid():N}";
    private bool _acknowledged, _busy, _selectionExpanded;
    private string? _error;
    private CateringItem? _configuredItem;
    private Dictionary<Guid, int> SimpleQuantities => _selection.Values.Where(line => line.Options.Length == 0)
        .ToDictionary(line => line.Item.Id, line => line.Request.Quantity);
    private string PortionCount
    {
        get
        {
            var count = _selection.Values.Sum(line => line.Request.Quantity);
            return count == 1 ? "1 Portion" : $"{count} Portionen";
        }
    }

    private void ToggleSelection() => _selectionExpanded = !_selectionExpanded;
    private static string Money(int cents) => (cents / 100m).ToString("C", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
    private void OpenOptions(CateringItem item)
    {
        if (_busy) return;
        _error = null;
        _configuredItem = item;
    }

    private void CloseOptions()
    {
        _configuredItem = null;
        _error = null;
    }

    private void AddConfigured(CateringQuantity quantity)
    {
        if (_configuredItem?.Id != quantity.ItemId) return;
        var existing = _selection.GetValueOrDefault((quantity.ItemId, quantity.OptionKey));
        if (SetQuantity(quantity with { Quantity = quantity.Quantity + (existing?.Request.Quantity ?? 0) }))
            CloseOptions();
    }

    private bool SetQuantity(CateringQuantity quantity)
    {
        if (_busy) return false;
        var key = (quantity.ItemId, quantity.OptionKey);
        _error = null;
        if (quantity.Quantity == 0)
        {
            _selection.Remove(key);
            return true;
        }

        if (quantity.Quantity > 100)
        {
            _error = "Maximal 100 Portionen pro Auswahl.";
            return false;
        }
        if (_selection.Count >= 100 && !_selection.ContainsKey(key))
        {
            _error = "Maximal 100 verschiedene Bestellpositionen.";
            return false;
        }

        var item = Menu.Items.Single(i => i.Id == quantity.ItemId);
        var choices = item.SelectOptions(quantity.OptionChoices);
        if (choices is null) return false;
        var line = new DraftLine(item, quantity, CateringOptionSelection.Describe(choices));
        var gross = Account.Lines.Sum(l => (long)l.UnitPriceCents * l.Quantity)
            + _selection.Where(entry => entry.Key != key).Sum(entry => (long)entry.Value.Subtotal) + line.Subtotal;
        if (gross > 100_000_000)
        {
            _error = "Maximaler Bestellwert überschritten.";
            return false;
        }

        _selection[key] = line;
        return true;
    }
    private void ChangeQuantity(CateringQuantity quantity) => SetQuantity(quantity);
    private int NewSubtotal => _selection.Values.Sum(line => line.Subtotal);
    private int PreviewDiscount => !Account.DiscountEligible || Account.Lines.Any(l => l.Paid && l.DiscountApplied) ? 0 :
        Account.Lines.Where(l => !l.Paid).Select(l => l.PossibleDiscountCents)
        .Concat(_selection.Values.Select(line => line.Item).Where(i => i.DiscountEligible).Select(i => Math.Min(i.PriceCents, i.DiscountOverrideCents ?? Menu.DefaultDiscountCents))).DefaultIfEmpty(0).Max();
    private int PreviewTotal => Account.Lines.Where(l => !l.Paid).Sum(l => l.UnitPriceCents * l.Quantity)
        + NewSubtotal - PreviewDiscount;
    private async Task Close() { if (!_busy) await OnClose.InvokeAsync(); }
    private async Task Submit()
    {
        if (_busy) return;
        _busy = true; _error = null;
        try
        {
            await Client.SendAsync<CateringView>(HttpMethod.Post, $"api/catering/orders/{Account.RegistrationId}",
                new PlaceCateringOrder(Menu.EventId, Menu.Version, Account.Version,
                    _selection.Values.Select(line => line.Request).ToList(), _acknowledged));
            await Changed.InvokeAsync();
        }
        catch (HttpRequestException ex) { _error = ex.Message; }
        finally { _busy = false; }
    }
}
