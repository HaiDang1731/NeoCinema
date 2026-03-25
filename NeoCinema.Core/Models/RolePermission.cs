using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class RolePermission
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Role ID")]
        public int RoleId { get; set; }

        [Required]
        [Display(Name = "Permission ID")]
        public int PermissionId { get; set; }

        [Display(Name = "Ngày gán")]
        public DateTime AssignedAt { get; set; } = DateTime.Now;

        [Display(Name = "Người gán")]
        public int? AssignedBy { get; set; }

        // Navigation properties
        public virtual Role Role { get; set; } = null!;
        public virtual Permission Permission { get; set; } = null!;
    }
}
