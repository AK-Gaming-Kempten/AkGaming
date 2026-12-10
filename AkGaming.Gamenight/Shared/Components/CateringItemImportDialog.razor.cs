using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;

namespace AkGaming.Gamenight.Shared.Components;

public partial class CateringItemImportDialog
{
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

    private string _text = "";
    private Task Import() => OnImport.InvokeAsync(_text);
}
