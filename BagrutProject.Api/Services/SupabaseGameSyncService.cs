
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BagrutProject.Api.Models;
using System.Net.Http.Json;

namespace BagrutProject.Api.Services;

public class SupabaseGameSyncService
{
    private readonly HttpClient _httpClient;
    private readonly IgdbService _igdbService;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SupabaseGameSyncService(
        HttpClient httpClient,
        IConfiguration configuration,
        IgdbService igdbService)
    {
        _httpClient = httpClient;
        _igdbService = igdbService;

        string url = configuration["Supabase:Url"]
            ?? throw new InvalidOperationException("Supabase URL is missing.");

        string secretKey = configuration["Supabase:SecretKey"]
            ?? throw new InvalidOperationException("Supabase Secret Key is missing.");

        _httpClient.BaseAddress = new Uri(
            url.TrimEnd('/') + "/rest/v1/");

        // New Supabase secret keys belong in the apikey header.
        _httpClient.DefaultRequestHeaders.Add("apikey", secretKey);
    }

    //public async Task<SyncResult> SyncGamesAsync(string? search)
    //{
    //    List<IgdbGame> igdbGames =
    //        await _igdbService.GetGamesAsync(search);

    //    List<PlatformRow> platforms =
    //        await GetPlatformsAsync();

    //    int inserted = 0;
    //    int updated = 0;
    //    int relationshipsAdded = 0;

    //    foreach (IgdbGame game in igdbGames)
    //    {
    //        if (string.IsNullOrWhiteSpace(game.Name))
    //            continue;

    //        (int gameId, bool wasInserted) =
    //            await SaveGameAsync(game);

    //        if (wasInserted)
    //            inserted++;
    //        else
    //            updated++;

    //        if (game.Platforms == null)
    //            continue;

    //        foreach (IgdbPlatform igdbPlatform in game.Platforms)
    //        {
    //            PlatformRow? platform =
    //                await MatchPlatformAsync(igdbPlatform, platforms);

    //            // Ignore platforms that don't have a matching
    //            // platform record in our database yet.
    //            if (platform == null)
    //                continue;

    //            bool added = await AddGamePlatformAsync(
    //                gameId,
    //                platform.Id);

    //            if (added)
    //                relationshipsAdded++;
    //        }
    //    }

    //    return new SyncResult(
    //        igdbGames.Count,
    //        inserted,
    //        updated,
    //        relationshipsAdded);
    //}
    public async Task<SyncResult> SyncGamesAsync(string? search)
    {
        List<IgdbGame> igdbGames =
            await _igdbService.GetGamesForSyncAsync(search);

        List<PlatformRow> platforms =
            await GetPlatformsAsync();

        int inserted = 0;
        int updated = 0;
        int platformRelationshipsAdded = 0;
        int gameRelationshipsAdded = 0;

        // Store the connection between IGDB IDs and Supabase IDs.
        var databaseIdsByIgdbId = new Dictionary<int, int>();

        // First, save all games and their platform relationships.
        foreach (IgdbGame game in igdbGames)
        {
            if (string.IsNullOrWhiteSpace(game.Name))
                continue;

            (int gameId, bool wasInserted) =
                await SaveGameAsync(game);

            databaseIdsByIgdbId[game.IgdbId] = gameId;

            if (wasInserted)
                inserted++;
            else
                updated++;

            if (game.Platforms == null)
                continue;

            foreach (IgdbPlatform igdbPlatform in game.Platforms)
            {
                PlatformRow? platform =
                    await MatchPlatformAsync(igdbPlatform, platforms);

                if (platform == null)
                    continue;

                bool added = await AddGamePlatformAsync(
                    gameId,
                    platform.Id);

                if (added)
                    platformRelationshipsAdded++;
            }
        }

        // Add ports, remakes and remasters.
        var explicitRelationships =
            new HashSet<(int ParentId, int RelatedId)>();

        foreach (IgdbGame game in igdbGames)
        {
            if (!databaseIdsByIgdbId.TryGetValue(
                    game.IgdbId, out int parentDbId))
            {
                continue;
            }

            if (game.Ports != null)
            {
                foreach (int relatedIgdbId in game.Ports)
                {
                    bool added = await TryAddGameRelationshipAsync(
                        relatedIgdbId,
                        parentDbId,
                        "port",
                        databaseIdsByIgdbId);

                    if (added)
                        gameRelationshipsAdded++;

                    if (databaseIdsByIgdbId.ContainsKey(relatedIgdbId))
                        explicitRelationships.Add(
                            (game.IgdbId, relatedIgdbId));
                }
            }

            if (game.Remakes != null)
            {
                foreach (int relatedIgdbId in game.Remakes)
                {
                    bool added = await TryAddGameRelationshipAsync(
                        relatedIgdbId,
                        parentDbId,
                        "remake",
                        databaseIdsByIgdbId);

                    if (added)
                        gameRelationshipsAdded++;

                    if (databaseIdsByIgdbId.ContainsKey(relatedIgdbId))
                        explicitRelationships.Add(
                            (game.IgdbId, relatedIgdbId));
                }
            }

            if (game.Remasters != null)
            {
                foreach (int relatedIgdbId in game.Remasters)
                {
                    bool added = await TryAddGameRelationshipAsync(
                        relatedIgdbId,
                        parentDbId,
                        "remaster",
                        databaseIdsByIgdbId);

                    if (added)
                        gameRelationshipsAdded++;

                    if (databaseIdsByIgdbId.ContainsKey(relatedIgdbId))
                        explicitRelationships.Add(
                            (game.IgdbId, relatedIgdbId));
                }
            }
        }

        // Add other versions using IGDB's version_parent field.
        foreach (IgdbGame game in igdbGames)
        {
            if (!game.VersionParent.HasValue ||
                !databaseIdsByIgdbId.TryGetValue(
                    game.IgdbId, out int relatedDbId) ||
                !databaseIdsByIgdbId.TryGetValue(
                    game.VersionParent.Value, out int parentDbId))
            {
                continue;
            }

            // Don't add a generic version relationship if
            // a port, remake or remaster relationship already exists.
            if (explicitRelationships.Contains(
                    (game.VersionParent.Value, game.IgdbId)))
            {
                continue;
            }

            bool added = await AddGameRelationshipAsync(
                parentDbId,
                relatedDbId,
                "version");

            if (added)
                gameRelationshipsAdded++;
        }

        return new SyncResult(
            igdbGames.Count,
            inserted,
            updated,
            platformRelationshipsAdded,
            gameRelationshipsAdded);
    }

