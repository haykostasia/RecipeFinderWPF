using System.Collections.Generic;

namespace RecipeFinderWPF.Models
{
    public sealed class RecipeDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public List<string> Ingredients { get; set; } = new List<string>();
        public string ImageName { get; set; }
    }
}
