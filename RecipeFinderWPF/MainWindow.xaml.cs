using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RecipeFinderWPF.Data;
using RecipeFinderWPF.Models;
using RecipeFinderWPF.Services;
using RecipeFinderWPF.Ui;
using RecipeFinderWPF.Views;

namespace RecipeFinderWPF
{
    public partial class MainWindow : Window
    {
        private const string AllCategoriesLabel = "Все категории";

        private readonly ObservableCollection<string> _syncLogLines = new ObservableCollection<string>();
        private readonly Dictionary<string, ToggleButton> _ingredientToggles =
            new Dictionary<string, ToggleButton>(StringComparer.OrdinalIgnoreCase);
        private readonly List<IngredientSectionHost> _ingredientSections = new List<IngredientSectionHost>();

        private RecipeDatabase _database;
        private CancellationTokenSource _loadCts;
        private bool _categoryFilterReady;

        public MainWindow()
        {
            InitializeComponent();
            syncLog.ItemsSource = _syncLogLines;
            InitCategoryFilter();
        }

        private void InitCategoryFilter()
        {
            cmbCategoryFilter.Items.Clear();
            cmbCategoryFilter.Items.Add(AllCategoriesLabel);
            foreach (var cat in IngredientCatalog.AllCategories)
            {
                cmbCategoryFilter.Items.Add(IngredientCatalog.GetDisplayName(cat));
            }

            cmbCategoryFilter.SelectedIndex = 0;
            _categoryFilterReady = true;
        }

        private async void MainWindow_OnLoaded(object sender, RoutedEventArgs e)
        {
            await RunInitialSyncAsync();
        }

        private async Task RunInitialSyncAsync()
        {
            _loadCts?.Cancel();
            _loadCts = new CancellationTokenSource();
            var token = _loadCts.Token;

            syncOverlay.Visibility = Visibility.Visible;
            syncProgress.IsIndeterminate = true;
            btnFindRecipes.IsEnabled = false;
            panelCategories.Children.Clear();
            panelRecipes.Children.Clear();
            _ingredientToggles.Clear();
            _ingredientSections.Clear();

            try
            {
                var simulator = new RecipeNetworkSimulator();
                var progress = new Progress<string>(UpdateSyncStatus);

                var catalog = await simulator.FetchCatalogAsync(progress, token);

                UpdateSyncStatus("Запись в локальную базу SQLite…");
                AppendLog("→ recipes.db");

                await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

                    try
                    {
                        if (File.Exists(AppPaths.DatabasePath))
                        {
                            File.Delete(AppPaths.DatabasePath);
                        }
                    }
                    catch
                    {
                        // ignore
                    }

                    _database?.Dispose();
                    _database = new RecipeDatabase(AppPaths.DatabasePath);
                    _database.ImportFromCatalog(catalog);
                }, token);

                var stats = _database.GetStats();
                AppendLog("✓ " + stats.Recipes + " рецептов, " + stats.Ingredients + " ингредиентов");

                UpdateSyncStatus("Синхронизация завершена.");
                await Task.Delay(400, token);

                BuildIngredientPanel(_database.GetAllIngredientNames());
                lblStatusMatches.Text = "Выберите продукты по картинкам — каталог готов (" + stats.Recipes + " блюд).";
                btnFindRecipes.IsEnabled = true;
            }
            catch (OperationCanceledException)
            {
                UpdateSyncStatus("Отменено.");
            }
            catch (Exception ex)
            {
                UpdateSyncStatus("Ошибка: " + ex.Message);
                AppendLog("✗ " + ex.GetType().Name);
                lblStatusMatches.Text = "Не удалось загрузить каталог. Проверьте recipes_mock.json рядом с .exe.";
                MessageBox.Show(
                    ex.Message + "\n\nПуть к данным:\n" + AppPaths.DataDirectory,
                    "Ошибка синхронизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                syncOverlay.Visibility = Visibility.Collapsed;
                syncProgress.IsIndeterminate = false;
            }
        }

        private void UpdateSyncStatus(string message)
        {
            lblSyncStatus.Text = message;
            AppendLog("• " + message);
        }

