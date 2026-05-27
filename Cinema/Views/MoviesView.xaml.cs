using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Cinema.Helpers;
using Cinema.Models;
using Cinema.Services;
using MahApps.Metro.IconPacks;

namespace Cinema.Views
{
    public partial class MoviesView : UserControl
    {
        private List<Movie> _allMovies = new();
        private readonly HashSet<string> _selectedGenres = new();
        private Movie? _heroMovie;

        public MoviesView()
        {
            InitializeComponent();
            LoadMovies();
        }

        private void LoadMovies()
        {
            try
            {
                var db = DatabaseService.Instance;
                _allMovies = db.GetAllMovies(200);

                if (_allMovies.Count == 0)
                {
                    LoadingText.Text = "Нет фильмов в базе данных";
                    return;
                }

                LoaderPanel.Visibility = Visibility.Collapsed;
                HeroSection.Visibility = Visibility.Visible;
                FilterSection.Visibility = Visibility.Visible;
                ResultsSection.Visibility = Visibility.Visible;

                LoadHero();
                LoadGenreChips();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                LoadingText.Text = $"Ошибка: {ex.Message}";
            }
        }

        // ============ HERO ============
        private void LoadHero()
        {
            _heroMovie = _allMovies.OrderByDescending(m => m.Rating).First();

            HeroTitle.Text = _heroMovie.Title;
            HeroRating.Text = _heroMovie.RatingFormatted;
            HeroYear.Text = _heroMovie.YearFormatted;
            HeroGenres.Text = string.Join(" • ", _heroMovie.Genres.Select(g => g.Name));
            HeroDescription.Text = _heroMovie.Description;

            var url = !string.IsNullOrEmpty(_heroMovie.BackgroundUrl) ? _heroMovie.BackgroundUrl : _heroMovie.PosterUrl;
            ImageHelper.SetImage(HeroImage, url, 1280);
        }

