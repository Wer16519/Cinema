using System;

namespace Cinema.Models
{
    public class Comment
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int MovieId { get; set; }
        public int? ParentId { get; set; }
        public string Content { get; set; } = "";
        public int LikesCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public User? User { get; set; }
        public string TimeAgo
        {
            get
            {
                var diff = DateTime.Now - CreatedAt;
                if (diff.TotalMinutes < 1) return "только что";
                if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} мин назад";
                if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} ч назад";
                if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} д назад";
                return CreatedAt.ToString("dd.MM.yyyy");
            }
        }
    }
}