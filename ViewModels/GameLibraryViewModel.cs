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
        public Command ToggleMenuCommand { get; }
        public Command OpenWishlistCommand { get; }
        public Command LogoutCommand { get; }

        public GameLibraryViewModel()
        {
            AddToWishlistCommand =
                new Command<Game>(AddGameToWishlist);

            ToggleMenuCommand =
                new Command(ToggleMenu);

            OpenWishlistCommand =
                new Command(async () => await OpenWishlistAsync());

            LogoutCommand =
                new Command(async () => await LogoutAsync());
        }

        // Adds the selected game.
        private void AddGameToWishlist(Game game)
        {
            if (game == null)
                return;

            DataRepo.AddToWishlist(game);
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