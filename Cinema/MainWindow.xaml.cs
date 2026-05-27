using System.Windows;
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
            UserText.Visibility = isAuth ? Visibility.Visible : Visibility.Collapsed;

            if (isAuth && AuthService.Instance.CurrentUser != null)
            {
                UserText.Text = $"👤 {AuthService.Instance.CurrentUser.Username}";
            }
        }

        // НОВЫЙ МЕТОД - ПЕРЕХОД НА ГЛАВНУЮ ПРИ КЛИКЕ НА ЛОГОТИП
        private void LogoBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigateToMovies();
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new LoginView());
        }

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            AuthService.Instance.Logout();
            NavigateToMovies();
        }

        private void ProfileBtn_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ProfileView());
        }

        private void FavoritesBtn_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new FavoritesView());
        }

        public void NavigateToMovies()
        {
            MainFrame.Navigate(new MoviesView());
        }

        public void NavigateToMovieDetail(int movieId)
        {
            MainFrame.Navigate(new MovieDetailView(movieId));
        }
    }
}