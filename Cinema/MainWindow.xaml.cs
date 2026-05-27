using System.Windows;
using System.Windows.Input;
using Cinema.Services;
using Cinema.Views;

namespace Cinema
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            AuthService.Instance.OnAuthStateChanged += UpdateUI;
            UpdateUI();
            MainFrame.Navigate(new MoviesView());
        }

        private void UpdateUI()
        {
            bool isAuth = AuthService.Instance.IsAuthenticated;

            LoginBtn.Visibility = isAuth ? Visibility.Collapsed : Visibility.Visible;
            LogoutBtn.Visibility = isAuth ? Visibility.Visible : Visibility.Collapsed;
            ProfileBtn.Visibility = isAuth ? Visibility.Visible : Visibility.Collapsed;
            FavoritesBtn.Visibility = isAuth ? Visibility.Visible : Visibility.Collapsed;

            if (isAuth && AuthService.Instance.CurrentUser != null)
            {
                UserText.Text = AuthService.Instance.CurrentUser.Username;
            }
        }

        private void LogoBtn_Click(object sender, RoutedEventArgs e) => NavigateToMovies();
        private void LoginBtn_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new LoginView());
        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            AuthService.Instance.Logout();
            NavigateToMovies();
        }
        private void ProfileBtn_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ProfileView());
        private void FavoritesBtn_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new FavoritesView());

        public void NavigateToMovies() => MainFrame.Navigate(new MoviesView());
        public void NavigateToMovieDetail(int movieId) => MainFrame.Navigate(new MovieDetailView(movieId));

        // ---- Кастомные кнопки окна -----
        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                if (e.ClickCount == 2)
                    WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                else
                    DragMove();
            }
        }

        private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void MaximizeBtn_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
    }
}