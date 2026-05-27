using System.Windows;
using System.Windows.Controls;
using Cinema.Services;
using Microsoft.Win32;

namespace Cinema.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private void SubmitBtn_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameBox.Text;
            var password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ErrorText.Text = "Заполните все поля";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            var auth = AuthService.Instance;
            if (auth.Login(username, password))
            {
                var mainWindow = (MainWindow)Application.Current.MainWindow;
                mainWindow.NavigateToMovies();
            }
            else
            {
                ErrorText.Text = "Неверный логин или пароль";
                ErrorText.Visibility = Visibility.Visible;
            }
        }

        // НОВЫЙ МЕТОД - ПЕРЕХОД НА РЕГИСТРАЦИЮ
        private void RegisterBtn_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.MainFrame.Navigate(new RegisterView());
        }
    }
}