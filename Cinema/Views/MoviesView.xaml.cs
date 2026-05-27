using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Cinema.Models;
using Cinema.Services;

namespace Cinema.Views
{
    public partial class MoviesView : UserControl
    {
        private List<Movie> _allMovies = new List<Movie>();

        public MoviesView()
        {
            InitializeComponent();
            LoadMovies();
        }

        private async void LoadMovies()
        {
            try
            {
                var db = DatabaseService.Instance;
                _allMovies = db.GetAllMovies(50);

                if (_allMovies.Count > 0)
                {
                    LoadingText.Visibility = Visibility.Collapsed;
                    PopularSection.Visibility = Visibility.Visible;
                    GenresControl.Visibility = Visibility.Visible;

                    LoadPopularMovies();
                    LoadGenres();
                }
                else
                {
                    LoadingText.Text = "Нет фильмов в базе данных";
                }
            }
            catch (Exception ex)
            {
                LoadingText.Text = $"Ошибка: {ex.Message}";
            }
        }

        private void LoadPopularMovies()
        {
            var popular = _allMovies.OrderByDescending(m => m.Rating).Take(10).ToList();
            PopularPanel.Children.Clear();

            foreach (var movie in popular)
            {
                PopularPanel.Children.Add(CreateMovieCard(movie));
            }
        }

        private void LoadGenres()
        {
            var db = DatabaseService.Instance;
            var genres = db.GetAllGenres();
            var items = new List<GenreSection>();

            foreach (var genre in genres)
            {
                var movies = _allMovies.Where(m => m.Genres.Any(g => g.Name == genre.Name)).Take(12).ToList();
                if (movies.Count > 0)
                {
                    items.Add(new GenreSection { Name = genre.Name, Movies = movies });
                }
            }

            GenresControl.ItemsSource = items;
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
                try
                {
                    image.Source = new BitmapImage(new Uri(movie.PosterUrl));
                }
                catch { }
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

            var year = new TextBlock
            {
                Text = movie.YearFormatted,
                Foreground = System.Windows.Media.Brushes.Gray,
                TextAlignment = TextAlignment.Center,
                FontSize = 12
            };

            stack.Children.Add(image);
            stack.Children.Add(title);
            stack.Children.Add(year);
            border.Child = stack;
            border.MouseLeftButtonDown += (s, e) => OpenMovieDetail(movie.Id);

            return border;
        }

        private void OpenMovieDetail(int movieId)
        {
            var mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.NavigateToMovieDetail(movieId);
        }

        private void MovieCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is int movieId)
            {
                OpenMovieDetail(movieId);
            }
        }
    }

    public class GenreSection
    {
        public string Name { get; set; } = "";
        public List<Movie> Movies { get; set; } = new List<Movie>();
    }
}