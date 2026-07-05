using CommunityToolkit.Mvvm.ComponentModel;

namespace PasswordManager.Models;

public partial class TagFilterItem : ObservableObject
{
    public string Name { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _isSelected;

    public Action? SelectionChanged { get; set; }

    partial void OnIsSelectedChanged(bool value) => SelectionChanged?.Invoke();
}
