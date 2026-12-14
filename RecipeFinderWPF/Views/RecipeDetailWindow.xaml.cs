using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RecipeFinderWPF.Models;
using RecipeFinderWPF.Services;

namespace RecipeFinderWPF.Views
{
    public partial class RecipeDetailWindow : Window
    {
        public RecipeDetailWindow(RecipeDetail detail, Window owner)
        {
            InitializeComponent();
            Owner = owner;
            LoadDetail(detail);
        }

        private void LoadDetail(RecipeDetail detail)
        {
            Title = detail.Title;
            txtTitle.Text = detail.Title;
            txtDescription.Text = detail.Description;
            txtMeta.Text = string.Format(
                "⏱ {0} мин подготовка  ·  {1} мин готовка  ·  {2} порц.",
                detail.PrepMinutes,
                detail.CookMinutes,
                detail.Servings);

            ingredientsList.ItemsSource = detail.Ingredients ?? new List<string>();

            var steps = new List<StepItem>();
            if (detail.Steps != null)
            {
                for (var i = 0; i < detail.Steps.Count; i++)
                {
                    steps.Add(new StepItem { StepNumber = (i + 1).ToString(), Text = detail.Steps[i] });
                }
            }

            stepsList.ItemsSource = steps;

            var imagePath = DishImageCatalog.ResolveDishImagePath(detail.Title, detail.ImageName);
            var source = ImageLoader.Load(imagePath);
            if (source != null)
            {
                imageHost.Child = new Image
                {
                    Source = source,
                    Stretch = Stretch.UniformToFill
                };
            }
        }

        private void CloseButton_OnClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private sealed class StepItem
        {
            public string StepNumber { get; set; }
            public string Text { get; set; }
        }
    }
}
