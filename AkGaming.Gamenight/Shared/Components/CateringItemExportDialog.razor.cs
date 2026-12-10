using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace AkGaming.Gamenight.Shared.Components;

public partial class CateringItemExportDialog
{
    [Inject] private IJSRuntime Js { get; set; } = default!;
    [Parameter, EditorRequired] public string Text { get; set; } = "";
    [Parameter] public EventCallback OnClose { get; set; }

    private string? _status;

    private async Task Copy()
    {
        try
        {
            await Js.InvokeVoidAsync("navigator.clipboard.writeText", Text);
            _status = "Text kopiert.";
        }
        catch (JSException)
        {
            _status = "Markiere den Text im Feld und kopiere ihn manuell.";
        }
    }
}
