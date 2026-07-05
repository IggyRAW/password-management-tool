using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Helpers;
using PasswordManager.Models;

namespace PasswordManager.ViewModels;

public partial class EntryEditorViewModel : ObservableObject
{
    [ObservableProperty]
    private int _id;

    [ObservableProperty]
    private int? _projectId;

    [ObservableProperty]
    private EntryCategory _category = EntryCategory.WebAccount;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _url = string.Empty;

    [ObservableProperty]
    private string _notes = string.Empty;

    [ObservableProperty]
    private string _tagsText = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public EntryEditorViewModel(IReadOnlyList<Project> projects, int? defaultProjectId = null)
    {
        Projects = projects;
        ProjectId = defaultProjectId;
    }

    public IReadOnlyList<Project> Projects { get; }

    public Project? SelectedProject
    {
        get => ProjectId.HasValue ? Projects.FirstOrDefault(p => p.Id == ProjectId.Value) : null;
        set => ProjectId = value?.Id;
    }

    public Array Categories => Enum.GetValues<EntryCategory>();

    public static EntryEditorViewModel FromEntry(PasswordEntry entry, IReadOnlyList<Project> projects) => new(projects)
    {
        Id = entry.Id,
        ProjectId = entry.ProjectId,
        Category = entry.Category,
        Title = entry.Title,
        Username = entry.Username,
        Password = entry.Password,
        Url = entry.Url,
        Notes = entry.Notes,
        TagsText = TagParser.Format(entry.Tags)
    };

    public PasswordEntry ToEntry()
    {
        var project = Projects.FirstOrDefault(p => p.Id == ProjectId);
        return new PasswordEntry
        {
            Id = Id,
            ProjectId = ProjectId,
            ProjectName = project?.Name ?? string.Empty,
            Category = Category,
            Title = Title.Trim(),
            Username = Username,
            Password = Password,
            Url = Url,
            Notes = Notes,
            Tags = TagParser.Parse(TagsText)
        };
    }

    public bool Validate()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            ErrorMessage = "タイトルを入力してください。";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "パスワードを入力してください。";
            return false;
        }

        ErrorMessage = string.Empty;
        return true;
    }

    [RelayCommand]
    private void GeneratePassword()
    {
        Password = PasswordGenerator.Generate();
        IsPasswordVisible = true;
    }

    [RelayCommand]
    private void TogglePasswordVisibility() => IsPasswordVisible = !IsPasswordVisible;
}
