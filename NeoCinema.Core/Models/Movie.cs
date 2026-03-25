using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using NeoCinema.Core.Enums; 

namespace NeoCinema.Core.Models
{
    public class Movie
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(200)]
        [Display(Name = "Tiêu đề phim")]
        public string Title { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Đạo diễn")]
        public string? Director { get; set; }

        [StringLength(300)]
        [Display(Name = "Diễn viên")]
        public string? Cast { get; set; }

        [Display(Name = "Thời lượng (phút)")]
        public int DurationMinutes { get; set; }
        [Display(Name = "Ngày phát hành")]
        public DateTime ReleaseDate { get; set; }

        [StringLength(50)]
        [Display(Name = "Thể loại")]
        public string? Genre { get; set; }

        [Url]
        [Display(Name = "URL banner")]
        public string? BannerUrl { get; set; }

        [Url]
        [Display(Name = "URL poster")]
        public string? PosterUrl { get; set; }

        [Url]
        [Display(Name = "URL trailer")]
        public string? TrailerUrl { get; set; } 

        [StringLength(50)]
        [Display(Name = "Ngôn ngữ")]
        public string? Language { get; set; }

        [Range(0, 21)]
        [Display(Name = "Giới hạn tuổi")]
        public int? Age { get; set; } 

        [StringLength(1000)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Trạng thái phim")]
        public MovieStatus Status { get; set; } = MovieStatus.Upcoming;

        // Quan hệ: 1 phim có nhiều suất chiếu
        public ICollection<Showtime> Showtimes { get; set; } = new List<Showtime>();
    }
}
