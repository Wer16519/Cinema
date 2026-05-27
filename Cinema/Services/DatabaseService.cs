using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using Cinema.Models;
using Npgsql;

namespace Cinema.Services
{
    public class DatabaseService
    {
        private static DatabaseService? _instance;
        private readonly string _connectionString;

        public static DatabaseService Instance => _instance ??= new DatabaseService();

        private DatabaseService()
        {
            // ИЗМЕНИ ПАРОЛЬ НА СВОЙ!
            _connectionString = "Host=localhost;Port=5432;Database=film_library;Username=postgres;Password=12345";
        }

        private NpgsqlConnection GetConnection() => new NpgsqlConnection(_connectionString);

        public bool TestConnection()
        {
            try { using var c = GetConnection(); c.Open(); return true; }
            catch { return false; }
        }

        #region Auth

        public User? GetUserByUsername(string username)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("SELECT * FROM users WHERE username = @u AND is_active = true", conn);
            cmd.Parameters.AddWithValue("@u", username);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapToUser(r) : null;
        }

        public User? GetUserByEmail(string email)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("SELECT * FROM users WHERE email = @e AND is_active = true", conn);
            cmd.Parameters.AddWithValue("@e", email);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapToUser(r) : null;
        }

        public bool CreateUser(string username, string email, string passwordHash, string fullName)
        {
            using var conn = GetConnection(); conn.Open();
            const string sql = @"
                INSERT INTO users (username, email, password_hash, full_name, created_at, updated_at, last_login)
                VALUES (@u, @e, @p, @f, @c, @c, NULL)";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@e", email);
            cmd.Parameters.AddWithValue("@p", passwordHash);
            cmd.Parameters.AddWithValue("@f", string.IsNullOrEmpty(fullName) ? (object)DBNull.Value : fullName);
            cmd.Parameters.AddWithValue("@c", DateTime.Now);
            return cmd.ExecuteNonQuery() > 0;
        }

        public void UpdateLastLogin(int userId)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("UPDATE users SET last_login = @l WHERE id = @i", conn);
            cmd.Parameters.AddWithValue("@l", DateTime.Now);
            cmd.Parameters.AddWithValue("@i", userId);
            cmd.ExecuteNonQuery();
        }

        #endregion

        #region Movies

        private const string MovieSelectSql = @"
            SELECT m.id, m.title, m.original_title, m.description, m.release_year,
                   m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                   m.director, m.actors AS cast_arr, m.country, m.created_at, m.views_count,
                   COALESCE(
                       (SELECT array_agg(g.name ORDER BY g.name)
                        FROM movie_genres mg
                        JOIN genres g ON g.id = mg.genre_id
                        WHERE mg.movie_id = m.id), ARRAY[]::text[]) AS genre_names
            FROM movies m";

        public List<Movie> GetAllMovies(int limit = 100)
        {
            var movies = new List<Movie>();
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand(MovieSelectSql + " ORDER BY m.rating DESC LIMIT @l", conn);
            cmd.Parameters.AddWithValue("@l", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read()) movies.Add(MapToMovie(r));
            return movies;
        }

        public List<Movie> GetMoviesByGenre(string genreName, int limit = 50)
        {
            var movies = new List<Movie>();
            using var conn = GetConnection(); conn.Open();
            const string sql = @"
                SELECT m.id, m.title, m.original_title, m.description, m.release_year,
                       m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                       m.director, m.actors AS cast_arr, m.country, m.created_at, m.views_count,
                       COALESCE(
                           (SELECT array_agg(g2.name ORDER BY g2.name)
                            FROM movie_genres mg2
                            JOIN genres g2 ON g2.id = mg2.genre_id
                            WHERE mg2.movie_id = m.id), ARRAY[]::text[]) AS genre_names
                FROM movies m
                JOIN movie_genres mg ON m.id = mg.movie_id
                JOIN genres g ON mg.genre_id = g.id
                WHERE g.name = @g
                ORDER BY m.rating DESC
                LIMIT @l";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@g", genreName);
            cmd.Parameters.AddWithValue("@l", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read()) movies.Add(MapToMovie(r));
            return movies;
        }

        public Movie? GetMovieById(int id)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand(MovieSelectSql + " WHERE m.id = @i", conn);
            cmd.Parameters.AddWithValue("@i", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapToMovie(r) : null;
        }

        public List<Movie> GetTopMovies(int limit = 10) => GetAllMovies(limit);

        #endregion

        #region Ratings

        public int? GetUserRating(int userId, int movieId)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("SELECT rating_value FROM ratings WHERE user_id=@u AND movie_id=@m", conn);
            cmd.Parameters.AddWithValue("@u", userId);
            cmd.Parameters.AddWithValue("@m", movieId);
            var r = cmd.ExecuteScalar();
            return r != null ? Convert.ToInt32(r) : null;
        }

        public bool RateMovie(int userId, int movieId, int rating, string? review = null)
        {
            using var conn = GetConnection(); conn.Open();
            using var check = new NpgsqlCommand("SELECT id FROM ratings WHERE user_id=@u AND movie_id=@m", conn);
            check.Parameters.AddWithValue("@u", userId);
            check.Parameters.AddWithValue("@m", movieId);
            var exists = check.ExecuteScalar() != null;

            string sql = exists
                ? @"UPDATE ratings SET rating_value=@r, review=@rev, updated_at=@t WHERE user_id=@u AND movie_id=@m"
                : @"INSERT INTO ratings (user_id, movie_id, rating_value, review, created_at, updated_at)
                    VALUES (@u, @m, @r, @rev, @t, @t)";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@u", userId);
            cmd.Parameters.AddWithValue("@m", movieId);
            cmd.Parameters.AddWithValue("@r", rating);
            cmd.Parameters.AddWithValue("@rev", string.IsNullOrEmpty(review) ? (object)DBNull.Value : review);
            cmd.Parameters.AddWithValue("@t", DateTime.Now);
            return cmd.ExecuteNonQuery() > 0;
        }

        #endregion

        #region Favorites

        public bool IsFavorite(int userId, int movieId)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("SELECT 1 FROM favorites WHERE user_id=@u AND movie_id=@m", conn);
            cmd.Parameters.AddWithValue("@u", userId);
            cmd.Parameters.AddWithValue("@m", movieId);
            return cmd.ExecuteScalar() != null;
        }

        public bool ToggleFavorite(int userId, int movieId)
        {
            using var conn = GetConnection(); conn.Open();
            if (IsFavorite(userId, movieId))
            {
                using var del = new NpgsqlCommand("DELETE FROM favorites WHERE user_id=@u AND movie_id=@m", conn);
                del.Parameters.AddWithValue("@u", userId);
                del.Parameters.AddWithValue("@m", movieId);
                del.ExecuteNonQuery();
                return false;
            }
            using var ins = new NpgsqlCommand("INSERT INTO favorites (user_id, movie_id, added_at) VALUES (@u, @m, @t)", conn);
            ins.Parameters.AddWithValue("@u", userId);
            ins.Parameters.AddWithValue("@m", movieId);
            ins.Parameters.AddWithValue("@t", DateTime.Now);
            ins.ExecuteNonQuery();
            return true;
        }

        public List<Movie> GetUserFavorites(int userId)
        {
            var movies = new List<Movie>();
            using var conn = GetConnection(); conn.Open();
            const string sql = @"
                SELECT m.id, m.title, m.original_title, m.description, m.release_year,
                       m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                       m.director, m.actors AS cast_arr, m.country, m.created_at, m.views_count,
                       COALESCE(
                           (SELECT array_agg(g.name ORDER BY g.name)
                            FROM movie_genres mg
                            JOIN genres g ON g.id = mg.genre_id
                            WHERE mg.movie_id = m.id), ARRAY[]::text[]) AS genre_names
                FROM favorites f
                JOIN movies m ON f.movie_id = m.id
                WHERE f.user_id = @u
                ORDER BY f.added_at DESC";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@u", userId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) movies.Add(MapToMovie(r));
            return movies;
        }

        #endregion

        #region Comments

        public List<Comment> GetMovieComments(int movieId)
        {
            var comments = new List<Comment>();
            using var conn = GetConnection(); conn.Open();
            const string sql = @"
                SELECT c.id, c.user_id, c.movie_id, c.parent_id, c.content, c.likes_count,
                       c.created_at, c.updated_at, c.is_edited,
                       u.username, u.full_name, u.avatar_url
                FROM comments c
                JOIN users u ON c.user_id = u.id
                WHERE c.movie_id = @m AND c.parent_id IS NULL
                ORDER BY c.created_at DESC";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@m", movieId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) comments.Add(MapToComment(r));
            return comments;
        }

        public bool AddComment(int userId, int movieId, string content, int? parentId = null)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand(@"
                INSERT INTO comments (user_id, movie_id, parent_id, content, created_at, updated_at)
                VALUES (@u, @m, @p, @c, @t, @t)", conn);
            cmd.Parameters.AddWithValue("@u", userId);
            cmd.Parameters.AddWithValue("@m", movieId);
            cmd.Parameters.AddWithValue("@p", parentId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@c", content);
            cmd.Parameters.AddWithValue("@t", DateTime.Now);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool LikeComment(int commentId)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("UPDATE comments SET likes_count = likes_count + 1 WHERE id = @c", conn);
            cmd.Parameters.AddWithValue("@c", commentId);
            return cmd.ExecuteNonQuery() > 0;
        }

        #endregion

        #region Genres

        public List<Genre> GetAllGenres()
        {
            var genres = new List<Genre>();
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand("SELECT * FROM genres ORDER BY name", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                genres.Add(new Genre
                {
                    Id = r.GetInt32(r.GetOrdinal("id")),
                    Name = r.GetString(r.GetOrdinal("name")),
                    Description = r.IsDBNull(r.GetOrdinal("description")) ? "" : r.GetString(r.GetOrdinal("description"))
                });
            }
            return genres;
        }

        #endregion

        #region Watch History

        public void AddToWatchHistory(int userId, int movieId)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = new NpgsqlCommand(
                "INSERT INTO watch_history (user_id, movie_id, watched_at) VALUES (@u, @m, @t)", conn);
            cmd.Parameters.AddWithValue("@u", userId);
            cmd.Parameters.AddWithValue("@m", movieId);
            cmd.Parameters.AddWithValue("@t", DateTime.Now);
            cmd.ExecuteNonQuery();
        }

        #endregion

        #region Mapping

        private static User MapToUser(NpgsqlDataReader r)
        {
            return new User
            {
                Id = r.GetInt32(r.GetOrdinal("id")),
                Username = r.GetString(r.GetOrdinal("username")),
                Email = r.GetString(r.GetOrdinal("email")),
                PasswordHash = r.GetString(r.GetOrdinal("password_hash")),
                FullName = r.IsDBNull(r.GetOrdinal("full_name")) ? "" : r.GetString(r.GetOrdinal("full_name")),
                Role = r.GetString(r.GetOrdinal("role")),
                CreatedAt = r.GetDateTime(r.GetOrdinal("created_at")),
                LastLogin = r.IsDBNull(r.GetOrdinal("last_login")) ? null : r.GetDateTime(r.GetOrdinal("last_login")),
                IsActive = r.GetBoolean(r.GetOrdinal("is_active"))
            };
        }

        private static Movie MapToMovie(NpgsqlDataReader r)
        {
            var movie = new Movie
            {
                Id = r.GetInt32(r.GetOrdinal("id")),
                Title = r.GetString(r.GetOrdinal("title")),
                OriginalTitle = r.IsDBNull(r.GetOrdinal("original_title")) ? "" : r.GetString(r.GetOrdinal("original_title")),
                Description = r.IsDBNull(r.GetOrdinal("description")) ? "" : r.GetString(r.GetOrdinal("description")),
                ReleaseYear = r.IsDBNull(r.GetOrdinal("release_year")) ? null : r.GetInt32(r.GetOrdinal("release_year")),
                Duration = r.IsDBNull(r.GetOrdinal("duration")) ? null : r.GetInt32(r.GetOrdinal("duration")),
                Rating = r.GetDecimal(r.GetOrdinal("rating")),
                PosterUrl = r.IsDBNull(r.GetOrdinal("poster_url")) ? "" : r.GetString(r.GetOrdinal("poster_url")),
                BackgroundUrl = r.IsDBNull(r.GetOrdinal("background_url")) ? "" : r.GetString(r.GetOrdinal("background_url")),
                TrailerUrl = r.IsDBNull(r.GetOrdinal("trailer_url")) ? "" : r.GetString(r.GetOrdinal("trailer_url")),
                Director = r.IsDBNull(r.GetOrdinal("director")) ? "" : r.GetString(r.GetOrdinal("director")),
                Country = r.IsDBNull(r.GetOrdinal("country")) ? "" : r.GetString(r.GetOrdinal("country")),
                CreatedAt = r.GetDateTime(r.GetOrdinal("created_at")),
                ViewsCount = r.GetInt32(r.GetOrdinal("views_count")),
                Actors = ReadStringArray(r, "cast_arr")
            };

            var names = ReadStringArray(r, "genre_names");
            foreach (var name in names)
                movie.Genres.Add(new Genre { Name = name });

            return movie;
        }

        private static string[] ReadStringArray(NpgsqlDataReader r, string column)
        {
            try
            {
                var ord = r.GetOrdinal(column);
                if (r.IsDBNull(ord)) return Array.Empty<string>();
                return r.GetFieldValue<string[]>(ord) ?? Array.Empty<string>();
            }
            catch { return Array.Empty<string>(); }
        }

        private static Comment MapToComment(NpgsqlDataReader r)
        {
            return new Comment
            {
                Id = r.GetInt32(r.GetOrdinal("id")),
                UserId = r.GetInt32(r.GetOrdinal("user_id")),
                MovieId = r.GetInt32(r.GetOrdinal("movie_id")),
                ParentId = r.IsDBNull(r.GetOrdinal("parent_id")) ? null : r.GetInt32(r.GetOrdinal("parent_id")),
                Content = r.GetString(r.GetOrdinal("content")),
                LikesCount = r.GetInt32(r.GetOrdinal("likes_count")),
                CreatedAt = r.GetDateTime(r.GetOrdinal("created_at")),
                User = new User
                {
                    Username = r.GetString(r.GetOrdinal("username")),
                    FullName = r.IsDBNull(r.GetOrdinal("full_name")) ? "" : r.GetString(r.GetOrdinal("full_name"))
                }
            };
        }

        #endregion
    }
}