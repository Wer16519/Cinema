using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Cinema.Models;
using Cinema.Services;

namespace Cinema.Views
{
    public partial class FavoritesView : UserControl
    {
        public FavoritesView()
        {
            InitializeComponent();
            LoadFavorites();
        }

        private void LoadFavorites()
        {
            var auth = AuthService.Instance;
            if (!auth.IsAuthenticated || auth.CurrentUser == null)
            {
                EmptyText.Text = "Войдите в аккаунт, чтобы увидеть избранное";
                EmptyText.Visibility = Visibility.Visible;
                return;
            }

            var db = DatabaseService.Instance;
            var favorites = db.GetUserFavorites(auth.CurrentUser.Id);

            if (favorites.Count == 0)
            {
                EmptyText.Visibility = Visibility.Visible;
                return;
            }

            foreach (var movie in favorites)
            {
                FavoritesPanel.Children.Add(CreateMovieCard(movie));
            }
        }

        private Border CreateMovieCard(Movie movie)
        {
            var border = new Border
            {
                Width = 160,
                Margin = new Thickness(8),
                Cursor = Cursors.Hand,
                Tag = movie.Id
            };

            var stack = new StackPanel();
            var image = new Image { Height = 240, Stretch = System.Windows.Media.Stretch.UniformToFill };

            if (!string.IsNullOrEmpty(movie.PosterUrl))
            {
                try { image.Source = new BitmapImage(new Uri(movie.PosterUrl)); } catch { }
            }

            var title = new TextBlock
            {
                Text = movie.Title,
                Foreground = System.Windows.Media.Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 160
            };

            stack.Children.Add(image);
            stack.Children.Add(title);
            border.Child = stack;
            border.MouseLeftButtonDown += (s, e) => OpenMovieDetail(movie.Id);

            return border;
        }

        private void OpenMovieDetail(int movieId)
        {
            var mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.NavigateToMovieDetail(movieId);
        }
    }
}