using System.Windows;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class EntryEditorDialog : Window
{
    public EntryEditorDialog(EntryEditorViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EntryEditorViewModel viewModel)
        {
            return;
        }

        if (!viewModel.Validate())
        {
            return;
        }

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
