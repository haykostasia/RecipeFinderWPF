using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using RecipeFinderWPF.Models;

namespace RecipeFinderWPF.Data
{
    public sealed class RecipeDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;

        public RecipeDatabase(string databasePath)
        {
            SqliteBootstrap.EnsureInitialized();

            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadWriteCreate
            };
            _connection = new SqliteConnection(builder.ConnectionString);
            _connection.Open();
            EnsureSchema();
        }

        public bool HasRecipes()
        {
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM Recipes;";
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public void ImportFromCatalog(IReadOnlyList<RecipeDto> catalog)
        {
            using (var tx = _connection.BeginTransaction())
            {
                ClearData(tx);

                foreach (var dto in catalog)
                {
                    InsertRecipe(tx, dto);
                }

                SetMeta(tx, "LastSyncUtc", DateTime.UtcNow.ToString("O"));
                SetMeta(tx, "Source", "recipes_mock.json");
                tx.Commit();
            }
        }

        public IReadOnlyList<string> GetAllIngredientNames()
        {
            var list = new List<string>();
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = "SELECT Name FROM Ingredients ORDER BY Name COLLATE NOCASE;";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(reader.GetString(0));
                    }
                }
            }

            return list;
        }

        public IReadOnlyList<RecipeMatch> FindMatches(IEnumerable<string> selectedIngredients, int minMatchPercent = 1)
        {
            var selected = new HashSet<string>(
                selectedIngredients.Where(s => !string.IsNullOrWhiteSpace(s)),
                StringComparer.OrdinalIgnoreCase);

            if (selected.Count == 0)
            {
                return Array.Empty<RecipeMatch>();
            }

            var recipes = LoadAllRecipesWithIngredients();
            var matches = new List<RecipeMatch>();

            foreach (var recipe in recipes)
            {
                var total = recipe.Ingredients.Count;
                if (total == 0)
                {
                    continue;
                }

                var matched = recipe.Ingredients.Count(i => selected.Contains(i));
                var percent = (int)Math.Round(100.0 * matched / total);

                if (matched > 0 && percent >= minMatchPercent)
                {
                    matches.Add(new RecipeMatch
                    {
                        Id = recipe.Id,
                        Title = recipe.Title,
                        Description = recipe.Description,
                        ImageName = recipe.ImageName,
                        Ingredients = recipe.Ingredients,
                        MatchedCount = matched,
                        TotalIngredients = total,
                        MatchPercent = percent
                    });
                }
            }

            return matches
                .OrderByDescending(m => m.MatchPercent)
                .ThenByDescending(m => m.MatchedCount)
                .ThenBy(m => m.Title)
                .ToList();
        }

        public (int Recipes, int Ingredients) GetStats()
        {
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = @"
SELECT
  (SELECT COUNT(*) FROM Recipes),
  (SELECT COUNT(*) FROM Ingredients);";
                using (var reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    return (reader.GetInt32(0), reader.GetInt32(1));
                }
            }
        }

        private void EnsureSchema()
        {
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = @"
PRAGMA foreign_keys = OFF;

DROP TABLE IF EXISTS RecipeIngredients;
DROP TABLE IF EXISTS Ingredients;
DROP TABLE IF EXISTS Recipes;
DROP TABLE IF EXISTS Meta;

CREATE TABLE Recipes (
  Id INTEGER PRIMARY KEY,
  Title TEXT NOT NULL,
  Description TEXT NOT NULL,
  ImageName TEXT NOT NULL
);

CREATE TABLE Ingredients (
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Name TEXT NOT NULL UNIQUE
);

CREATE TABLE RecipeIngredients (
  RecipeId INTEGER NOT NULL,
  IngredientId INTEGER NOT NULL,
  PRIMARY KEY (RecipeId, IngredientId),
  FOREIGN KEY (RecipeId) REFERENCES Recipes(Id) ON DELETE CASCADE,
  FOREIGN KEY (IngredientId) REFERENCES Ingredients(Id) ON DELETE CASCADE
);

CREATE TABLE Meta (
  Key TEXT PRIMARY KEY,
  Value TEXT NOT NULL
);

PRAGMA foreign_keys = ON;";
                cmd.ExecuteNonQuery();
            }
        }

        private static void ClearData(SqliteTransaction tx)
        {
            Execute(tx, "DELETE FROM RecipeIngredients;");
            Execute(tx, "DELETE FROM Ingredients;");
            Execute(tx, "DELETE FROM Recipes;");
            Execute(tx, "DELETE FROM Meta;");
        }

        private static void InsertRecipe(SqliteTransaction tx, RecipeDto dto)
        {
            Execute(tx,
                "INSERT INTO Recipes (Id, Title, Description, ImageName) VALUES ($id, $title, $desc, $img);",
                ("$id", dto.Id),
                ("$title", dto.Title ?? ""),
                ("$desc", dto.Description ?? ""),
                ("$img", dto.ImageName ?? ""));

            if (dto.Ingredients == null)
            {
                return;
            }

            foreach (var name in dto.Ingredients.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var ingredientId = GetOrCreateIngredient(tx, name.Trim());
                Execute(tx,
                    "INSERT OR IGNORE INTO RecipeIngredients (RecipeId, IngredientId) VALUES ($rid, $iid);",
                    ("$rid", dto.Id),
                    ("$iid", ingredientId));
            }
        }

        private static long GetOrCreateIngredient(SqliteTransaction tx, string name)
        {
            using (var find = tx.Connection.CreateCommand())
            {
                find.Transaction = tx;
                find.CommandText = "SELECT Id FROM Ingredients WHERE Name = $name COLLATE NOCASE LIMIT 1;";
                find.Parameters.AddWithValue("$name", name);
                var existing = find.ExecuteScalar();
                if (existing != null && existing != DBNull.Value)
                {
                    return Convert.ToInt64(existing);
                }
            }

            using (var insert = tx.Connection.CreateCommand())
            {
                insert.Transaction = tx;
                insert.CommandText = "INSERT INTO Ingredients (Name) VALUES ($name);";
                insert.Parameters.AddWithValue("$name", name);
                insert.ExecuteNonQuery();
            }

            using (var idCmd = tx.Connection.CreateCommand())
            {
                idCmd.Transaction = tx;
                idCmd.CommandText = "SELECT last_insert_rowid();";
                return Convert.ToInt64(idCmd.ExecuteScalar());
            }
        }

        private static void SetMeta(SqliteTransaction tx, string key, string value)
        {
            Execute(tx,
                "INSERT OR REPLACE INTO Meta (Key, Value) VALUES ($k, $v);",
                ("$k", key),
                ("$v", value));
        }

        private List<(int Id, string Title, string Description, string ImageName, List<string> Ingredients)> LoadAllRecipesWithIngredients()
        {
            var map = new Dictionary<int, (int Id, string Title, string Description, string ImageName, List<string> Ingredients)>();

            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = @"
SELECT r.Id, r.Title, r.Description, r.ImageName, i.Name
FROM Recipes r
INNER JOIN RecipeIngredients ri ON ri.RecipeId = r.Id
INNER JOIN Ingredients i ON i.Id = ri.IngredientId
ORDER BY r.Id, i.Name COLLATE NOCASE;";

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var id = reader.GetInt32(0);
                        if (!map.TryGetValue(id, out var entry))
                        {
                            entry = (
                                id,
                                reader.GetString(1),
                                reader.GetString(2),
                                reader.GetString(3),
                                new List<string>());
                            map[id] = entry;
                        }

                        entry.Ingredients.Add(reader.GetString(4));
                    }
                }
            }

            return map.Values.ToList();
        }

        private static void Execute(SqliteTransaction tx, string sql, params (string Name, object Value)[] parameters)
        {
            using (var cmd = tx.Connection.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                foreach (var p in parameters)
                {
                    cmd.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
                }

                cmd.ExecuteNonQuery();
            }
        }

        public void Dispose()
        {
            _connection?.Dispose();
        }
    }
}
