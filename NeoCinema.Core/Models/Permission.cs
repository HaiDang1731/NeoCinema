using System.ComponentModel.DataAnnotations;

namespace NeoCinema.Core.Models
{
    public class Permission
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tên quyền")]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Controller")]
        public string Controller { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Action")]
        public string Action { get; set; } = string.Empty;

        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }
}
