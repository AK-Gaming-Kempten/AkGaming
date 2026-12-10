using System.Text.Json;
using AkGaming.Gamenight.Contracts;
using Microsoft.AspNetCore.Components;

namespace AkGaming.Gamenight.Shared.Components;

public partial class CateringOptionGroupsEditor
{
    [Parameter, EditorRequired] public List<CateringOptionGroup> Groups { get; set; } = default!;
    [Parameter] public string? ItemName { get; set; }
    [Parameter] public EventCallback<List<CateringOptionGroup>> OnApply { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    private sealed class GroupDraft(int index, string name, string choices)
    {
        public int Index { get; } = index;
        public string Name { get; set; } = name;
        public string Choices { get; set; } = choices;
    }

    private List<CateringOptionGroup> _groups = [];
    private GroupDraft? _group;
    private string? _error;
    private ElementReference _groupName, _addGroup;
    private bool _focus = true;

    private bool AtGroupLimit => _groups.Count >= CateringOptionGroup.MaxGroups;

    protected override void OnInitialized() =>
        _groups = Groups.Select(group => new CateringOptionGroup { Name = group.Name, Choices = [.. group.Choices] }).ToList();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focus) return;
        _focus = false;
        if (_group is not null)
            await _groupName.FocusAsync();
        else if (!AtGroupLimit)
            await _addGroup.FocusAsync();
    }

    private void OpenGroup(int index)
    {
        if (index < 0 && AtGroupLimit) return;

        _group = index < 0
            ? new GroupDraft(index, "", "")
            : new GroupDraft(index, _groups[index].Name, string.Join('\n', _groups[index].Choices.Select(FormatChoice)));
        _focus = true;
    }

    private void CloseGroup()
    {
        _group = null;
        _error = null;
        _focus = true;
    }

    private void ClearError() => _error = null;

    private void SaveGroup()
    {
        if (_group is not { } draft) return;

        var choices = draft.Choices.Split('\n').Select(line => line.TrimEnd('\r'))
            .Where(line => !string.IsNullOrWhiteSpace(line)).Select(ReadChoice).ToList();
        var group = new CateringOptionGroup { Name = draft.Name, Choices = choices };
        var updated = _groups.ToList();
        if (draft.Index < 0)
            updated.Add(group);
        else
            updated[draft.Index] = group;

        _error = CateringOptionGroup.Validate(updated);
        if (_error is not null) return;

        _groups = updated;
        CloseGroup();
    }

    // Quote existing choices that would otherwise span multiple input rows.
    private static string FormatChoice(string choice) =>
        choice.StartsWith('"') || choice.Contains('\r') || choice.Contains('\n')
            ? JsonSerializer.Serialize(choice)
            : choice;

    private static string ReadChoice(string line)
    {
        if (line.Length > 1 && line.StartsWith('"') && line.EndsWith('"'))
        {
            try { return JsonSerializer.Deserialize<string>(line)!; }
            catch (JsonException) { return line; }
        }

        return line;
    }
}
