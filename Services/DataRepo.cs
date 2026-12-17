using BagrutProject_2027.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace BagrutProject_2027.Services
{
    internal static class DataRepo// this class is used to store the users and their corresponding information
    {
        private static readonly HttpClient Http = new HttpClient();
        private static bool gamesLoaded = false;

        #region A list of games with their corresponding information
        public static ObservableCollection<Game> Games { get; }
           = CreateGames();// this list is used to store the games and their corresponding information

        private static ObservableCollection<Game> CreateGames()// this method is used to create the list of games and their corresponding information
        {
            // Define each platform and its icon once.
            var gamePlatformDict =
                new Dictionary<string, GameConsole>
                {
                    {
                        "nintendo_switch",
                        new GameConsole
                        {
                            GameConsoleName = "Nintendo Switch",
                            GameConsoleIcon = "nintendo_switch.png"
                        }
                    },
                    {
                        "playstation_4",
                        new GameConsole
                        {
                            GameConsoleName = "PlayStation 4",
                            GameConsoleIcon = "playstation_4.png"
                        }
                    },
                    {
                        "xbox_one",
                        new GameConsole
                        {
                            GameConsoleName = "Xbox One",
                            GameConsoleIcon = "xbox_one.png"
                        }
                    },
                    {
                        "pc",
                        new GameConsole
                        {
                            GameConsoleName = "PC",
                            GameConsoleIcon = "pc.png"
                        }
                    },
                    {
                        "mobile",
                        new GameConsole
                        {
                            GameConsoleName = "Mobile",
                            GameConsoleIcon = "mobile.png"
                        }
                    }
                };


            return new ObservableCollection<Game>
            {
                new Game
                {
                    GameId = 1,
                    Title = "The Legend of Zelda: Breath of the Wild",
                    genre = "Action-adventure",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["nintendo_switch"]
                    },
                    releaseDate = "March 3, 2017",
                    CoverImageURL =
                        "the_legend_of_zelda_breath_of_the_wild.jpg"
                },

                new Game
                {
                    GameId = 2,
                    Title = "Super Mario Odyssey",
                    genre = "Platform",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["nintendo_switch"]
                    },
                    releaseDate = "October 27, 2017",
                    CoverImageURL = "super_mario_odyssey.jpg"
                },

                new Game
                {
                    GameId = 3,
                    Title = "Red Dead Redemption 2",
                    genre = "Action-adventure",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["playstation_4"],
                        gamePlatformDict["xbox_one"],
                        gamePlatformDict["pc"]
                    },
                    releaseDate = "October 26, 2018",
                    CoverImageURL = "red_dead_red_2.jpg"
                },

                new Game
                {
                    GameId = 4,
                    Title = "The Witcher 3: Wild Hunt",
                    genre = "Action role-playing",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["playstation_4"],
                        gamePlatformDict["xbox_one"],
                        gamePlatformDict["pc"]
                    },
                    releaseDate = "May 19, 2015",
                    CoverImageURL = "witcher_3.jpg"
                },

                new Game
                {
                    GameId = 5,
                    Title = "Minecraft",
                    genre = "Sandbox, survival",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["pc"],
                        gamePlatformDict["nintendo_switch"],
                        gamePlatformDict["mobile"]
                    },
                    releaseDate = "November 18, 2011",
                    CoverImageURL = "minecraft_cover_fixed.png"
                }

            };
        }
        // Loads games and platforms from Supabase.
        public static async Task LoadGamesAsync()
        {
            // Avoid downloading the games repeatedly.
            if (gamesLoaded)
                return;

            // Retrieve all three tables.
            List<GameDto> games =
                await GetSupabaseTableAsync<GameDto>(
                    "games?select=id,title,genre,release_date,cover_image_url&order=id.asc");

            List<PlatformDto> platforms =
                await GetSupabaseTableAsync<PlatformDto>(
                    "platforms?select=id,name,icon");

            List<GamePlatformDto> gamePlatforms =
                await GetSupabaseTableAsync<GamePlatformDto>(
                    "game_platforms?select=game_id,platform_id");

            // Create a lookup for platforms using their IDs.
            var platformLookup = platforms.ToDictionary(
                p => p.Id,
                p => p);

            // Replace the local catalogue with the online catalogue.
            Games.Clear();

            foreach (GameDto databaseGame in games)
            {
                var game = new Game
                {
                    GameId = databaseGame.Id,
                    Title = databaseGame.Title,
                    genre = databaseGame.Genre,
                    releaseDate = databaseGame.ReleaseDate,
                    CoverImageURL = databaseGame.CoverImageUrl,

                    GameConsoles = gamePlatforms
                        .Where(link => link.GameId == databaseGame.Id)
                        .Where(link => platformLookup.ContainsKey(link.PlatformId))
                        .Select(link => platformLookup[link.PlatformId])
                        .Select(platform => new GameConsole
                        {
                            GameConsoleName = platform.Name,
                            GameConsoleIcon = platform.Icon
                        })
                        .ToList()
                };

                Games.Add(game);
            }

            // Restore the current user's wishlist using the online game IDs.
            if (CurrentUser != null)
                LoadWishlist(CurrentUser.Email);

            gamesLoaded = true;
        }

        // Sends a GET request to a Supabase table.
        private static async Task<List<T>> GetSupabaseTableAsync<T>(
            string tableQuery)
        {
            string url =
                $"{SupabaseSettings.ProjectUrl.TrimEnd('/')}/rest/v1/{tableQuery}";

            using var request = new HttpRequestMessage(
                HttpMethod.Get, url);

            request.Headers.Add(
                "apikey",
                SupabaseSettings.PublishableKey);

            using HttpResponseMessage response =
                await Http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    await GetSupabaseErrorAsync(response));
            }

            string json = await response.Content.ReadAsStringAsync();

            return JsonSerializer.Deserialize<List<T>>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<T>();
        }

        // These classes describe the columns returned by Supabase.
        private class GameDto
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("genre")]
            public string? Genre { get; set; }

            [JsonPropertyName("release_date")]
            public string? ReleaseDate { get; set; }

            [JsonPropertyName("cover_image_url")]
            public string? CoverImageUrl { get; set; }
        }

        private class PlatformDto
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("icon")]
            public string? Icon { get; set; }
        }

        private class GamePlatformDto
        {
            [JsonPropertyName("game_id")]
            public int GameId { get; set; }

            [JsonPropertyName("platform_id")]
            public int PlatformId { get; set; }
        }

        //// The five game definitions.
        //return new ObservableCollection<Game>
        //{
        //    new Game
        //    {
        //        GameId = 1,
        //        Title = "The Legend of Zelda: Breath of the Wild",
        //        genre = "Action-adventure",
        //        GameConsoles = new List<GameConsole>
        //        {
        //            gamePlatformDict["nintendo_switch"]
        //        },
        //        releaseDate = "March 3, 2017",
        //        CoverImageURL =
        //            "the_legend_of_zelda_breath_of_the_wild.jpg"
        //    },

        //    new Game
        //    {
        //        GameId = 2,
        //        Title = "Super Mario Odyssey",
        //        genre = "Platform",
        //        GameConsoles = new List<GameConsole>
        //        {
        //            gamePlatformDict["nintendo_switch"]
        //        },
        //        releaseDate = "October 27, 2017",
        //        CoverImageURL = "super_mario_odyssey.jpg"
        //    },

        //    new Game
        //    {
        //        GameId = 3,
        //        Title = "Red Dead Redemption 2",
        //        genre = "Action-adventure",
        //        GameConsoles = new List<GameConsole>
        //        {
        //            gamePlatformDict["playstation_4"],
        //            gamePlatformDict["xbox_one"],
        //            gamePlatformDict["pc"]
        //        },
        //        releaseDate = "October 26, 2018",
        //        CoverImageURL = "red_dead_red_2.jpg"
        //    },

        //    new Game
        //    {
        //        GameId = 4,
        //        Title = "The Witcher 3: Wild Hunt",
        //        genre = "Action role-playing",
        //        GameConsoles = new List<GameConsole>
        //        {
        //            gamePlatformDict["playstation_4"],
        //            gamePlatformDict["xbox_one"],
        //            gamePlatformDict["pc"]
        //        },
        //        releaseDate = "May 19, 2015",
        //        CoverImageURL = "witcher_3.jpg"
        //    },

        //    new Game
        //    {
        //        GameId = 5,
        //        Title = "Minecraft",
        //        genre = "Sandbox, survival",
        //        GameConsoles = new List<GameConsole>
        //        {
        //            gamePlatformDict["pc"],
        //            gamePlatformDict["nintendo_switch"],
        //            gamePlatformDict["mobile"]
        //        },
        //        releaseDate = "November 18, 2011",
        //        CoverImageURL = "minecraft_cover_fixed.png"
        //    }
        //};
        #endregion

        #region Wishlist

        // The currently logged-in user.
        public static User? CurrentUser { get; private set; }

        // The Wishlist collection.
        public static ObservableCollection<Game> Wishlist { get; }
            = new ObservableCollection<Game>();

        // Called after a successful login.
        public static void SetCurrentUser(User user)
        {
            CurrentUser = user;
            LoadWishlist(user.Email);
        }

        // Each user gets a different storage key.
        private static string GetWishlistKey(string email)
        {
            return "wishlist_" + email.Trim().ToLowerInvariant();
        }

        // Add a games to wishlist.
        // Returns false if the game is already in the Wishlist.
        // and when the user isnt logged in they cannot add games to the wishlist
        public static bool AddToWishlist(Game game)
        {
            if (CurrentUser == null || game == null)
                return false;

            // Prevent duplicates.
            if (Wishlist.Any(g => g.GameId == game.GameId))
                return false;

            Wishlist.Add(game);
            game.IsInWishlist = true;

            SaveWishlist();

            return true;
        }

        // Remove a game.
        public static bool RemoveFromWishlist(Game game)
        {
            if (game == null)
                return false;

            Game? existingGame = Wishlist.FirstOrDefault(
                g => g.GameId == game.GameId);

            if (existingGame == null)
                return false;

            Wishlist.Remove(existingGame);
            existingGame.IsInWishlist = false;
            SaveWishlist();

            return true;
        }

        // Save the Wishlist to the device.
        private static void SaveWishlist()
        {
            if (CurrentUser == null)
                return;

            List<int> gameIds = Wishlist
                .Select(g => g.GameId)
                .ToList();

            string json = JsonSerializer.Serialize(gameIds);

            Preferences.Set(GetWishlistKey(CurrentUser.Email), json);
        }

        // Load a user's saved Wishlist.
        private static void LoadWishlist(string email)
        {
            Wishlist.Clear();

            foreach (Game game in Games)
                game.IsInWishlist = false;

            string key = GetWishlistKey(email);

            string json = Preferences.Get(key, string.Empty);

            if (string.IsNullOrWhiteSpace(json))
                return;

            try
            {

                List<int> gameIds = JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>();

                foreach (Game game in Games.Where(g => gameIds.Contains(g.GameId)))
                {
                    Wishlist.Add(game);
                    game.IsInWishlist = true;
                }
            }
            catch (JsonException)
            {
                Preferences.Remove(key);
            }
        }

        // Log out without deleting the saved Wishlist.
        public static void Logout()
        {
            CurrentUser = null;

            foreach (Game game in Wishlist)
                game.IsInWishlist = false;

            Wishlist.Clear();
        }

        #endregion

        #region Supabase Authentication

        // Register the account in Supabase Auth. Passwords are sent only to
        // Supabase Auth and are never saved in a local user list.
        public static async Task RegisterAsync(User user, string password)
        {
            var payload = new
            {
                email = user.Email.Trim(),
                password,
                data = new
                {
                    name = user.Name,
                    first_name = user.PName,
                    last_name = user.FName,
                    birth_date = user.BirthDate.ToString("yyyy-MM-dd")
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{SupabaseSettings.ProjectUrl.TrimEnd('/')}/auth/v1/signup");

            request.Headers.Add("apikey", SupabaseSettings.PublishableKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response = await Http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(await GetSupabaseErrorAsync(response));
        }

        // Sign in against Supabase. Null means the credentials were rejected.
        public static async Task<User?> LoginAsync(string email, string password)
        {
            var payload = new { email = email.Trim(), password };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{SupabaseSettings.ProjectUrl.TrimEnd('/')}/auth/v1/token?grant_type=password");

            request.Headers.Add("apikey", SupabaseSettings.PublishableKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response = await Http.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.BadRequest ||
                response.StatusCode == HttpStatusCode.Unauthorized)
                return null;

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(await GetSupabaseErrorAsync(response));

            using JsonDocument document =
                JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("user", out JsonElement authUser))
                throw new InvalidOperationException(
                    "Supabase signed in, but did not return user information.");

            authUser.TryGetProperty("user_metadata", out JsonElement metadata);

            return new User
            {
                UserId = 0,
                Email = GetJsonString(authUser, "email"),
                Name = GetJsonString(metadata, "name"),
                PName = GetJsonString(metadata, "first_name"),
                FName = GetJsonString(metadata, "last_name"),
                BirthDate = DateTime.TryParse(
                    GetJsonString(metadata, "birth_date"),
                    out DateTime birthDate) ? birthDate : DateTime.MinValue
            };
        }

        private static string GetJsonString(JsonElement element, string propertyName)
        {
            if (element.ValueKind == JsonValueKind.Object &&
                element.TryGetProperty(propertyName, out JsonElement value) &&
                value.ValueKind == JsonValueKind.String)
                return value.GetString() ?? string.Empty;

            return string.Empty;
        }

        private static async Task<string> GetSupabaseErrorAsync(
            HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();

            try
            {
                using JsonDocument document = JsonDocument.Parse(body);
                JsonElement root = document.RootElement;

                foreach (string property in new[]
                {
                    "msg", "message", "error_description", "error"
                })
                {
                    string message = GetJsonString(root, property);
                    if (!string.IsNullOrWhiteSpace(message))
                        return message;
                }
            }
            catch (JsonException)
            {
                // Fall back to the HTTP status below.
            }

            return $"Supabase request failed ({(int)response.StatusCode} {response.ReasonPhrase}).";
        }

        #endregion

    }
}

