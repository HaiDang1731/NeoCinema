using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class UserRole
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "User ID")]
        public int UserId { get; set; }

        [Required]
        [Display(Name = "Role ID")]
        public int RoleId { get; set; }

        [Display(Name = "Ngày gán")]
        public DateTime AssignedAt { get; set; } = DateTime.Now;

        [Display(Name = "Người gán")]
        public int? AssignedBy { get; set; }

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Role Role { get; set; } = null!;
    }
}
