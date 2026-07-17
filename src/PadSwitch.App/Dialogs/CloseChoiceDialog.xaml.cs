using System.Windows;
using PadSwitch.App.Services;
using PadSwitch.Core;

namespace PadSwitch.App.Dialogs;

public partial class CloseChoiceDialog : Window
{
    public CloseChoiceDialog(Localizer text)
    {
        InitializeComponent();
        Title = text["CloseTitle"];
        TitleText.Text = text["CloseTitle"];
        MessageText.Text = text["CloseMessage"];
        HideOption.Content = text["HideToTray"];
        ExitOption.Content = text["Exit"];
        RememberCheckBox.Content = text["Remember"];
        CancelButton.Content = text["Cancel"];
        ConfirmButton.Content = text["Confirm"];
    }

    public CloseBehavior SelectedBehavior => ExitOption.IsChecked == true
        ? CloseBehavior.Exit
        : CloseBehavior.HideToTray;

    public bool Remember => RememberCheckBox.IsChecked == true;

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        DialogResult = false;
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        DialogResult = true;
    }
}
