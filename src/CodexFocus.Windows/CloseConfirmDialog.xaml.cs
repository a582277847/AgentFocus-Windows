using System.Windows;

namespace CodexFocus.Windows;

public partial class CloseConfirmDialog : Window
{
    public CloseConfirmDialog()
    {
        InitializeComponent();
    }

    public bool ShouldMinimizeToTray => MinimizeRadio.IsChecked == true;

    public bool RememberChoice => RememberCheckBox.IsChecked == true;

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
