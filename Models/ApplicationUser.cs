using Microsoft.AspNetCore.Identity;

namespace Assignment.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }
        public int? Portal_Id { get; set; }
        public string? CNIC { get; set; }
        public DateTime? ApprovalDate { get; set; }
        public string? ApprovedBy { get; set; }

        public int? BranchId { get; set; }
        public virtual Branch? Branch { get; set; }

        public int? UserType { get; set; } 
        public int? DealerId { get; set; }
        public virtual Dealer? Dealer { get; set; }

        public bool? IsActive { get; set; } = true;
    }
}
