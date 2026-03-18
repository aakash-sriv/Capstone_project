using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FractoServer.Models
{
    public class Appointment
    {
        [Key]
        public int AppointmentId { get; set; }

        public int UserId { get; set; }

        public int DoctorId { get; set; }

        public DateTime AppointmentDate { get; set; }

        public string Status { get; set; }

        [ForeignKey("UserId")]
        public User User { get; set; }

        [ForeignKey("DoctorId")]
        public Doctor Doctor { get; set; }
    }
}