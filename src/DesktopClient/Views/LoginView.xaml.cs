using System.Windows.Controls;
using DesktopClient.ViewModels;

namespace DesktopClient.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
    }

    private void OnPasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is AuthViewModel vm && sender is PasswordBox box)
        {
            vm.Password = box.Password;
        }
    }
}