        private void HeroPlayBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_heroMovie != null) OpenMovieDetail(_heroMovie.Id);
        }

        // ============ ЧИПЫ ЖАНРОВ ============
        private void LoadGenreChips()
        {
            GenreChipsPanel.Children.Clear();

            var genres = _allMovies
                .SelectMany(m => m.Genres.Select(g => g.Name))
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            foreach (var name in genres)
            {
                var chip = CreateGenreChip(name);
                GenreChipsPanel.Children.Add(chip);
            }
        }

        private Border CreateGenreChip(string genreName)
        {
            var border = new Border
            {
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(16, 7, 16, 7),
                Margin = new Thickness(0, 0, 8, 0),
                Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0F)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x35)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Tag = genreName
            };

            var tb = new TextBlock
            {
                Text = genreName,
                Foreground = new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB)),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            };
            border.Child = tb;

            border.MouseLeftButtonDown += (s, e) =>
            {
                if (_selectedGenres.Contains(genreName))
                    _selectedGenres.Remove(genreName);
                else
                    _selectedGenres.Add(genreName);

                UpdateChipVisual(border, _selectedGenres.Contains(genreName));
                ApplyFilters();
            };

            return border;
        }

        private void UpdateChipVisual(Border chip, bool selected)
        {
            if (selected)
            {
                chip.Background = new SolidColorBrush(Color.FromRgb(0xE5, 0x09, 0x14));
                chip.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE5, 0x09, 0x14));
                ((TextBlock)chip.Child).Foreground = Brushes.White;
            }
            else
            {
                chip.Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0F));
                chip.BorderBrush = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x35));
                ((TextBlock)chip.Child).Foreground = new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB));
            }
        }

        // ============ ФИЛЬТРАЦИЯ + ПОИСК ============
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchPlaceholder.Visibility =
                string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            ApplyFilters();
        }

        private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilters();
        }

        private void ResetBtn_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            _selectedGenres.Clear();
            foreach (var child in GenreChipsPanel.Children)
                if (child is Border b) UpdateChipVisual(b, false);
            SortBox.SelectedIndex = 0;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            var query = SearchBox.Text?.Trim().ToLowerInvariant() ?? "";
            IEnumerable<Movie> q = _allMovies;

            if (!string.IsNullOrEmpty(query))
            {
                q = q.Where(m =>
                    (m.Title?.ToLowerInvariant().Contains(query) ?? false) ||
                    (m.OriginalTitle?.ToLowerInvariant().Contains(query) ?? false) ||
                    (m.Director?.ToLowerInvariant().Contains(query) ?? false) ||
                    m.Actors.Any(a => a.ToLowerInvariant().Contains(query)));
            }

            if (_selectedGenres.Count > 0)
            {
                q = q.Where(m => _selectedGenres.All(sel => m.Genres.Any(g => g.Name == sel)));
            }

            int sortIdx = SortBox?.SelectedIndex ?? 0;
            q = sortIdx switch
            {
                1 => q.OrderByDescending(m => m.ReleaseYear ?? 0),
                2 => q.OrderBy(m => m.ReleaseYear ?? 0),
                3 => q.OrderBy(m => m.Title),
                4 => q.OrderByDescending(m => m.ViewsCount),
                _ => q.OrderByDescending(m => m.Rating)
            };

            var list = q.ToList();
            RenderResults(list);
        }

        private void RenderResults(List<Movie> movies)
        {
            ResultsPanel.Children.Clear();
            ResultsCount.Text = $"Найдено: {movies.Count}";

            if (_selectedGenres.Count > 0 || !string.IsNullOrEmpty(SearchBox.Text))
                ResultsTitle.Text = "Результаты поиска";
            else
                ResultsTitle.Text = "Все фильмы";

            if (movies.Count == 0)
            {
                EmptyResults.Visibility = Visibility.Visible;
                return;
            }
            EmptyResults.Visibility = Visibility.Collapsed;

            foreach (var m in movies)
                ResultsPanel.Children.Add(CreateMovieCard(m));
        }

        // ============ КАРТОЧКА ============
        private Border CreateMovieCard(Movie movie)
        {
            var outer = new Border
            {
                Width = 195,
                Margin = new Thickness(8),
                Cursor = Cursors.Hand,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x24)),
                Tag = movie.Id,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            var scale = new ScaleTransform(1, 1);
            outer.RenderTransform = scale;

            outer.MouseEnter += (s, e) =>
            {
                scale.ScaleX = 1.05;
                scale.ScaleY = 1.05;
                outer.Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 24,
                    ShadowDepth = 0,
                    Opacity = 0.7
                };
            };
            outer.MouseLeave += (s, e) =>
            {
                scale.ScaleX = 1;
                scale.ScaleY = 1;
                outer.Effect = null;
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Постер
            var posterWrap = new Border
            {
                CornerRadius = new CornerRadius(10, 10, 0, 0),
                ClipToBounds = true,
                Height = 280,
                Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0F))
            };
            var posterGrid = new Grid();
            var image = new Image { Stretch = Stretch.UniformToFill };
            // АСИНХРОННАЯ загрузка - не блокирует UI
            ImageHelper.SetImage(image, movie.PosterUrl, 400);
            posterGrid.Children.Add(image);

            // Бейдж рейтинга
            var ratingBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xC0, 0x00, 0x00, 0x00)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(8),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            var badgeStack = new StackPanel { Orientation = Orientation.Horizontal };
            badgeStack.Children.Add(new PackIconMaterial
            {
                Kind = PackIconMaterialKind.Star,
                Width = 12,
                Height = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xF5, 0xC5, 0x18)),
                VerticalAlignment = VerticalAlignment.Center
            });
            badgeStack.Children.Add(new TextBlock
            {
                Text = movie.RatingFormatted,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Margin = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            ratingBadge.Child = badgeStack;
            posterGrid.Children.Add(ratingBadge);

            posterWrap.Child = posterGrid;
            Grid.SetRow(posterWrap, 0);
            grid.Children.Add(posterWrap);

            // Инфо
            var info = new StackPanel { Margin = new Thickness(12, 10, 12, 14) };
            info.Children.Add(new TextBlock
            {
                Text = movie.Title,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 14,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            var sub = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            sub.Children.Add(new TextBlock
            {
                Text = movie.YearFormatted,
                Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x88)),
                FontSize = 12
            });
            if (movie.Genres.Count > 0)
            {
                sub.Children.Add(new TextBlock
                {
                    Text = "  •  ",
                    Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x88)),
                    FontSize = 12
                });
                sub.Children.Add(new TextBlock
                {
                    Text = movie.Genres[0].Name,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x88)),
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }
            info.Children.Add(sub);
            Grid.SetRow(info, 1);
            grid.Children.Add(info);

            outer.Child = grid;
            outer.MouseLeftButtonDown += (s, e) => OpenMovieDetail(movie.Id);
            return outer;
        }

        private void OpenMovieDetail(int movieId)
        {
            var mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.NavigateToMovieDetail(movieId);
        }
    }
}