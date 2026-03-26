using FractoServer.Data;

namespace FractoServer.Models
{
    public static class DataSeeder
    {
        private static readonly string[] SeedRaterUsernames =
            ["__fracto_seed_r1", "__fracto_seed_r2", "__fracto_seed_r3"];

        /// <summary>
        /// Three integer scores in [1,5] whose average approximates the seeded doctor rating.
        /// </summary>
        private static int[] ScoresForTargetAverage(double t)
        {
            t = Math.Clamp(t, 1.0, 5.0);
            var lo = (int)Math.Floor(t);
            var hi = (int)Math.Ceiling(t);
            if (lo == hi)
                return [lo, lo, lo];

            var f = t - lo;
            var hiCount = (int)Math.Round(3 * f);
            hiCount = Math.Clamp(hiCount, 0, 3);
            var loCount = 3 - hiCount;
            var list = new List<int>();
            for (var i = 0; i < loCount; i++) list.Add(lo);
            for (var i = 0; i < hiCount; i++) list.Add(hi);
            return list.ToArray();
        }

        private static void EnsureSeedRaterUsers(AppDbContext context)
        {
            foreach (var name in SeedRaterUsernames)
            {
                if (!context.Users.Any(u => u.Username == name))
                {
                    context.Users.Add(new User
                    {
                        Username = name,
                        Password = "n/a",
                        Role = "User"
                    });
                }
            }

            context.SaveChanges();
        }

        /// <summary>
        /// Adds baseline Rating rows for each doctor that has none, so live averages include seed data.
        /// </summary>
        private static void EnsureSyntheticDoctorRatings(AppDbContext context)
        {
            if (!context.Doctors.Any())
                return;

            EnsureSeedRaterUsers(context);

            var raterIds = context.Users
                .Where(u => SeedRaterUsernames.Contains(u.Username))
                .OrderBy(u => u.Username)
                .Select(u => u.UserId)
                .ToList();

            if (raterIds.Count < 3)
                return;

            foreach (var doc in context.Doctors.ToList())
            {
                if (context.Ratings.Any(r => r.DoctorId == doc.DoctorId))
                    continue;

                var scores = ScoresForTargetAverage(doc.Rating);
                context.Ratings.AddRange(
                    new Rating
                    {
                        DoctorId = doc.DoctorId,
                        UserId = raterIds[0],
                        Score = scores[0],
                        Comment = null,
                    },
                    new Rating
                    {
                        DoctorId = doc.DoctorId,
                        UserId = raterIds[1],
                        Score = scores[1],
                        Comment = null,
                    },
                    new Rating
                    {
                        DoctorId = doc.DoctorId,
                        UserId = raterIds[2],
                        Score = scores[2],
                        Comment = null,
                    });
            }

            context.SaveChanges();

            foreach (var doc in context.Doctors.ToList())
            {
                var ratings = context.Ratings.Where(r => r.DoctorId == doc.DoctorId).ToList();
                if (ratings.Count == 0)
                    continue;
                doc.Rating = ratings.Average(r => r.Score);
            }

            context.SaveChanges();
        }

        public static void Seed(AppDbContext context)
        {
            if (!context.Users.Any(u => u.Username == "aakash"))
            {
                context.Users.Add(new User
                {
                    Username = "aakash",
                    Password = "aakashpw",
                    Role = "Admin"
                });
                context.SaveChanges();
            }

            if (!context.Specializations.Any())
            {
                var cardiology = new Specialization { SpecializationName = "Cardiology" };
                var neurology = new Specialization { SpecializationName = "Neurology" };
                var pediatrics = new Specialization { SpecializationName = "Pediatrics" };
                var orthopedics = new Specialization { SpecializationName = "Orthopedics" };
                var dermatology = new Specialization { SpecializationName = "Dermatology" };
                var gynecology = new Specialization { SpecializationName = "Gynecology" };
                var oncology = new Specialization { SpecializationName = "Oncology" };
                var psychiatry = new Specialization { SpecializationName = "Psychiatry" };
                var ophthalmology = new Specialization { SpecializationName = "Ophthalmology" };

                context.Specializations.AddRange(
                    cardiology, neurology, pediatrics,
                    orthopedics, dermatology, gynecology,
                    oncology, psychiatry, ophthalmology
                );
                context.SaveChanges();

                context.Doctors.AddRange(
                    new Doctor { Name = "Arjun Mehta", City = "Mumbai", Rating = 4.8, SpecializationId = cardiology.SpecializationId },
                    new Doctor { Name = "Priya Sharma", City = "Delhi", Rating = 4.6, SpecializationId = cardiology.SpecializationId },
                    new Doctor { Name = "Rajesh Kumar", City = "Bengaluru", Rating = 4.9, SpecializationId = neurology.SpecializationId },
                    new Doctor { Name = "Sunita Rao", City = "Hyderabad", Rating = 4.4, SpecializationId = neurology.SpecializationId },
                    new Doctor { Name = "Vikram Nair", City = "Chennai", Rating = 4.7, SpecializationId = pediatrics.SpecializationId },
                    new Doctor { Name = "Ananya Gupta", City = "Pune", Rating = 4.5, SpecializationId = pediatrics.SpecializationId },
                    new Doctor { Name = "Suresh Pillai", City = "Kochi", Rating = 3.9, SpecializationId = pediatrics.SpecializationId },
                    new Doctor { Name = "Deepak Joshi", City = "Jaipur", Rating = 4.6, SpecializationId = orthopedics.SpecializationId },
                    new Doctor { Name = "Kavita Patel", City = "Ahmedabad", Rating = 4.3, SpecializationId = orthopedics.SpecializationId },
                    new Doctor { Name = "Meera Iyer", City = "Bengaluru", Rating = 4.8, SpecializationId = dermatology.SpecializationId },
                    new Doctor { Name = "Aditya Bose", City = "Kolkata", Rating = 4.2, SpecializationId = dermatology.SpecializationId },
                    new Doctor { Name = "Nisha Verma", City = "Lucknow", Rating = 4.9, SpecializationId = gynecology.SpecializationId },
                    new Doctor { Name = "Pooja Malhotra", City = "Chandigarh", Rating = 4.7, SpecializationId = gynecology.SpecializationId },
                    new Doctor { Name = "Sandeep Khanna", City = "Delhi", Rating = 4.8, SpecializationId = oncology.SpecializationId },
                    new Doctor { Name = "Rekha Srinivasan", City = "Chennai", Rating = 4.6, SpecializationId = oncology.SpecializationId },
                    new Doctor { Name = "Rahul Desai", City = "Mumbai", Rating = 4.5, SpecializationId = psychiatry.SpecializationId },
                    new Doctor { Name = "Divya Reddy", City = "Hyderabad", Rating = 4.7, SpecializationId = ophthalmology.SpecializationId },
                    new Doctor { Name = "Kiran Tiwari", City = "Varanasi", Rating = 4.3, SpecializationId = ophthalmology.SpecializationId }
                );

                context.SaveChanges();
            }

            EnsureSyntheticDoctorRatings(context);
        }
    }
}
