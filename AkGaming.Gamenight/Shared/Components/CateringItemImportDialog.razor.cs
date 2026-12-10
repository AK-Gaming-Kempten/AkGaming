using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace AkGaming.Gamenight.Shared.Components;

public partial class CateringItemImportDialog
{
    [Inject] private IJSRuntime Js { get; set; } = default!;
    [Parameter] public string? LegacyCategoryPath { get; set; }
    [Parameter] public string? Error { get; set; }
    [Parameter] public EventCallback<string> OnImport { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    private static string IconNames => string.Join(", ", CateringIcons.All);
    private const string Example = """
        {
          "categories": [
            {
              "name": "Pizza",
              "items": [
                {
                  "name": "Margherita",
                  "priceEuro": 7.50,
                  "description": "Mit Mozzarella",
                  "icon": "pizza",
                  "available": true,
                  "discountEligible": true,
                  "discountOverrideEuro": 1.50,
                  "optionGroups": [
                    {
                      "name": "Schärfe",
                      "choices": ["Mild", "Scharf"]
                    }
                  ]
                }
              ]
            }
          ]
        }
        """;

    private ElementReference _textArea;
    private bool _reading;
    private string? _readError;
    private string? DisplayError => _reading ? null : _readError ?? Error;

    private Task Close() => _reading ? Task.CompletedTask : OnClose.InvokeAsync();

    private async Task Import()
    {
        if (_reading) return;

        _reading = true;
        _readError = null;
        string text;
        try
        {
            // A bound textarea would send the whole menu through one SignalR event.
            await using var reference = await Js.InvokeAsync<IJSStreamReference>("gamenight.streamImportText", _textArea);
            await using var stream = await reference.OpenReadStreamAsync(reference.Length);
            using var reader = new StreamReader(stream, leaveOpen: true);
            text = await reader.ReadToEndAsync();
        }
        catch (Exception exception) when (exception is JSException or IOException or OperationCanceledException)
        {
            _readError = "Der Importtext konnte nicht gelesen werden. Versuche es erneut.";
            return;
        }
        finally
        {
            _reading = false;
        }

        await OnImport.InvokeAsync(text);
    }
}