    private async Task<bool> TryAddGameRelationshipAsync(
    int relatedIgdbId,
    int parentDatabaseId,
    string relationshipType,
    Dictionary<int, int> databaseIdsByIgdbId)
    {
        if (!databaseIdsByIgdbId.TryGetValue(
                relatedIgdbId, out int relatedDatabaseId))
        {
            return false;
        }

        return await AddGameRelationshipAsync(
            parentDatabaseId,
            relatedDatabaseId,
            relationshipType);
    }


    private async Task<bool> AddGameRelationshipAsync(
        int parentGameId,
        int relatedGameId,
        string relationshipType)
    {
        const string url =
            "game_relationships?on_conflict=parent_game_id,related_game_id,relationship_type";

        using var request = new HttpRequestMessage(
            HttpMethod.Post, url);

        request.Headers.TryAddWithoutValidation(
            "Prefer",
            "resolution=ignore-duplicates,return=representation");

        request.Content = JsonContent.Create(new
        {
            parent_game_id = parentGameId,
            related_game_id = relatedGameId,
            relationship_type = relationshipType
        });

        using HttpResponseMessage response =
            await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);

        string result = await response.Content.ReadAsStringAsync();

        List<GameRelationshipRow> added =
            JsonSerializer.Deserialize<List<GameRelationshipRow>>(
                result, _jsonOptions) ?? new List<GameRelationshipRow>();

