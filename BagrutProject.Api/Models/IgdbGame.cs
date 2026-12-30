using System.Text.Json.Serialization;

namespace BagrutProject.Api.Models;

public class IgdbGame
{
    [JsonPropertyName("id")]
    public int IgdbId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("cover")]
    public IgdbCover? Cover { get; set; }

    [JsonPropertyName("first_release_date")]
    public long? FirstReleaseDate { get; set; }

    [JsonPropertyName("genres")]
    public List<IgdbGenre>? Genres { get; set; }

    [JsonPropertyName("platforms")]
    public List<IgdbPlatform>? Platforms { get; set; }

    // IGDB game relationships. These values are IGDB game IDs.
    [JsonPropertyName("ports")]
    public List<int>? Ports { get; set; }

    [JsonPropertyName("remakes")]
    public List<int>? Remakes { get; set; }

    [JsonPropertyName("remasters")]
    public List<int>? Remasters { get; set; }

    [JsonPropertyName("version_parent")]
    public int? VersionParent { get; set; }
}

public class IgdbCover
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

public class IgdbGenre
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class IgdbPlatform
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}