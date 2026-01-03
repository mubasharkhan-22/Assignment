using Microsoft.AspNetCore.Identity;

namespace Assignment.Models
{
    public class ApplicationUser : IdentityUser
    {
        public int? Portal_Id { get; set; }
        public string? CNIC { get; set; }
        public DateTime? ApprovalDate { get; set; }
        public string? ApprovedBy { get; set; }
    }
}
