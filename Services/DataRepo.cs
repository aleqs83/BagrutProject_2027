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
        private static string? _accessToken;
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
            {
                if(CurrentUser != null)
                {
                    await LoadWishlistAsync();
                }
                return;
            }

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


        public static async Task<List<GameRelationship>> GetRelatedGamesAsync(int gameId)
        {
            // Retrieve relationships belonging to the selected game.
            List<GameRelationshipDto> relationships =
                await GetSupabaseTableAsync<GameRelationshipDto>(
                    $"game_relationships?select=parent_game_id,related_game_id,relationship_type&parent_game_id=eq.{gameId}");

            // Convert the database IDs into actual Game objects.
            List<GameRelationship> relatedGames = new();

            foreach (GameRelationshipDto relationship in relationships)
            {
                Game? relatedGame = Games.FirstOrDefault(
                    game => game.GameId == relationship.RelatedGameId);

                if (relatedGame == null)
                    continue;

                relatedGames.Add(new GameRelationship
                {
                    ParentGameId = relationship.ParentGameId,
                    RelatedGameId = relationship.RelatedGameId,
                    RelationshipType = relationship.RelationshipType,
                    RelatedGame = relatedGame
                });
            }

            return relatedGames;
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

        private class GameRelationshipDto
        {
            [JsonPropertyName("parent_game_id")]
            public int ParentGameId { get; set; }

            [JsonPropertyName("related_game_id")]
            public int RelatedGameId { get; set; }

            [JsonPropertyName("relationship_type")]
            public string RelationshipType { get; set; } = "";
        }

        #endregion

        #region Wishlist
        //doesnt need to be changed
        // The currently logged-in user.
        public static User? CurrentUser { get; private set; }

        //doesnt need to be changed
        // The Wishlist collection.
        public static ObservableCollection<Game> Wishlist { get; }
            = new ObservableCollection<Game>();

        // Called after a successful login.
        public static void SetCurrentUser(User user)//doesnt need to be changed
        {
            CurrentUser = user;

        }

        private class WishlistItemDto
        {
            [JsonPropertyName("game_id")]
            public int GameId { get; set; }
        }

        private static HttpRequestMessage CreateAuthenticatedRequest(
            HttpMethod method, string url)
        {
            if (string.IsNullOrWhiteSpace(_accessToken))
                throw new InvalidOperationException("You are not logged in.");

            var request = new HttpRequestMessage(method, url);
            request.Headers.Add("apikey", SupabaseSettings.PublishableKey);
            request.Headers.TryAddWithoutValidation(
                "Authorization", $"Bearer {_accessToken}");

            return request;
        }

        public static async Task LoadWishlistAsync()
        {
            if (CurrentUser == null || string.IsNullOrWhiteSpace(_accessToken))
                return;

            Wishlist.Clear();

            foreach (Game game in Games)
                game.IsInWishlist = false;

            string userId = CurrentUser.UserId.ToString("D");

            string url =
                $"{SupabaseSettings.ProjectUrl.TrimEnd('/')}/rest/v1/wishlist_items" +
                $"?select=game_id&user_id=eq.{Uri.EscapeDataString(userId)}";

            using var request = CreateAuthenticatedRequest(HttpMethod.Get, url);
            using HttpResponseMessage response = await Http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(await GetSupabaseErrorAsync(response));

            string json = await response.Content.ReadAsStringAsync();

            List<WishlistItemDto> items =
                JsonSerializer.Deserialize<List<WishlistItemDto>>(json) ?? new();

            foreach (Game game in Games.Where(g => items.Any(i => i.GameId == g.GameId)))
            {
                Wishlist.Add(game);
                game.IsInWishlist = true;
            }
        }

        public static async Task<bool> AddToWishlistAsync(Game game)
        {
            if (CurrentUser == null || game == null)
                return false;

            if (Wishlist.Any(g => g.GameId == game.GameId))
                return false;

            string url =
                $"{SupabaseSettings.ProjectUrl.TrimEnd('/')}/rest/v1/wishlist_items";

            var payload = new
            {
                user_id = CurrentUser.UserId,
                game_id = game.GameId
            };

            using var request = CreateAuthenticatedRequest(HttpMethod.Post, url);

            request.Headers.TryAddWithoutValidation("Prefer", "return=minimal");

            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response = await Http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(await GetSupabaseErrorAsync(response));
            } 
            Wishlist.Add(game);
            game.IsInWishlist = true;

            return true;
        }

        public static async Task<bool> RemoveFromWishlistAsync(Game game)
        {
            if (CurrentUser == null || game == null)
                return false;

            string userId = CurrentUser.UserId.ToString("D");

            string url =
                $"{SupabaseSettings.ProjectUrl.TrimEnd('/')}/rest/v1/wishlist_items" +
                $"?user_id=eq.{Uri.EscapeDataString(userId)}" +
                $"&game_id=eq.{game.GameId}";

            using var request = CreateAuthenticatedRequest(HttpMethod.Delete, url);

            using HttpResponseMessage response = await Http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(await GetSupabaseErrorAsync(response));

            Game? existing = Wishlist.FirstOrDefault(
                g => g.GameId == game.GameId);

            if (existing == null)
                return false;

            Wishlist.Remove(existing);
            existing.IsInWishlist = false;

            return true;
        }


        public static void Logout()
        {
            CurrentUser = null;
            _accessToken = null;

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

            JsonElement root = document.RootElement;//im right here man notice me

            if (!root.TryGetProperty("user", out JsonElement authUser))
                throw new InvalidOperationException(
                    "Supabase signed in, but did not return user information.");

            string userIdText = GetJsonString(authUser, "id");

            if (!Guid.TryParse(userIdText, out Guid userId))
                throw new InvalidOperationException(
                    "Supabase returned an invalid user ID.");

            _accessToken = GetJsonString(root, "access_token");

            if (string.IsNullOrWhiteSpace(_accessToken))
                throw new InvalidOperationException(
                    "Supabase did not return an access token.");

            authUser.TryGetProperty("user_metadata", out JsonElement metadata);

            return new User
            {
                UserId = userId,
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

