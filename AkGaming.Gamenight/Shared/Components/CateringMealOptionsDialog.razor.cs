using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;

namespace AkGaming.Gamenight.Shared.Components;

public partial class CateringMealOptionsDialog
{
    [Parameter, EditorRequired] public CateringItem Item { get; set; } = default!;
    [Parameter] public string? Error { get; set; }
    [Parameter] public EventCallback<CateringQuantity> OnAdd { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    private int[] _choices = [];
    private int _quantity = 1;
    private bool CanAdd => _quantity is >= 1 and <= 100 && Item.SelectOptions(_choices) is not null;

    protected override void OnInitialized() => _choices = Enumerable.Repeat(-1, Item.OptionGroups.Count).ToArray();

    private Task Add() => CanAdd ? OnAdd.InvokeAsync(new CateringQuantity(Item.Id, _quantity, [.. _choices])) : Task.CompletedTask;
}
