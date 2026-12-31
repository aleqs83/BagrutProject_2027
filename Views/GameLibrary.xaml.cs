using BagrutProject_2027.Models;
using BagrutProject_2027.Services;
using BagrutProject_2027.ViewModels;
namespace BagrutProject_2027.Views;

public partial class GameLibrary : ContentPage
{
	
    public GameLibrary()
	{
		InitializeComponent();
        // Connect the page to the games stored in DataRepo.
        BindingContext = new GameLibraryViewModel();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await DataRepo.LoadGamesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Loading Error", ex.Message, "OK");
        }
    }

}
