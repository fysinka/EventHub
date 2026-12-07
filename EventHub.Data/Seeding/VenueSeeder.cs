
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
                    Name = "Център за събития – София",
                    Address = "бул. Примерен 10",
                    City = "София"
                },
                new Venue
                {
                    Id = 2,
                    Name = "Културна зала – Пловдив",
                    Address = "ул. Примерна 25",
                    City = "Пловдив"
                },
                new Venue
                {
                    Id = 3,
                    Name = "Конферентен център – Варна",
                    Address = "бул. Примерен 15",
                    City = "Варна"
                },
                new Venue
                {
                    Id = 4,
                    Name = "Музикална зала – Бургас",
                    Address = "ул. Примерна 8",
                    City = "Бургас"
                },
                new Venue
                {
                    Id = 5,
                    Name = "Младежки център – Стара Загора",
                    Address = "ул. Примерна 12",
                    City = "Стара Загора"
                }
            };
        }
    }
}
