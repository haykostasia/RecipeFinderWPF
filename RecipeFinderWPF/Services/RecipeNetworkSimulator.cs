using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using RecipeFinderWPF.Models;

namespace RecipeFinderWPF.Services
{
    /// <summary>
    /// Имитирует сетевой API: читает локальный JSON с задержкой и «этапами» загрузки.
    /// </summary>
    public sealed class RecipeNetworkSimulator
    {
        private const string JsonFileName = "recipes_mock.json";
        private static readonly Random Rng = new Random();

        public async Task<IReadOnlyList<RecipeDto>> FetchCatalogAsync(
            IProgress<string> status,
            CancellationToken cancellationToken = default)
        {
            status?.Report("Установка защищённого соединения…");
            await DelayStepAsync(400, 700, cancellationToken);

            status?.Report("GET https://api.noirgold.culinary/v1/recipes/catalog");
            await DelayStepAsync(600, 900, cancellationToken);

            var jsonPath = Path.Combine(AppPaths.DataDirectory, JsonFileName);
            if (!File.Exists(jsonPath))
            {
                throw new FileNotFoundException(
                    "Файл каталога не найден. Пересоберите проект — recipes_mock.json должен лежать рядом с .exe.",
                    jsonPath);
            }

            status?.Report("Получение JSON-пакета (" + new FileInfo(jsonPath).Length / 1024 + " KB)…");
            await DelayStepAsync(500, 800, cancellationToken);

            var json = await Task.Run(() => File.ReadAllText(jsonPath), cancellationToken);

            status?.Report("Разбор ответа сервера…");
            await DelayStepAsync(350, 550, cancellationToken);

            var recipes = JsonConvert.DeserializeObject<List<RecipeDto>>(json);
            if (recipes == null || recipes.Count == 0)
            {
                throw new InvalidOperationException("Каталог рецептов пуст или повреждён.");
            }

            status?.Report("Каталог получен: " + recipes.Count + " позиций.");
            await DelayStepAsync(250, 400, cancellationToken);

            return recipes;
        }

        private static Task DelayStepAsync(int minMs, int maxMs, CancellationToken cancellationToken)
        {
            var delay = Rng.Next(minMs, maxMs + 1);
            return Task.Delay(delay, cancellationToken);
        }
    }
}