        return added.Count > 0;
    }
    private async Task<(int Id, bool Inserted)> SaveGameAsync(
        IgdbGame game)
    {
        long igdbId = game.IgdbId;

        // First, look for a game with this IGDB ID.
        List<GameRow> matches = await GetAsync<GameRow>(
            $"games?select=id,igdb_id&igdb_id=eq.{igdbId}");

        if (matches.Count > 0)
        {
            int existingId = matches[0].Id;

            await UpdateGameAsync(existingId, game);

            return (existingId, false);
        }

        // If it has no IGDB ID yet, try matching its existing title.
        string encodedTitle = Uri.EscapeDataString(game.Name!);

        matches = await GetAsync<GameRow>(
            $"games?select=id,igdb_id" +
            $"&title=eq.{encodedTitle}&igdb_id=is.null");

        if (matches.Count > 0)
        {
            int existingId = matches[0].Id;

            await UpdateGameAsync(existingId, game);

            return (existingId, false);
        }

        // Otherwise, create a new game.
        var newGame = CreateGameData(game);

        List<GameRow> created = await SendForRowsAsync<GameRow>(
            HttpMethod.Post,
            "games",
            newGame);

        if (created.Count == 0)
        {
            throw new InvalidOperationException(
                $"Supabase did not return the new game ID for {game.Name}.");
        }

        return (created[0].Id, true);
    }

    private async Task UpdateGameAsync(int gameId, IgdbGame game)
    {
        var data = CreateGameData(game);

        await SendAsync(
            HttpMethod.Patch,
            $"games?id=eq.{gameId}",
            data);
    }

    private static object CreateGameData(IgdbGame game)
    {
        string genre = game.Genres == null
            ? "Unknown"
            : string.Join(
                ", ",
                game.Genres
                    .Where(g => !string.IsNullOrWhiteSpace(g.Name))
                    .Select(g => g.Name));

        if (string.IsNullOrWhiteSpace(genre))
            genre = "Unknown";

        string releaseDate = game.FirstReleaseDate.HasValue
            ? DateTimeOffset
                .FromUnixTimeSeconds(game.FirstReleaseDate.Value)
                .UtcDateTime
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : "Unknown";

        string coverUrl = game.Cover?.Url ?? "";

        if (coverUrl.StartsWith("//"))
            coverUrl = "https:" + coverUrl;

        coverUrl = coverUrl.Replace(
            "t_thumb",
            "t_cover_big",
            StringComparison.OrdinalIgnoreCase);

        return new
        {
            igdb_id = game.IgdbId,
            title = game.Name,
            genre,
            release_date = releaseDate,
            cover_image_url = coverUrl
        };
    }

    private async Task<List<PlatformRow>> GetPlatformsAsync()
    {
        return await GetAsync<PlatformRow>(
            "platforms?select=id,name,icon,igdb_id");
    }


    private async Task<PlatformRow?> MatchPlatformAsync(
        IgdbPlatform igdbPlatform,
        List<PlatformRow> platforms)
    {
        // First, match the platform using its IGDB ID.
        PlatformRow? platform = platforms.FirstOrDefault(
            p => p.IgdbId == igdbPlatform.Id);

        if (platform != null)
            return platform;

        // Mobile represents both Android and iOS.
        // These platforms intentionally share one database entry.
        if (string.Equals(
                igdbPlatform.Name,
                "Android",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                igdbPlatform.Name,
                "iOS",
                StringComparison.OrdinalIgnoreCase))
        {
            return platforms.FirstOrDefault(
                p => string.Equals(
                    p.Name,
                    "Mobile",
                    StringComparison.OrdinalIgnoreCase));
        }

        // Ignore platforms that aren't in our database.
        return null;
    }



    private async Task<bool> AddGamePlatformAsync(
        int gameId,
        int platformId)
    {
        string url =
            "game_platforms?on_conflict=game_id,platform_id";

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            url);

        request.Headers.TryAddWithoutValidation(
            "Prefer",
            "resolution=ignore-duplicates,return=representation");

        request.Content = JsonContent.Create(new
        {
            game_id = gameId,
            platform_id = platformId
        });

        using HttpResponseMessage response =
            await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);

        string result = await response.Content.ReadAsStringAsync();

        // Supabase returns the inserted rows.
        // An empty array means the relationship already existed.
        List<GamePlatformRow> added =
            JsonSerializer.Deserialize<List<GamePlatformRow>>(
                result,
                _jsonOptions) ?? new List<GamePlatformRow>();

        return added.Count > 0;
    }


    private async Task<List<T>> GetAsync<T>(string url)
    {
        using HttpResponseMessage response =
            await _httpClient.GetAsync(url);

        await EnsureSuccessAsync(response);

        string json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<List<T>>(
            json,
            _jsonOptions) ?? new List<T>();
    }

    private async Task<List<T>> SendForRowsAsync<T>(
        HttpMethod method,
        string url,
        object data)
    {
        using var request = new HttpRequestMessage(method, url);

        request.Headers.TryAddWithoutValidation(
            "Prefer",
            "return=representation");

        request.Content = JsonContent.Create(data);

        using HttpResponseMessage response =
            await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);

        string json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<List<T>>(
            json,
            _jsonOptions) ?? new List<T>();
    }

    private async Task SendAsync(
        HttpMethod method,
        string url,
        object data)
    {
        using var request = new HttpRequestMessage(method, url);

        request.Content = JsonContent.Create(data);

        using HttpResponseMessage response =
            await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        string error = await response.Content.ReadAsStringAsync();

        throw new HttpRequestException(
            $"Supabase request failed ({(int)response.StatusCode}): {error}");
    }

    private class GameRow
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("igdb_id")]
        public long? IgdbId { get; set; }
    }

    private class PlatformRow
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("icon")]
        public string Icon { get; set; } = "";

        [JsonPropertyName("igdb_id")]
        public long? IgdbId { get; set; }
    }

    private class GamePlatformRow
    {
        [JsonPropertyName("game_id")]
        public int GameId { get; set; }
    }
    private class GameRelationshipRow
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }
    }
}

public record SyncResult(
    int Retrieved,
    int Inserted,
    int Updated,
    int RelationshipsAdded,
    int GameRelationshipsAdded);

