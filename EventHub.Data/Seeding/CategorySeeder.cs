
using EventHub.Data.Models;

namespace EventHub.Data.Seeding
{
    public static class CategorySeeder
    {
        public static Category[] GenerateCategories()
        {
            return new Category[]
            {
                new Category { Id = 1, Name = "Музика" },
                new Category { Id = 2, Name = "Спорт" },
                new Category { Id = 3, Name = "Образование" },
                new Category { Id = 4, Name = "Технологии" },
                new Category { Id = 5, Name = "Изкуство и култура" },
                new Category { Id = 6, Name = "Бизнес" },
                new Category { Id = 7, Name = "Фестивали" },
                new Category { Id = 8, Name = "Храни и напитки" },
                new Category { Id = 9, Name = "Видеоигри" },
                new Category { Id = 10, Name = "Други" }
            };
        }
    }
}
