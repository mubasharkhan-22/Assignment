using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Assignment.Models
{
    public class Dealer
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public string? LicenseNumber { get; set; }
        
        public string? Address { get; set; }

        [Required]
        public string AdminUserId { get; set; }

        [ForeignKey("AdminUserId")]
        public virtual ApplicationUser AdminUser { get; set; }

        public virtual ICollection<ApplicationUser> Employees { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
}
