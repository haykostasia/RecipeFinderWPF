using System;
using System.Collections.Generic;
using RecipeFinderWPF.Models;

namespace RecipeFinderWPF.Services
{
    public static class IngredientCatalog
    {
        public static readonly IReadOnlyList<IngredientCategory> AllCategories = new[]
        {
            IngredientCategory.Dairy,
            IngredientCategory.Fruits,
            IngredientCategory.Vegetables,
            IngredientCategory.Grains,
            IngredientCategory.Protein,
            IngredientCategory.Sauces
        };

        /// <summary>Синонимы в JSON → имя файла картинки (русское).</summary>
        private static readonly Dictionary<string, string> ImageNameAliases =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Морковка", "Морковь" },
                { "Лимон", "Лемон" }
            };

        private static readonly Dictionary<string, IngredientCategory> Categories =
            new Dictionary<string, IngredientCategory>(StringComparer.OrdinalIgnoreCase)
            {
                { "Молоко", IngredientCategory.Dairy },
                { "Сметана", IngredientCategory.Dairy },
                { "Сливки", IngredientCategory.Dairy },
                { "Творог", IngredientCategory.Dairy },
                { "Сыр", IngredientCategory.Dairy },

                { "Яблоко", IngredientCategory.Fruits },
                { "Лемон", IngredientCategory.Fruits },
                { "Лимон", IngredientCategory.Fruits },
                { "Банан", IngredientCategory.Fruits },

                { "Лук", IngredientCategory.Vegetables },
                { "Помидор", IngredientCategory.Vegetables },
                { "Огурец", IngredientCategory.Vegetables },
                { "Перец", IngredientCategory.Vegetables },
                { "Картофель", IngredientCategory.Vegetables },
                { "Морковь", IngredientCategory.Vegetables },
                { "Морковка", IngredientCategory.Vegetables },
                { "Капуста", IngredientCategory.Vegetables },
                { "Чеснок", IngredientCategory.Vegetables },
                { "Грибы", IngredientCategory.Vegetables },
                { "Кукуруза", IngredientCategory.Vegetables },
                { "Горох", IngredientCategory.Vegetables },

                { "Рис", IngredientCategory.Grains },
                { "Макароны", IngredientCategory.Grains },
                { "Гречка", IngredientCategory.Grains },
                { "Овсянка", IngredientCategory.Grains },
                { "Мука", IngredientCategory.Grains },
                { "Хлеб", IngredientCategory.Grains },
                { "Дрожжи", IngredientCategory.Grains },

                { "Говядина", IngredientCategory.Protein },
                { "Свинина", IngredientCategory.Protein },
                { "Курица", IngredientCategory.Protein },
                { "Рыба", IngredientCategory.Protein },
                { "Бекон", IngredientCategory.Protein },
                { "Яйца", IngredientCategory.Protein },
                { "Фасоль", IngredientCategory.Protein },

                { "Майонез", IngredientCategory.Sauces },
                { "Соевый соус", IngredientCategory.Sauces },
                { "Горчица", IngredientCategory.Sauces },
                { "Кетчуп", IngredientCategory.Sauces },
                { "Масло", IngredientCategory.Sauces }
            };

        public static string GetDisplayName(IngredientCategory category)
        {
            switch (category)
            {
                case IngredientCategory.Dairy: return "Молочные";
                case IngredientCategory.Fruits: return "Фрукты";
                case IngredientCategory.Vegetables: return "Овощи";
                case IngredientCategory.Grains: return "Крупы";
                case IngredientCategory.Protein: return "Белок";
                case IngredientCategory.Sauces: return "Соусы";
                default: return "Прочее";
            }
        }

        public static IngredientCategory GetCategory(string ingredientName)
        {
            if (string.IsNullOrWhiteSpace(ingredientName))
            {
                return IngredientCategory.Vegetables;
            }

            return Categories.TryGetValue(ingredientName.Trim(), out var cat)
                ? cat
                : IngredientCategory.Vegetables;
        }

        public static string ResolveImagePath(string ingredientName)
        {
            if (string.IsNullOrWhiteSpace(ingredientName))
            {
                return null;
            }

            var name = ingredientName.Trim();
            if (ImageNameAliases.TryGetValue(name, out var alias))
            {
                name = alias;
            }

            return ImageFileFinder.FindByName(name, ".jpg", ".jpeg", ".png", ".bmp", ".webp");
        }

        public static int GetCategorySortOrder(IngredientCategory category)
        {
            for (var i = 0; i < AllCategories.Count; i++)
            {
                if (AllCategories[i] == category)
                {
                    return i;
                }
            }

            return 99;
        }
    }
}
