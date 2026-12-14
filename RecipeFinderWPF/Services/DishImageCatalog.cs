using System.IO;

namespace RecipeFinderWPF.Services
{
    /// <summary>
    /// Фото готовых блюд в Images — имя файла = название блюда (рус.), обычно .png.
    /// </summary>
    public static class DishImageCatalog
    {
        private static readonly string[] DishExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".bmp" };

        public static string ResolveDishImagePath(string recipeTitle, string imageNameFromDb = null)
        {
            if (!string.IsNullOrWhiteSpace(recipeTitle))
            {
                var byTitle = ImageFileFinder.FindByName(recipeTitle.Trim(), DishExtensions);
                if (byTitle != null)
                {
                    return byTitle;
                }
            }

            if (string.IsNullOrWhiteSpace(imageNameFromDb))
            {
                return null;
            }

            var stem = Path.GetFileNameWithoutExtension(imageNameFromDb.Trim());
            return ImageFileFinder.FindByName(stem, DishExtensions);
        }
    }
}
