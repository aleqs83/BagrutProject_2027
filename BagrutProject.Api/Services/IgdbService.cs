using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BagrutProject.Api.Models;

namespace BagrutProject.Api.Services;

public class IgdbService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    private string? _accessToken;
    private DateTimeOffset _tokenExpiry;

    public IgdbService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    private async Task<string> GetAccessTokenAsync()
    {
        if (!string.IsNullOrEmpty(_accessToken) &&
            DateTimeOffset.UtcNow < _tokenExpiry)
        {
            return _accessToken;
        }

        string clientId = _configuration["Twitch:ClientId"]
            ?? throw new InvalidOperationException("Twitch Client ID is missing.");

        string clientSecret = _configuration["Twitch:ClientSecret"]
            ?? throw new InvalidOperationException("Twitch Client Secret is missing.");

        var client = _httpClientFactory.CreateClient();

        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        });

        var response = await client.PostAsync(
            "https://id.twitch.tv/oauth2/token", form);

        response.EnsureSuccessStatusCode();

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        _accessToken = document.RootElement
            .GetProperty("access_token").GetString();

        int expiresIn = document.RootElement
            .GetProperty("expires_in").GetInt32();

        _tokenExpiry = DateTimeOffset.UtcNow.AddSeconds(expiresIn - 60);

        return _accessToken
            ?? throw new InvalidOperationException("Twitch returned no access token.");
    }


    public async Task<List<IgdbGame>> GetGamesAsync(string? search)
    {
        string clientId = _configuration["Twitch:ClientId"]
            ?? throw new InvalidOperationException("Twitch Client ID is missing.");

        string accessToken = await GetAccessTokenAsync();

        const int pageSize = 50;
        const int maxPages = 3;

        var allGames = new List<IgdbGame>();
        var seenGameIds = new HashSet<int>();

        var client = _httpClientFactory.CreateClient();

        for (int page = 0; page < maxPages; page++)
        {
            int offset = page * pageSize;

            string fields =
                "fields id, name, cover.url, platforms.id, platforms.name, " +
                "first_release_date, genres.name, ports, remakes, remasters, version_parent; ";

            // Include main games, remakes, remasters and ports.
            // Exclude DLC, bundles, mods and separate editions.
            string filters =
                "";

            string query;

            if (!string.IsNullOrWhiteSpace(search))
            {
                string safeSearch = search
                    .Replace("\\", "\\\\")
                    .Replace("\"", "\\\"");

                query =
                    $"search \"{safeSearch}\"; " +
                    fields +
                    filters +
                    $"limit {pageSize}; offset {offset};";
            }
            else
            {
                query =
                    fields +
                    filters +
                    "sort rating_count desc; " +
                    $"limit {pageSize}; offset {offset};";
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.igdb.com/v4/games");

            request.Headers.Add("Client-ID", clientId);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            request.Content = new StringContent(
                query, Encoding.UTF8, "text/plain");

            using var response = await client.SendAsync(request);

            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();

            var pageGames = JsonSerializer.Deserialize<List<IgdbGame>>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<IgdbGame>();

            if (pageGames.Count == 0)
                break;

            foreach (var game in pageGames)
            {
                if (seenGameIds.Add(game.IgdbId))
                    allGames.Add(game);
            }

            if (pageGames.Count < pageSize)
                break;
        }

        return allGames;
    }
    public async Task<List<IgdbGame>> GetGamesForSyncAsync(string? search)
    {
        // First, retrieve the games matching the search.
        List<IgdbGame> games = await GetGamesAsync(search);

        // Keep track of the IGDB IDs we already have.
        var knownIds = games
            .Select(game => game.IgdbId)
            .ToHashSet();

        var relatedIds = new HashSet<int>();

        // Collect the IDs of related games.
        foreach (IgdbGame game in games)
        {
            if (game.Ports != null)
                relatedIds.UnionWith(game.Ports);

            if (game.Remakes != null)
                relatedIds.UnionWith(game.Remakes);

            if (game.Remasters != null)
                relatedIds.UnionWith(game.Remasters);

            if (game.VersionParent.HasValue)
                relatedIds.Add(game.VersionParent.Value);
        }

        // Remove games we already retrieved.
        relatedIds.ExceptWith(knownIds);

        // Retrieve related games in batches.
        foreach (int[] idBatch in relatedIds.Chunk(100))
        {
            List<IgdbGame> relatedGames =
                await GetGamesByIdsAsync(idBatch);

            foreach (IgdbGame relatedGame in relatedGames)
            {
                if (knownIds.Add(relatedGame.IgdbId))
                    games.Add(relatedGame);
            }
        }

        return games;
    }


    private async Task<List<IgdbGame>> GetGamesByIdsAsync(int[] ids)
    {
        if (ids.Length == 0)
            return new List<IgdbGame>();

        string clientId = _configuration["Twitch:ClientId"]
            ?? throw new InvalidOperationException("Twitch Client ID is missing.");

        string accessToken = await GetAccessTokenAsync();

        string idList = string.Join(",", ids);

        string idFilter = ids.Length == 1
            ? $"where id = {idList}; "
            : $"where id = ({idList}); ";

        string query =
            "fields id, name, cover.url, platforms.id, platforms.name, " +
            "first_release_date, genres.name, ports, remakes, remasters, version_parent; " +
            idFilter +
            "limit 500;";

        var client = _httpClientFactory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.igdb.com/v4/games");

        request.Headers.Add("Client-ID", clientId);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        request.Content = new StringContent(
            query, Encoding.UTF8, "text/plain");

        using var response = await client.SendAsync(request);

        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<List<IgdbGame>>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<IgdbGame>();
    }

}