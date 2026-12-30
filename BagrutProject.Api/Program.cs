
using BagrutProject.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();

builder.Services.AddSingleton<IgdbService>();

builder.Services.AddHttpClient<SupabaseGameSyncService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Keep the synchronization endpoint available only locally
// while we are developing and testing it.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapPost(
        "/api/games/sync",
        async (string? search, SupabaseGameSyncService syncService) =>
        {
            try
            {
                var result = await syncService.SyncGamesAsync(search);

                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(
                    detail: ex.Message,
                    title: "Game synchronization failed.");
            }
        });
}

app.MapGet(
    "/api/games",
    async (string? search, IgdbService igdb) =>
    {
        try
        {
            var games = await igdb.GetGamesAsync(search);
            return Results.Json(games);
        }
        catch (HttpRequestException)
        {
            return Results.Problem(
                "Could not retrieve games from IGDB.");
        }
    });

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
