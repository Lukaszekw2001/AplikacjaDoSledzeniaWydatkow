using System.Configuration;
using System.Data;
using System.Windows;
using Aplikacja_do_sledzenia_wydatkow.Views;       
using Aplikacja_do_sledzenia_wydatkow.ViewModels;   

namespace Aplikacja_do_sledzenia_wydatkow
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            var loginWindow = new LoginView();
            var registerWindow = new RegisterView();
            loginWindow.DataContext = new LoginViewModel();
            registerWindow.Show();
            loginWindow.Show();
        }
    }
}