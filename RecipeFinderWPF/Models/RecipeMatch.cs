using System.Collections.Generic;

namespace RecipeFinderWPF.Models
{
    public sealed class RecipeMatch
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ImageName { get; set; }
        public IList<string> Ingredients { get; set; }
        public int MatchPercent { get; set; }
        public int MatchedCount { get; set; }
        public int TotalIngredients { get; set; }
    }
}
