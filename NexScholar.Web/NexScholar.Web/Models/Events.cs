using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexScholar.Web.Models
{
    public class Event
    {
        [Key]
        public int EventID { get; set; }

        [Required]
        public int OrganiserID { get; set; }

        public int? TrainerID { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EventDate { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [StringLength(250)]
        public string? Venue { get; set; }

        [StringLength(500)]
        [Url]
        public string? MeetingLink { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 99999.99)]
        public decimal Fee { get; set; } = 0;

        [Required]
        [StringLength(10)]
        public string Currency { get; set; } = "MYR";

        [Required]
        [Range(1, 10000)]
        public int Capacity { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime RegistrationDeadline { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Draft"; // Draft, Published, Closed, Cancelled

        // Navigation properties
        [ForeignKey("OrganiserID")]
        public User? Organiser { get; set; }

        [ForeignKey("TrainerID")]
        public User? Trainer { get; set; }
    }
}