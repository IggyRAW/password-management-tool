using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public partial class ProjectManagerViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;

    [ObservableProperty]
    private Project? _selectedProject;

    [ObservableProperty]
    private string _projectName = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public ProjectManagerViewModel(ISessionService sessionService)
    {
        _sessionService = sessionService;
    }

    public IReadOnlyList<Project> Projects => _sessionService.Projects;

    partial void OnSelectedProjectChanged(Project? value)
    {
        ProjectName = value?.Name ?? string.Empty;
    }

    [RelayCommand]
    private async Task SaveProjectAsync()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(ProjectName))
        {
            ErrorMessage = "プロジェクト名を入力してください。";
            return;
        }

        var duplicate = _sessionService.Projects.Any(p =>
            p.Name.Equals(ProjectName.Trim(), StringComparison.OrdinalIgnoreCase) &&
            p.Id != SelectedProject?.Id);

        if (duplicate)
        {
            ErrorMessage = "同じ名前のプロジェクトが既に存在します。";
            return;
        }

        if (SelectedProject is null)
        {
            await _sessionService.SaveProjectAsync(new Project { Name = ProjectName.Trim() });
            ProjectName = string.Empty;
            OnPropertyChanged(nameof(Projects));
            return;
        }

        SelectedProject.Name = ProjectName.Trim();
        await _sessionService.SaveProjectAsync(SelectedProject);
        OnPropertyChanged(nameof(Projects));
    }

    [RelayCommand]
    private void NewProject()
    {
        SelectedProject = null;
        ProjectName = string.Empty;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task DeleteProjectAsync()
    {
        if (SelectedProject is null)
        {
            return;
        }

        var entryCount = _sessionService.Entries.Count(e => e.ProjectId == SelectedProject.Id);
        var message = entryCount > 0
            ? $"「{SelectedProject.Name}」を削除しますか？\n{entryCount} 件のエントリは「未分類」になります。"
            : $"「{SelectedProject.Name}」を削除しますか？";

        var confirm = System.Windows.MessageBox.Show(
            message,
            "削除の確認",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        await _sessionService.DeleteProjectAsync(SelectedProject.Id);
        SelectedProject = null;
        ProjectName = string.Empty;
        OnPropertyChanged(nameof(Projects));
    }
}
