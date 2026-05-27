using System;
using System.Collections.Generic;

namespace Cinema.Models
{
    public class Movie
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string OriginalTitle { get; set; } = "";
        public string Description { get; set; } = "";
        public int? ReleaseYear { get; set; }
        public int? Duration { get; set; }
        public decimal Rating { get; set; }
        public string PosterUrl { get; set; } = "";
        public string BackgroundUrl { get; set; } = "";
        public string TrailerUrl { get; set; } = "";
        public string Director { get; set; } = "";
        public string[] Actors { get; set; } = Array.Empty<string>();
        public string Country { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public int ViewsCount { get; set; }
        public List<Genre> Genres { get; set; } = new List<Genre>();
        public int? UserRating { get; set; }
        public bool IsFavorite { get; set; }

        public string YearFormatted => ReleaseYear?.ToString() ?? "N/A";
        public string DurationFormatted => Duration.HasValue ? $"{Duration} мин" : "N/A";
        public string RatingFormatted => Rating.ToString("0.0");
    }
}