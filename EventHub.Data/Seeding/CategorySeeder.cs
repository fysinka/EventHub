
using EventHub.Data.Models;

namespace EventHub.Data.Seeding
{
    public static class CategorySeeder
    {
        public static Category[] GenerateCategories()
        {
            return new Category[]
            {
                new Category { Id = 1, Name = "Music" },
                new Category { Id = 2, Name = "Sports" },
                new Category { Id = 3, Name = "Education" },
                new Category { Id = 4, Name = "Technology" },
                new Category { Id = 5, Name = "Art and Culture" },
                new Category { Id = 6, Name = "Business" },
                new Category { Id = 7, Name = "Festivals" },
                new Category { Id = 8, Name = "Food and Drinks" },
                new Category { Id = 9, Name = "Gaming" },
                new Category { Id = 10, Name = "Other" }
            };
        }
    }
}
