using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;

namespace AkGaming.Gamenight.Shared.Components;

public partial class CateringOptionGroupsEditor
{
    [Parameter, EditorRequired] public List<CateringOptionGroup> Groups { get; set; } = default!;

    private void AddGroup() => Groups.Add(new CateringOptionGroup { Choices = ["", ""] });
    private void RemoveGroup(CateringOptionGroup group) => Groups.Remove(group);
    private static void AddChoice(CateringOptionGroup group) => group.Choices.Add("");
    private static void RemoveChoice(CateringOptionGroup group, int index) => group.Choices.RemoveAt(index);
}
