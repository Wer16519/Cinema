using System.Windows;
using System.Windows.Controls;
using Cinema.Services;
using Cinema.Helpers;

namespace Cinema.Views
{
    public partial class RegisterView : UserControl
    {
        public RegisterView()
        {
            InitializeComponent();
        }

        private void SubmitBtn_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameBox.Text.Trim();
            var email = EmailBox.Text.Trim();
            var fullName = FullNameBox.Text.Trim();
            var password = PasswordBox.Password;
            var confirmPassword = ConfirmPasswordBox.Password;

            // Проверки
            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("Введите логин");
                return;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ShowError("Введите email");
                return;
            }

            if (!email.Contains("@") || !email.Contains("."))
            {
                ShowError("Введите корректный email");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Введите пароль");
                return;
            }

            if (password.Length < 3)
            {
                ShowError("Пароль должен быть не менее 3 символов");
                return;
            }

            if (password != confirmPassword)
            {
                ShowError("Пароли не совпадают");
                return;
            }

            var auth = AuthService.Instance;
            if (auth.Register(username, email, password, fullName))
            {
                // Автоматический вход после регистрации
                if (auth.Login(username, password))
                {
                    var mainWindow = (MainWindow)Application.Current.MainWindow;
                    mainWindow.NavigateToMovies();
                }
                else
                {
                    var mainWindow = (MainWindow)Application.Current.MainWindow;
                    mainWindow.MainFrame.Navigate(new LoginView());
                }
            }
            else
            {
                ShowError("Пользователь с таким логином или email уже существует");
            }
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.MainFrame.Navigate(new LoginView());
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}