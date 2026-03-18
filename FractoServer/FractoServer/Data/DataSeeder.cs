using FractoServer.Data;

namespace FractoServer.Models
{
    public static class DataSeeder
    {
        public static void Seed(AppDbContext context)
        {
            // ── Users ────────────────────────────────────────────────
            if (!context.Users.Any(u => u.Username == "aakash"))
            {
                context.Users.Add(new User
                {
                    Username = "aakash",
                    Password = "aakashpw", // Using plain text to match existing login logic
                    Role = "Admin"
                });
                context.SaveChanges();
            }

            // Only seed the rest if Specializations is empty
            if (context.Specializations.Any()) return;

            // ── Specializations ───────────────────────────────────────
            var cardiology    = new Specialization { SpecializationName = "Cardiology" };
            var neurology     = new Specialization { SpecializationName = "Neurology" };
            var pediatrics    = new Specialization { SpecializationName = "Pediatrics" };
            var orthopedics   = new Specialization { SpecializationName = "Orthopedics" };
            var dermatology   = new Specialization { SpecializationName = "Dermatology" };
            var gynecology    = new Specialization { SpecializationName = "Gynecology" };
            var oncology      = new Specialization { SpecializationName = "Oncology" };
            var psychiatry    = new Specialization { SpecializationName = "Psychiatry" };
            var ophthalmology = new Specialization { SpecializationName = "Ophthalmology" };

            context.Specializations.AddRange(
                cardiology, neurology, pediatrics,
                orthopedics, dermatology, gynecology,
                oncology, psychiatry, ophthalmology
            );
            context.SaveChanges();

            // ── Doctors (18 doctors, Indian cities & names) ─────────────────
            context.Doctors.AddRange(

                // Cardiology
            new Doctor { Name = "Arjun Mehta",      City = "Mumbai",      Rating = 4.8, SpecializationId = cardiology.SpecializationId },
            new Doctor { Name = "Priya Sharma",     City = "Delhi",       Rating = 4.6, SpecializationId = cardiology.SpecializationId },

                // Neurology
            new Doctor { Name = "Rajesh Kumar",     City = "Bengaluru",   Rating = 4.9, SpecializationId = neurology.SpecializationId },
            new Doctor { Name = "Sunita Rao",       City = "Hyderabad",   Rating = 4.4, SpecializationId = neurology.SpecializationId },

                // Pediatrics
            new Doctor { Name = "Vikram Nair",      City = "Chennai",     Rating = 4.7, SpecializationId = pediatrics.SpecializationId },
            new Doctor { Name = "Ananya Gupta",     City = "Pune",        Rating = 4.5, SpecializationId = pediatrics.SpecializationId },
            new Doctor { Name = "Suresh Pillai",    City = "Kochi",       Rating = 3.9, SpecializationId = pediatrics.SpecializationId },

                // Orthopedics
            new Doctor { Name = "Deepak Joshi",     City = "Jaipur",      Rating = 4.6, SpecializationId = orthopedics.SpecializationId },
            new Doctor { Name = "Kavita Patel",     City = "Ahmedabad",   Rating = 4.3, SpecializationId = orthopedics.SpecializationId },

                // Dermatology
            new Doctor { Name = "Meera Iyer",       City = "Bengaluru",   Rating = 4.8, SpecializationId = dermatology.SpecializationId },
            new Doctor { Name = "Aditya Bose",      City = "Kolkata",     Rating = 4.2, SpecializationId = dermatology.SpecializationId },

                // Gynecology
            new Doctor { Name = "Nisha Verma",      City = "Lucknow",     Rating = 4.9, SpecializationId = gynecology.SpecializationId },
            new Doctor { Name = "Pooja Malhotra",   City = "Chandigarh",  Rating = 4.7, SpecializationId = gynecology.SpecializationId },

                // Oncology
            new Doctor { Name = "Sandeep Khanna",   City = "Delhi",       Rating = 4.8, SpecializationId = oncology.SpecializationId },
            new Doctor { Name = "Rekha Srinivasan", City = "Chennai",     Rating = 4.6, SpecializationId = oncology.SpecializationId },

                // Psychiatry
            new Doctor { Name = "Rahul Desai",      City = "Mumbai",      Rating = 4.5, SpecializationId = psychiatry.SpecializationId },

                // Ophthalmology
            new Doctor { Name = "Divya Reddy",      City = "Hyderabad",   Rating = 4.7, SpecializationId = ophthalmology.SpecializationId },
            new Doctor { Name = "Kiran Tiwari",     City = "Varanasi",    Rating = 4.3, SpecializationId = ophthalmology.SpecializationId }
            );

            context.SaveChanges();
        }
    }
}
