
using BagrutProject_2027.Models;
using System.Collections.ObjectModel;
using BagrutProject_2027.Services;

namespace BagrutProject_2027.Views;

public partial class GameDetailsPage : ContentPage, IQueryAttributable
{
    public GameDetailsPage()
    {
        InitializeComponent();
    }
    public ObservableCollection<GameRelationship> RelatedGames { get; set; }
    = new ObservableCollection<GameRelationship>();

    public void ApplyQueryAttributes(
    IDictionary<string, object> query)
    {
        if (query.TryGetValue("SelectedGame", out object? value)
            && value is Game game)
        {
            BindingContext = game;

            _ = LoadRelatedGamesAsync(game);
        }
    }
    private async Task LoadRelatedGamesAsync(Game game)
    {
        List<GameRelationship> relationships =
            await DataRepo.GetRelatedGamesAsync(game.GameId);

        RelatedGames.Clear();

        foreach (GameRelationship relationship in relationships)
        {
            RelatedGames.Add(relationship);
        }
    }
}
