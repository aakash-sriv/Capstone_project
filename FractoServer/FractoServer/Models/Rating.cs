using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FractoServer.Models
{
    public class Rating
    {
        [Key]
        public int RatingId { get; set; }

        public int DoctorId { get; set; }

        public int UserId { get; set; }

        public int Score { get; set; } 

        public string? Comment { get; set; }

        [ForeignKey("DoctorId")]
        public Doctor? Doctor { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}