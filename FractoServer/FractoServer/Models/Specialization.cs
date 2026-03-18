using FractoServer.Models;
using System.ComponentModel.DataAnnotations;

public class Specialization
{
    [Key]
    public int SpecializationId { get; set; }

    public string SpecializationName { get; set; }

    public ICollection<Doctor>? Doctors { get; set; }
}