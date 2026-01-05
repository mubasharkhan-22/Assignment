using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Assignment.Models
{
    public class NDCDocument
    {
        [Key]
        public int Id { get; set; }

        public string? UploadedById { get; set; }
        [ForeignKey("UploadedById")]
        public virtual ApplicationUser? UploadedBy { get; set; }

        public int NDCApplicationId { get; set; }
        
        [ForeignKey("NDCApplicationId")]
        public virtual NDCApplication NDCApplication { get; set; }

        [Required]
        public string DocumentName { get; set; } 

        [Required]
        public string FilePath { get; set; } 

        public string ContentType { get; set; } 
        public DateTime UploadDate { get; set; } = DateTime.Now;
    }
}
