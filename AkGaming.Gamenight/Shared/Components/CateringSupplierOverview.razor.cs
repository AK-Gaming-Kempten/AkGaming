using System.Text.Json;
using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;
namespace AkGaming.Gamenight.Shared.Components;
public partial class CateringSupplierOverview
{
    [Parameter] public List<CateringView> Accounts { get; set; } = [];

    private static string OptionKey(CateringLine line) =>
        JsonSerializer.Serialize(line.SelectedOptions.OrderBy(option => option.Group, StringComparer.Ordinal));
}
