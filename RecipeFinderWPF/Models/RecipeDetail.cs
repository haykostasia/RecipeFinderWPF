using System.Collections.Generic;

namespace RecipeFinderWPF.Models
{
    public sealed class RecipeDetail
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ImageName { get; set; }
        public IList<string> Ingredients { get; set; }
        public IList<string> Steps { get; set; }
        public int PrepMinutes { get; set; }
        public int CookMinutes { get; set; }
        public int Servings { get; set; }
    }
}
