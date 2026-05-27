using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cinema.Models;
using Cinema.Services;

namespace Cinema.Views
{
    public partial class MovieDetailView : UserControl
    {
        private int _movieId;
        private Movie? _movie;

        public MovieDetailView(int movieId)
        {
            InitializeComponent();
            _movieId = movieId;
            LoadMovie();
        }

        private void LoadMovie()
        {
            var db = DatabaseService.Instance;
            _movie = db.GetMovieById(_movieId);

            if (_movie != null)
            {
                TitleText.Text = _movie.Title;
                InfoText.Text = $"{_movie.YearFormatted} | {_movie.DurationFormatted} | {_movie.Country}";
                RatingText.Text = $"⭐ {_movie.RatingFormatted}/10";
                GenresText.Text = string.Join(" • ", _movie.Genres.Select(g => g.Name));
                DirectorText.Text = $"Режиссер: {_movie.Director}";
                DescriptionText.Text = _movie.Description;

                if (!string.IsNullOrEmpty(_movie.PosterUrl))
                {
                    try { PosterImage.Source = new BitmapImage(new Uri(_movie.PosterUrl)); } catch { }
                }

                if (_movie.Actors.Length > 0)
                {
                    foreach (var actor in _movie.Actors.Take(10))
                    {
                        var border = new Border
                        {
                            Background = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                            Padding = new Thickness(12, 6, 12, 6),
                            Margin = new Thickness(0, 0, 8, 0)
                        };
                        border.Child = new TextBlock { Text = actor, Foreground = Brushes.White };
                        CastPanel.Children.Add(border);
                    }
                }

                var auth = AuthService.Instance;
                if (auth.IsAuthenticated && auth.CurrentUser != null)
                {
                    var isFav = db.IsFavorite(auth.CurrentUser.Id, _movieId);
                    UpdateFavoriteButton(isFav);
                }

                LoadComments();
            }
        }

        private void LoadComments()
        {
            var db = DatabaseService.Instance;
            var comments = db.GetMovieComments(_movieId);
            CommentsList.ItemsSource = comments;
        }

        private void UpdateFavoriteButton(bool isFavorite)
        {
            FavoriteBtn.Content = isFavorite ? "★ В избранном" : "☆ Добавить в избранное";
            FavoriteBtn.Background = isFavorite ? new SolidColorBrush(Color.FromRgb(229, 9, 20)) : Brushes.Transparent;
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.NavigateToMovies();
        }

        private void FavoriteBtn_Click(object sender, RoutedEventArgs e)
        {
            var auth = AuthService.Instance;
            if (!auth.IsAuthenticated)
            {
                MessageBox.Show("Войдите в аккаунт, чтобы добавлять в избранное", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var db = DatabaseService.Instance;
            var isFavorite = db.ToggleFavorite(auth.CurrentUser!.Id, _movieId);
            UpdateFavoriteButton(isFavorite);
        }

        private void SubmitComment_Click(object sender, RoutedEventArgs e)
        {
            var auth = AuthService.Instance;
            if (!auth.IsAuthenticated)
            {
                MessageBox.Show("Войдите в аккаунт, чтобы оставить комментарий", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var content = CommentBox.Text;
            if (string.IsNullOrWhiteSpace(content))
                return;

            var db = DatabaseService.Instance;
            db.AddComment(auth.CurrentUser!.Id, _movieId, content);
            CommentBox.Text = "";
            LoadComments();
        }
    }
}