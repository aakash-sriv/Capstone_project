namespace FractoServer.DTOs
{
    public class DoctorDto
    {
        public int DoctorId { get; set; }

        public string Name { get; set; }

        public string City { get; set; }

        public double Rating { get; set; }

        public string? ImageUrl { get; set; }

        public string Specialization { get; set; }
    }
}