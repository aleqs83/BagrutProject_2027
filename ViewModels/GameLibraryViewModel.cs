using System.Collections.ObjectModel;
using BagrutProject_2027.Models;
using BagrutProject_2027.Services;
using BagrutProject_2027.Views;
using Microsoft.Maui.Controls;

namespace BagrutProject_2027.ViewModels
{
    public class GameLibraryViewModel : BaseViewModel
    {
        // All games in the library.
        public ObservableCollection<Game> Games =>
            DataRepo.Games;

        // Controls whether the dropdown menu is visible.
        private bool isMenuOpen;

        public bool IsMenuOpen
        {
            get => isMenuOpen;
            set => SetProperty(ref isMenuOpen, value);
        }

        // Commands.
        public Command<Game> AddToWishlistCommand { get; }
        public Command<Game> OpenGameDetailsCommand { get; }
        public Command ToggleMenuCommand { get; }
        public Command OpenWishlistCommand { get; }
        public Command LogoutCommand { get; }

        public GameLibraryViewModel()
        {
            AddToWishlistCommand =
                new Command<Game>(async game => await AddGameToWishlistAsync(game));

            OpenGameDetailsCommand =
                new Command<Game>(async game => await OpenGameDetailsAsync(game));

            ToggleMenuCommand =
                new Command(ToggleMenu);

            OpenWishlistCommand =
                new Command(async () => await OpenWishlistAsync());

            LogoutCommand =
                new Command(async () => await LogoutAsync());

        }

        // Adds the selected game.
        private async Task AddGameToWishlistAsync(Game game)
        {
            if (game == null)
                return;

            if (DataRepo.CurrentUser == null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Login required",
                    "Please log in before adding games to your wishlist.",
                    "OK");

                return;
            }

            try
            {
                await DataRepo.AddToWishlistAsync(game);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Wishlist error",
                    ex.Message,
                    "OK");
            }
        }
        private async Task OpenGameDetailsAsync(Game game)
        {
            if (game == null)
                return;

            await Shell.Current.GoToAsync(
                nameof(GameDetailsPage),
                new Dictionary<string, object>
                {
            { "SelectedGame", game }
                });
        }

        // Opens and closes the dropdown.
        private void ToggleMenu()
        {
            IsMenuOpen = !IsMenuOpen;
        }

        // Navigates to Wishlist.
        private async Task OpenWishlistAsync()
        {
            IsMenuOpen = false;

            await Shell.Current.GoToAsync(
                nameof(WishlistPage));
        }

        // Logs out and returns to login.
        private async Task LogoutAsync()
        {
            IsMenuOpen = false;

            DataRepo.Logout();

            await Shell.Current.GoToAsync("//LoginPage");
        }
    }
}