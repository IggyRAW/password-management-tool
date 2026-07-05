using System.Windows;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class ProjectManagerDialog : Window
{
    private readonly ProjectManagerViewModel _viewModel;

    public ProjectManagerDialog(ProjectManagerViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }

    private async void SaveAndCloseButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_viewModel.ProjectName) && _viewModel.SelectedProject is null)
        {
            Close();
            return;
        }

        await _viewModel.SaveProjectCommand.ExecuteAsync(null);
        if (string.IsNullOrEmpty(_viewModel.ErrorMessage))
        {
            Close();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