        private void AppendLog(string line)
        {
            _syncLogLines.Add(line);
            if (_syncLogLines.Count > 8)
            {
                _syncLogLines.RemoveAt(0);
            }
        }

        private void BuildIngredientPanel(IReadOnlyList<string> ingredients)
        {
            panelCategories.Children.Clear();
            _ingredientToggles.Clear();
            _ingredientSections.Clear();

            if (ingredients.Count == 0)
            {
                panelCategories.Children.Add(new TextBlock
                {
                    Text = "Ингредиенты не найдены в базе.",
                    Foreground = Brushes.Gray,
                    Margin = new Thickness(0, 8, 0, 0)
                });
                return;
            }

            var groups = ingredients
                .GroupBy(n => IngredientCatalog.GetCategory(n))
                .OrderBy(g => IngredientCatalog.GetCategorySortOrder(g.Key));

            foreach (var group in groups)
            {
                var section = new StackPanel { Tag = group.Key };

                var header = new TextBlock
                {
                    Text = IngredientCatalog.GetDisplayName(group.Key),
                    Style = (Style)FindResource("CategoryHeader")
                };
                section.Children.Add(header);

                var wrap = new WrapPanel();
                section.Children.Add(wrap);

                foreach (var name in group.OrderBy(n => n))
                {
                    var tile = CreateIngredientTile(name);
                    _ingredientToggles[name] = tile;
                    wrap.Children.Add(tile);
                }

                panelCategories.Children.Add(section);
                _ingredientSections.Add(new IngredientSectionHost(group.Key, section, wrap));
            }

            ApplyIngredientFilters();
        }

        private ToggleButton CreateIngredientTile(string ingredientName)
        {
            var imagePath = IngredientCatalog.ResolveImagePath(ingredientName);
            UIElement imageContent;

            var source = ImageLoader.Load(imagePath);
            if (source != null)
            {
                imageContent = new Image
                {
                    Source = source,
                    Width = 72,
                    Height = 72,
                    Stretch = Stretch.UniformToFill
                };
            }
            else
            {
                imageContent = new TextBlock
                {
                    Text = "✧",
                    FontSize = 28,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xAF, 0x37)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Opacity = 0.5
                };
            }

