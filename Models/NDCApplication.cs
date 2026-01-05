using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Assignment.Models.Enums;
using Microsoft.AspNetCore.Http;

namespace Assignment.Models
{
    public class NDCApplication
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        public string? DealerId { get; set; }
        [ForeignKey("DealerId")]
        public virtual ApplicationUser? Dealer { get; set; }

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? SubmissionDate { get; set; }
        public DateTime? LastUpdated { get; set; }

        public string? AssignedToUserId { get; set; }
        public string? ProcessedBy { get; set; }
        public string? UpdatedBy { get; set; }

        public string? ApplicantName { get; set; }
        public string? ApplicantRelation { get; set; } 

        [RegularExpression(@"^[0-9]{5}-[0-9]{7}-[0-9]{1}$", ErrorMessage = "CNIC must be in format 00000-0000000-0")]
        public string? ApplicantCNIC { get; set; }
        public string? ApplicantAddress { get; set; }
        public string? ApplicantMobile { get; set; }

        public string? TransfereeName { get; set; } 
        public string? TransfereeRelation { get; set; }

        [RegularExpression(@"^[0-9]{5}-[0-9]{7}-[0-9]{1}$", ErrorMessage = "CNIC must be in format 00000-0000000-0")]
        public string? TransfereeCNIC { get; set; }

        public string? FileType { get; set; } 
        public string? FileNumber { get; set; }
        public string? PlotSize { get; set; }
        public string? Phase { get; set; }
        public string? LocationPlotNumber { get; set; } 
        public string? MembershipNumber { get; set; }

        public DateTime? AppliedDate { get; set; }
        public DateTime? LaunchingDate { get; set; }

        public string? ApplicationToSecretaryContent { get; set; } 

        public virtual ICollection<NDCDocument> Documents { get; set; }

        public bool IsRecordCleared { get; set; } = false;
        public bool IsLegalCleared { get; set; } = false;
        public bool IsLandCleared { get; set; } = false;
        public bool IsPlansCleared { get; set; } = false;
        public bool IsBCCleared { get; set; } = false;
        public bool IsFinanceCleared { get; set; } = false;
        
        public bool HasCompletionCertificate { get; set; } = false;
        public string? RejectionReason { get; set; } 

        public bool IsChallanPaid { get; set; } = false;
        public string? ChallanFilePath { get; set; }

        [NotMapped]
        public IFormFile? PhotographUpload { get; set; }
        [NotMapped]
        public IFormFile? Photograph2Upload { get; set; }
        [NotMapped]
        public IFormFile? CNICUpload { get; set; }
        [NotMapped]
        public IFormFile? ApplicationToSecretaryUpload { get; set; }
    }
}
