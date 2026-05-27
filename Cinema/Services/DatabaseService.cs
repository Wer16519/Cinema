using System;
using System.Collections.Generic;
using System.Data;
using Npgsql;
using Cinema.Models;
using System.Linq;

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
            try
            {
                using var conn = GetConnection();
                conn.Open();
                return true;
            }
            catch
            {
                return false;
            }
        }

        #region Auth Methods

        public User? GetUserByUsername(string username)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = "SELECT * FROM users WHERE username = @username AND is_active = true";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@username", username);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return MapToUser(reader);

            return null;
        }

        public User? GetUserByEmail(string email)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = "SELECT * FROM users WHERE email = @email AND is_active = true";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@email", email);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return MapToUser(reader);

            return null;
        }

        public bool CreateUser(string username, string email, string passwordHash, string fullName)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = @"
                INSERT INTO users (username, email, password_hash, full_name, created_at, updated_at, last_login)
                VALUES (@username, @email, @passwordHash, @fullName, @createdAt, @updatedAt, @lastLogin)";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@username", username);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@passwordHash", passwordHash);
            cmd.Parameters.AddWithValue("@fullName", string.IsNullOrEmpty(fullName) ? DBNull.Value : fullName);
            cmd.Parameters.AddWithValue("@createdAt", DateTime.Now);
            cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now);
            cmd.Parameters.AddWithValue("@lastLogin", DateTime.Now);

            return cmd.ExecuteNonQuery() > 0;
        }

        public void UpdateLastLogin(int userId)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = "UPDATE users SET last_login = @lastLogin WHERE id = @userId";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@lastLogin", DateTime.Now);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.ExecuteNonQuery();
        }

        #endregion

        #region Movie Methods

        public List<Movie> GetAllMovies(int limit = 100)
        {
            var movies = new List<Movie>();

            using var conn = GetConnection();
            conn.Open();

            // Убрали cast, оставили только существующие поля
            const string sql = @"
                SELECT m.id, m.title, m.original_title, m.description, m.release_year, 
                       m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                       m.director, m.country, m.created_at, m.views_count
                FROM movies m
                ORDER BY m.rating DESC
                LIMIT @limit";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@limit", limit);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var movie = MapToMovie(reader);

                // Загружаем жанры отдельно
                try
                {
                    using var conn2 = GetConnection();
                    conn2.Open();
                    const string genreSql = @"
                        SELECT g.id, g.name 
                        FROM genres g
                        JOIN movie_genres mg ON g.id = mg.genre_id
                        WHERE mg.movie_id = @movieId";
                    using var genreCmd = new NpgsqlCommand(genreSql, conn2);
                    genreCmd.Parameters.AddWithValue("@movieId", movie.Id);
                    using var genreReader = genreCmd.ExecuteReader();
                    while (genreReader.Read())
                    {
                        movie.Genres.Add(new Genre
                        {
                            Id = genreReader.GetInt32(genreReader.GetOrdinal("id")),
                            Name = genreReader.GetString(genreReader.GetOrdinal("name"))
                        });
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Genre error: {ex.Message}");
                }

                movies.Add(movie);
            }

            return movies;
        }

        public List<Movie> GetMoviesByGenre(string genreName, int limit = 20)
        {
            var movies = new List<Movie>();

            using var conn = GetConnection();
            conn.Open();

            const string sql = @"
                SELECT m.id, m.title, m.original_title, m.description, m.release_year, 
                       m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                       m.director, m.country, m.created_at, m.views_count
                FROM movies m
                JOIN movie_genres mg ON m.id = mg.movie_id
                JOIN genres g ON mg.genre_id = g.id
                WHERE g.name = @genreName
                ORDER BY m.rating DESC
                LIMIT @limit";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@genreName", genreName);
            cmd.Parameters.AddWithValue("@limit", limit);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var movie = MapToMovie(reader);
                movie.Genres.Add(new Genre { Name = genreName });
                movies.Add(movie);
            }

            return movies;
        }

        public Movie? GetMovieById(int id)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = @"
                SELECT m.id, m.title, m.original_title, m.description, m.release_year, 
                       m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                       m.director, m.country, m.created_at, m.views_count
                FROM movies m
                WHERE m.id = @id";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var movie = MapToMovie(reader);

                // Загружаем жанры
                try
                {
                    using var conn2 = GetConnection();
                    conn2.Open();
                    const string genreSql = @"
                        SELECT g.id, g.name 
                        FROM genres g
                        JOIN movie_genres mg ON g.id = mg.genre_id
                        WHERE mg.movie_id = @movieId";
                    using var genreCmd = new NpgsqlCommand(genreSql, conn2);
                    genreCmd.Parameters.AddWithValue("@movieId", movie.Id);
                    using var genreReader = genreCmd.ExecuteReader();
                    while (genreReader.Read())
                    {
                        movie.Genres.Add(new Genre
                        {
                            Id = genreReader.GetInt32(genreReader.GetOrdinal("id")),
                            Name = genreReader.GetString(genreReader.GetOrdinal("name"))
                        });
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Genre error: {ex.Message}");
                }

                return movie;
            }

            return null;
        }

        public List<Movie> GetTopMovies(int limit = 10)
        {
            return GetAllMovies(limit);
        }

        #endregion

        #region Rating Methods

        public int? GetUserRating(int userId, int movieId)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = "SELECT rating_value FROM ratings WHERE user_id = @userId AND movie_id = @movieId";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@movieId", movieId);

            var result = cmd.ExecuteScalar();
            return result != null ? Convert.ToInt32(result) : null;
        }

        public bool RateMovie(int userId, int movieId, int rating, string? review = null)
        {
            using var conn = GetConnection();
            conn.Open();

            const string checkSql = "SELECT id FROM ratings WHERE user_id = @userId AND movie_id = @movieId";
            using var checkCmd = new NpgsqlCommand(checkSql, conn);
            checkCmd.Parameters.AddWithValue("@userId", userId);
            checkCmd.Parameters.AddWithValue("@movieId", movieId);

            var exists = checkCmd.ExecuteScalar() != null;

            string sql;
            if (exists)
            {
                sql = @"UPDATE ratings SET rating_value = @rating, review = @review, updated_at = @updatedAt
                        WHERE user_id = @userId AND movie_id = @movieId";
            }
            else
            {
                sql = @"INSERT INTO ratings (user_id, movie_id, rating_value, review, created_at, updated_at)
                        VALUES (@userId, @movieId, @rating, @review, @createdAt, @updatedAt)";
            }

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@movieId", movieId);
            cmd.Parameters.AddWithValue("@rating", rating);
            cmd.Parameters.AddWithValue("@review", string.IsNullOrEmpty(review) ? DBNull.Value : review);
            cmd.Parameters.AddWithValue("@createdAt", DateTime.Now);
            cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now);

            return cmd.ExecuteNonQuery() > 0;
        }

        #endregion

        #region Favorites Methods

        public bool IsFavorite(int userId, int movieId)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = "SELECT 1 FROM favorites WHERE user_id = @userId AND movie_id = @movieId";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@movieId", movieId);

            return cmd.ExecuteScalar() != null;
        }

        public bool ToggleFavorite(int userId, int movieId)
        {
            using var conn = GetConnection();
            conn.Open();

            if (IsFavorite(userId, movieId))
            {
                const string sql = "DELETE FROM favorites WHERE user_id = @userId AND movie_id = @movieId";
                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@movieId", movieId);
                cmd.ExecuteNonQuery();
                return false;
            }
            else
            {
                const string sql = "INSERT INTO favorites (user_id, movie_id, added_at) VALUES (@userId, @movieId, @addedAt)";
                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@movieId", movieId);
                cmd.Parameters.AddWithValue("@addedAt", DateTime.Now);
                cmd.ExecuteNonQuery();
                return true;
            }
        }

        public List<Movie> GetUserFavorites(int userId)
        {
            var movies = new List<Movie>();

            using var conn = GetConnection();
            conn.Open();

            const string sql = @"
                SELECT m.id, m.title, m.original_title, m.description, m.release_year, 
                       m.duration, m.rating, m.poster_url, m.background_url, m.trailer_url,
                       m.director, m.country, m.created_at, m.views_count
                FROM favorites f
                JOIN movies m ON f.movie_id = m.id
                WHERE f.user_id = @userId
                ORDER BY f.added_at DESC";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var movie = MapToMovie(reader);
                movies.Add(movie);
            }

            return movies;
        }

        #endregion

        #region Comments Methods

        public List<Comment> GetMovieComments(int movieId)
        {
            var comments = new List<Comment>();

            using var conn = GetConnection();
            conn.Open();

            const string sql = @"
                SELECT c.id, c.user_id, c.movie_id, c.parent_id, c.content, c.likes_count, 
                       c.created_at, c.updated_at, c.is_edited,
                       u.username, u.full_name, u.avatar_url
                FROM comments c
                JOIN users u ON c.user_id = u.id
                WHERE c.movie_id = @movieId AND c.parent_id IS NULL
                ORDER BY c.created_at DESC";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@movieId", movieId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                comments.Add(MapToComment(reader));
            }

            return comments;
        }

        public bool AddComment(int userId, int movieId, string content, int? parentId = null)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = @"
                INSERT INTO comments (user_id, movie_id, parent_id, content, created_at, updated_at)
                VALUES (@userId, @movieId, @parentId, @content, @createdAt, @updatedAt)";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@movieId", movieId);
            cmd.Parameters.AddWithValue("@parentId", parentId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@content", content);
            cmd.Parameters.AddWithValue("@createdAt", DateTime.Now);
            cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool LikeComment(int commentId)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = "UPDATE comments SET likes_count = likes_count + 1 WHERE id = @commentId";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@commentId", commentId);

            return cmd.ExecuteNonQuery() > 0;
        }

        #endregion

        #region Genre Methods

        public List<Genre> GetAllGenres()
        {
            var genres = new List<Genre>();

            using var conn = GetConnection();
            conn.Open();

            const string sql = "SELECT * FROM genres ORDER BY name";
            using var cmd = new NpgsqlCommand(sql, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                genres.Add(new Genre
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    Name = reader.GetString(reader.GetOrdinal("name")),
                    Description = reader.IsDBNull(reader.GetOrdinal("description")) ? "" : reader.GetString(reader.GetOrdinal("description"))
                });
            }

            return genres;
        }

        #endregion

        #region Watch History

        public void AddToWatchHistory(int userId, int movieId)
        {
            using var conn = GetConnection();
            conn.Open();

            const string sql = @"INSERT INTO watch_history (user_id, movie_id, watched_at)
                                 VALUES (@userId, @movieId, @watchedAt)";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@movieId", movieId);
            cmd.Parameters.AddWithValue("@watchedAt", DateTime.Now);
            cmd.ExecuteNonQuery();
        }

        #endregion

        #region Mapping Methods

        private static User MapToUser(NpgsqlDataReader reader)
        {
            return new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Username = reader.GetString(reader.GetOrdinal("username")),
                Email = reader.GetString(reader.GetOrdinal("email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
                FullName = reader.IsDBNull(reader.GetOrdinal("full_name")) ? "" : reader.GetString(reader.GetOrdinal("full_name")),
                Role = reader.GetString(reader.GetOrdinal("role")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                LastLogin = reader.IsDBNull(reader.GetOrdinal("last_login")) ? null : reader.GetDateTime(reader.GetOrdinal("last_login")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("is_active"))
            };
        }

        private static Movie MapToMovie(NpgsqlDataReader reader)
        {
            var movie = new Movie
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Title = reader.GetString(reader.GetOrdinal("title")),
                OriginalTitle = reader.IsDBNull(reader.GetOrdinal("original_title")) ? "" : reader.GetString(reader.GetOrdinal("original_title")),
                Description = reader.IsDBNull(reader.GetOrdinal("description")) ? "" : reader.GetString(reader.GetOrdinal("description")),
                ReleaseYear = reader.IsDBNull(reader.GetOrdinal("release_year")) ? null : reader.GetInt32(reader.GetOrdinal("release_year")),
                Duration = reader.IsDBNull(reader.GetOrdinal("duration")) ? null : reader.GetInt32(reader.GetOrdinal("duration")),
                Rating = reader.GetDecimal(reader.GetOrdinal("rating")),
                PosterUrl = reader.IsDBNull(reader.GetOrdinal("poster_url")) ? "" : reader.GetString(reader.GetOrdinal("poster_url")),
                BackgroundUrl = reader.IsDBNull(reader.GetOrdinal("background_url")) ? "" : reader.GetString(reader.GetOrdinal("background_url")),
                TrailerUrl = reader.IsDBNull(reader.GetOrdinal("trailer_url")) ? "" : reader.GetString(reader.GetOrdinal("trailer_url")),
                Director = reader.IsDBNull(reader.GetOrdinal("director")) ? "" : reader.GetString(reader.GetOrdinal("director")),
                Country = reader.IsDBNull(reader.GetOrdinal("country")) ? "" : reader.GetString(reader.GetOrdinal("country")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                ViewsCount = reader.GetInt32(reader.GetOrdinal("views_count")),
                // Actors пока пустые, можно добавить позже через отдельный запрос
                Actors = Array.Empty<string>()
            };

            return movie;
        }

        private static Comment MapToComment(NpgsqlDataReader reader)
        {
            var comment = new Comment
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                MovieId = reader.GetInt32(reader.GetOrdinal("movie_id")),
                ParentId = reader.IsDBNull(reader.GetOrdinal("parent_id")) ? null : reader.GetInt32(reader.GetOrdinal("parent_id")),
                Content = reader.GetString(reader.GetOrdinal("content")),
                LikesCount = reader.GetInt32(reader.GetOrdinal("likes_count")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                User = new User
                {
                    Username = reader.GetString(reader.GetOrdinal("username")),
                    FullName = reader.IsDBNull(reader.GetOrdinal("full_name")) ? "" : reader.GetString(reader.GetOrdinal("full_name"))
                }
            };

            return comment;
        }

        #endregion
    }
}