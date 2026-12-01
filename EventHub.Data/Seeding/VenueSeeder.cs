
using EventHub.Data.Models;

namespace EventHub.Data.Seeding
{
    public static class VenueSeeder
    {
        public static Venue[] GenerateVenues()
        {
            return new Venue[]
            {
                new Venue
                {
                    Id = 1,
                    Name = "Sofia Event Center",
                    Address = "10 Example Boulevard",
                    City = "Sofia"
                },
                new Venue
                {
                    Id = 2,
                    Name = "Plovdiv Cultural Hall",
                    Address = "25 Example Street",
                    City = "Plovdiv"
                },
                new Venue
                {
                    Id = 3,
                    Name = "Varna Conference Center",
                    Address = "15 Example Boulevard",
                    City = "Varna"
                },
                new Venue
                {
                    Id = 4,
                    Name = "Burgas Music Hall",
                    Address = "8 Example Street",
                    City = "Burgas"
                },
                new Venue
                {
                    Id = 5,
                    Name = "Stara Zagora Youth Center",
                    Address = "12 Example Street",
                    City = "Stara Zagora"
                }
            };
        }
    }
}
