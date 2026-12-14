using System.Windows;
using System.Windows.Controls;
using RecipeFinderWPF.Models;

namespace RecipeFinderWPF.Ui
{
    internal sealed class IngredientSectionHost
    {
        public IngredientSectionHost(IngredientCategory category, FrameworkElement root, WrapPanel tiles)
        {
            Category = category;
            Root = root;
            Tiles = tiles;
        }

        public IngredientCategory Category { get; }
        public FrameworkElement Root { get; }
        public WrapPanel Tiles { get; }
    }
}
