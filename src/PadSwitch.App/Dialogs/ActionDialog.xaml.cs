using System.Windows;

namespace PadSwitch.App.Dialogs;

public partial class ActionDialog : Window
{
    public ActionDialog(string title, string message, string secondaryText, string primaryText, bool dangerous = false)
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        SecondaryButton.Content = secondaryText;
        PrimaryButton.Content = primaryText;
        if (dangerous)
        {
            PrimaryButton.Style = (Style)FindResource("DangerButton");
        }
    }

    public bool PrimaryChosen { get; private set; }

    public void SecondaryButtonVisibility(bool visible) =>
        SecondaryButton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private void SecondaryButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        PrimaryChosen = false;
        DialogResult = false;
    }

    private void PrimaryButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        PrimaryChosen = true;
        DialogResult = true;
    }
}