            return new ToggleButton
            {
                Tag = ingredientName,
                Content = imageContent,
                Style = (Style)FindResource("IngredientImageTile")
            };
        }

        private void CmbCategoryFilter_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_categoryFilterReady)
            {
                return;
            }

            ApplyIngredientFilters();
        }

        private void TxtSearchIngredient_OnTextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyIngredientFilters();
        }

        private void ApplyIngredientFilters()
        {
            var query = txtSearchIngredient.Text?.Trim() ?? "";
            var selectedLabel = cmbCategoryFilter.SelectedItem as string;
            IngredientCategory? onlyCategory = null;

            if (!string.IsNullOrEmpty(selectedLabel) && selectedLabel != AllCategoriesLabel)
            {
                foreach (var c in IngredientCatalog.AllCategories)
                {
                    if (IngredientCatalog.GetDisplayName(c) == selectedLabel)
                    {
                        onlyCategory = c;
                        break;
                    }
                }
            }

            foreach (var section in _ingredientSections)
            {
                var sectionVisible = !onlyCategory.HasValue || section.Category == onlyCategory.Value;
                var anyTileVisible = false;

                foreach (ToggleButton tile in section.Tiles.Children)
                {
                    var name = tile.Tag as string ?? "";
                    var matchesSearch = string.IsNullOrEmpty(query)
                                        || name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    var visible = sectionVisible && matchesSearch;
                    tile.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                    if (visible)
                    {
                        anyTileVisible = true;
                    }
                }

                section.Root.Visibility = anyTileVisible ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void BtnFindRecipes_OnClick(object sender, RoutedEventArgs e)
        {
            if (_database == null)
            {
                return;
            }

            var selected = _ingredientToggles
                .Where(p => p.Value.IsChecked == true)
                .Select(p => p.Key)
                .ToList();

            if (selected.Count == 0)
            {
                lblStatusMatches.Text = "Выберите хотя бы один продукт по картинке.";
                return;
            }

            var matches = _database.FindMatches(selected);
            RenderRecipeCards(matches);

            if (matches.Count == 0)
            {
                lblStatusMatches.Text = "По выбранным продуктам совпадений нет — добавьте ингредиенты.";
            }
            else
            {
                lblStatusMatches.Text = string.Format(
                    "Найдено {0} {1} — лучшее совпадение {2}%.",
                    matches.Count,
                    PluralRecipes(matches.Count),
                    matches[0].MatchPercent);
            }
        }

        private static string PluralRecipes(int n)
        {
            var mod10 = n % 10;
            var mod100 = n % 100;
            if (mod100 >= 11 && mod100 <= 14)
            {
                return "рецептов";
            }

            if (mod10 == 1)
            {
                return "рецепт";
            }

            if (mod10 >= 2 && mod10 <= 4)
            {
                return "рецепта";
            }

            return "рецептов";
        }

        private void RenderRecipeCards(IReadOnlyList<RecipeMatch> matches)
        {
            panelRecipes.Children.Clear();

            foreach (var recipe in matches)
            {
                var card = new Border
                {
                    Style = (Style)FindResource("PremiumRecipeCard"),
                    Cursor = System.Windows.Input.Cursors.Hand,
                    ToolTip = "Нажмите, чтобы открыть рецепт"
                };
                card.MouseLeftButtonUp += (_, __) => OpenRecipeDetail(recipe);
                var grid = new Grid();
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(130) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

                var imageHost = new Border
                {
                    CornerRadius = new CornerRadius(20, 20, 0, 0),
                    ClipToBounds = true,
                    Background = new LinearGradientBrush(
                        Color.FromRgb(0x22, 0x1A, 0x0F),
                        Color.FromRgb(0x0B, 0x0B, 0x0B),
                        90)
                };

                var imagePath = DishImageCatalog.ResolveDishImagePath(recipe.Title, recipe.ImageName);
                var source = ImageLoader.Load(imagePath);
                if (source != null)
                {
                    imageHost.Child = new Image
                    {
                        Source = source,
                        Stretch = Stretch.UniformToFill
                    };
                }
                else
                {
                    imageHost.Child = CreatePlaceholderArt(recipe.Title);
                }

                Grid.SetRow(imageHost, 0);
                grid.Children.Add(imageHost);

                var badge = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(0xDD, 0xD4, 0xAF, 0x37)),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 4, 10, 4),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 12, 12, 0),
                    Child = new TextBlock
                    {
                        Text = recipe.MatchPercent + "%",
                        Foreground = Brushes.Black,
                        FontWeight = FontWeights.Bold,
                        FontSize = 12
                    }
                };
                Grid.SetRow(badge, 0);
                grid.Children.Add(badge);

                var title = new TextBlock
                {
                    Text = recipe.Title,
                    Foreground = Brushes.WhiteSmoke,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 14,
                    Margin = new Thickness(14, 10, 14, 4),
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetRow(title, 1);
                grid.Children.Add(title);

                var desc = new TextBlock
                {
                    Text = recipe.Description,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
                    FontSize = 11,
                    Margin = new Thickness(14, 0, 14, 12),
                    TextWrapping = TextWrapping.Wrap,
                    MaxHeight = 72,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetRow(desc, 2);
                grid.Children.Add(desc);

                card.Child = grid;
                panelRecipes.Children.Add(card);
            }
        }

        private void OpenRecipeDetail(RecipeMatch recipe)
        {
            var detail = RecipeBook.GetFor(recipe);
            if (detail == null)
            {
                return;
            }

            var window = new RecipeDetailWindow(detail, this)
            {
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            window.ShowDialog();
        }

        private static UIElement CreatePlaceholderArt(string imageName)
        {
            return new TextBlock
            {
                Text = "✧\n" + (string.IsNullOrEmpty(imageName) ? "noir" : Path.GetFileNameWithoutExtension(imageName)),
                Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xAF, 0x37)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                FontSize = 13,
                Opacity = 0.6
            };
        }

        protected override void OnClosed(EventArgs e)
        {
            _loadCts?.Cancel();
            _database?.Dispose();
            base.OnClosed(e);
        }
    }
}
