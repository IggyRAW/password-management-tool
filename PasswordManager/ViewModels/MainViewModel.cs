using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Helpers;
using PasswordManager.Models;
using PasswordManager.Services;
using PasswordManager.Views;

namespace PasswordManager.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;
    private readonly HashSet<string> _selectedTags = new(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private PasswordEntry? _selectedEntry;

    [ObservableProperty]
    private Project? _selectedProject;

    [ObservableProperty]
    private bool _showingAllProjects = true;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _filterAll = true;

    [ObservableProperty]
    private bool _filterAws;

    [ObservableProperty]
    private bool _filterDatabase;

    [ObservableProperty]
    private bool _filterServer;

    [ObservableProperty]
    private bool _filterApi;

    [ObservableProperty]
    private bool _filterWebAccount;

    public MainViewModel(ISessionService sessionService)
    {
        _sessionService = sessionService;
        Projects = new ObservableCollection<Project>(_sessionService.Projects);
        TagFilters = [];
        EntriesView = System.Windows.Data.CollectionViewSource.GetDefaultView(_sessionService.Entries);
        EntriesView.Filter = FilterEntry;
        RefreshTagFilters();
    }

    public ObservableCollection<Project> Projects { get; }

    public ObservableCollection<TagFilterItem> TagFilters { get; }

    public System.ComponentModel.ICollectionView EntriesView { get; }

    public event Action? LogoutRequested;

    public void RefreshView()
    {
        Projects.Clear();
        foreach (var project in _sessionService.Projects)
        {
            Projects.Add(project);
        }

        RefreshTagFilters();
        EntriesView.Refresh();
        OnPropertyChanged(nameof(EntriesView));
    }

    partial void OnSearchTextChanged(string value) => EntriesView.Refresh();

    partial void OnSelectedProjectChanged(Project? value)
    {
        ShowingAllProjects = value is null;
        EntriesView.Refresh();
    }

    partial void OnFilterAllChanged(bool value)
    {
        if (value)
        {
            SetCategoryFilters(false);
        }

        EntriesView.Refresh();
    }

    partial void OnFilterAwsChanged(bool value) => HandleCategoryFilterChanged(value);
    partial void OnFilterDatabaseChanged(bool value) => HandleCategoryFilterChanged(value);
    partial void OnFilterServerChanged(bool value) => HandleCategoryFilterChanged(value);
    partial void OnFilterApiChanged(bool value) => HandleCategoryFilterChanged(value);
    partial void OnFilterWebAccountChanged(bool value) => HandleCategoryFilterChanged(value);

    [RelayCommand]
    private void SelectAllProjects()
    {
        SelectedProject = null;
        ShowingAllProjects = true;
        EntriesView.Refresh();
    }

    private void OnTagSelectionChanged()
    {
        _selectedTags.Clear();
        foreach (var tag in TagFilters.Where(t => t.IsSelected))
        {
            _selectedTags.Add(tag.Name);
        }

        EntriesView.Refresh();
    }

    [RelayCommand]
    private void ClearTagFilters()
    {
        _selectedTags.Clear();
        foreach (var tag in TagFilters)
        {
            tag.IsSelected = false;
        }

        EntriesView.Refresh();
    }

    [RelayCommand]
    private void ManageProjects()
    {
        var viewModel = new ProjectManagerViewModel(_sessionService);
        var dialog = new ProjectManagerDialog(viewModel)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        dialog.ShowDialog();
        RefreshView();
        StatusMessage = "プロジェクトを更新しました。";
    }

    [RelayCommand]
    private void CopyUsername()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        ClipboardHelper.CopyText(SelectedEntry.Username);
        StatusMessage = "ユーザー名をコピーしました。";
    }

    [RelayCommand]
    private void CopyPassword()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        ClipboardHelper.CopyText(SelectedEntry.Password);
        StatusMessage = "パスワードをコピーしました。";
    }

    [RelayCommand]
    private void CopyUrl()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        ClipboardHelper.CopyText(SelectedEntry.Url);
        StatusMessage = "URL をコピーしました。";
    }

    [RelayCommand]
    private void TogglePasswordVisibility() => IsPasswordVisible = !IsPasswordVisible;

    [RelayCommand]
    private async Task AddEntryAsync()
    {
        var editor = new EntryEditorViewModel(_sessionService.Projects, SelectedProject?.Id);
        var dialog = new EntryEditorDialog(editor)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var id = await _sessionService.SaveEntryAsync(editor.ToEntry());
        RefreshView();
        SelectedEntry = _sessionService.Entries.FirstOrDefault(e => e.Id == id);
        StatusMessage = "エントリを追加しました。";
    }

    [RelayCommand]
    private async Task EditEntryAsync()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        var editor = EntryEditorViewModel.FromEntry(SelectedEntry, _sessionService.Projects);
        var dialog = new EntryEditorDialog(editor)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        await _sessionService.SaveEntryAsync(editor.ToEntry());
        RefreshView();
        SelectedEntry = _sessionService.Entries.FirstOrDefault(e => e.Id == editor.Id);
        StatusMessage = "エントリを更新しました。";
    }

    [RelayCommand]
    private async Task DeleteEntryAsync()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            $"「{SelectedEntry.Title}」を削除しますか？",
            "削除の確認",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        var id = SelectedEntry.Id;
        await _sessionService.DeleteEntryAsync(id);
        SelectedEntry = null;
        RefreshView();
        StatusMessage = "エントリを削除しました。";
    }

    [RelayCommand]
    private void Logout()
    {
        _sessionService.Logout();
        LogoutRequested?.Invoke();
    }

    private void RefreshTagFilters()
    {
        var previouslySelected = _selectedTags.ToHashSet(StringComparer.OrdinalIgnoreCase);
        TagFilters.Clear();
        _selectedTags.Clear();

        foreach (var tag in _sessionService.AllTags)
        {
            var isSelected = previouslySelected.Contains(tag);
            var item = new TagFilterItem
            {
                Name = tag,
                IsSelected = isSelected,
                SelectionChanged = OnTagSelectionChanged
            };
            TagFilters.Add(item);
            if (isSelected)
            {
                _selectedTags.Add(tag);
            }
        }
    }

    private void HandleCategoryFilterChanged(bool isChecked)
    {
        if (isChecked)
        {
            FilterAll = false;
        }
        else if (!HasAnyCategoryFilter())
        {
            FilterAll = true;
        }

        EntriesView.Refresh();
    }

    private void SetCategoryFilters(bool value)
    {
        FilterAws = value;
        FilterDatabase = value;
        FilterServer = value;
        FilterApi = value;
        FilterWebAccount = value;
    }

    private bool HasAnyCategoryFilter() =>
        FilterAws || FilterDatabase || FilterServer || FilterApi || FilterWebAccount;

    private bool FilterEntry(object item)
    {
        if (item is not PasswordEntry entry)
        {
            return false;
        }

        if (!ShowingAllProjects && SelectedProject is not null && entry.ProjectId != SelectedProject.Id)
        {
            return false;
        }

        if (_selectedTags.Count > 0 && !_selectedTags.Any(tag => entry.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var matchesSearch =
                entry.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                entry.ProjectName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                entry.Tags.Any(tag => tag.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            if (!matchesSearch)
            {
                return false;
            }
        }

        if (FilterAll)
        {
            return true;
        }

        return entry.Category switch
        {
            EntryCategory.Aws => FilterAws,
            EntryCategory.Database => FilterDatabase,
            EntryCategory.Server => FilterServer,
            EntryCategory.Api => FilterApi,
            EntryCategory.WebAccount => FilterWebAccount,
            _ => false
        };
    }
}
