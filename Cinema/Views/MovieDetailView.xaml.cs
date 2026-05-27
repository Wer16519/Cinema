using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Cinema.Services;
using MahApps.Metro.IconPacks;

namespace Cinema.Views
{
    public partial class MovieDetailView : UserControl
    {
        private int _movieId;
        private Models.Movie? _movie;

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
                RatingText.Text = _movie.RatingFormatted;
                YearText.Text = _movie.YearFormatted;
                DurationText.Text = _movie.DurationFormatted;
                CountryText.Text = string.IsNullOrEmpty(_movie.Country) ? "—" : _movie.Country;
                GenresText.Text = string.Join(" • ", _movie.Genres.Select(g => g.Name));
                DirectorText.Text = string.IsNullOrEmpty(_movie.Director) ? "" : $"Режиссёр: {_movie.Director}";
                DescriptionText.Text = _movie.Description;

                // ИСПРАВЛЕНО: Используем асинхронный SetImage вместо синхронного Load
                Cinema.Helpers.ImageHelper.SetImage(PosterImage, _movie.PosterUrl, 600);
                var bg = !string.IsNullOrEmpty(_movie.BackgroundUrl) ? _movie.BackgroundUrl : _movie.PosterUrl;
                Cinema.Helpers.ImageHelper.SetImage(BackdropImage, bg, 1280);

                if (_movie.Actors.Length > 0)
                {
                    foreach (var actor in _movie.Actors.Take(12))
                    {
                        var border = new Border
                        {
                            Background = (Brush)Application.Current.FindResource("SurfaceBrush"),
                            CornerRadius = new CornerRadius(20),
                            Padding = new Thickness(14, 8, 14, 8),
                            Margin = new Thickness(0, 0, 8, 0),
                            BorderBrush = (Brush)Application.Current.FindResource("BorderBrush"),
                            BorderThickness = new Thickness(1)
                        };
                        var sp = new StackPanel { Orientation = Orientation.Horizontal };
                        sp.Children.Add(new PackIconMaterial
                        {
                            Kind = PackIconMaterialKind.Account,
                            Width = 14,
                            Height = 14,
                            Foreground = (Brush)Application.Current.FindResource("AccentBrush"),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        sp.Children.Add(new TextBlock
                        {
                            Text = actor,
                            Foreground = Brushes.White,
                            Margin = new Thickness(8, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        border.Child = sp;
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
            FavoriteIcon.Kind = isFavorite ? PackIconMaterialKind.Heart : PackIconMaterialKind.HeartOutline;
            FavoriteText.Text = isFavorite ? "В избранном" : "В избранное";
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
                MessageBox.Show("Войдите в аккаунт, чтобы добавлять в избранное", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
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
                MessageBox.Show("Войдите в аккаунт, чтобы оставить комментарий", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var content = CommentBox.Text;
            if (string.IsNullOrWhiteSpace(content)) return;

            var db = DatabaseService.Instance;
            db.AddComment(auth.CurrentUser!.Id, _movieId, content);
            CommentBox.Text = "";
            LoadComments();
        }
    }
}