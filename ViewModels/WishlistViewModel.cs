using System.Collections.ObjectModel;
using BagrutProject_2027.Models;
using BagrutProject_2027.Services;
using Microsoft.Maui.Controls;

namespace BagrutProject_2027.ViewModels
{
    public class WishlistViewModel : BaseViewModel
    {
        // The current user's Wishlist.
        public ObservableCollection<Game> Wishlist =>
            DataRepo.Wishlist;

        public Command<Game> RemoveFromWishlistCommand { get; }

        public WishlistViewModel()
        {
            RemoveFromWishlistCommand =
                new Command<Game>(async game => await RemoveGameAsync(game));
        }

        private async Task RemoveGameAsync(Game game)
        {
            if (game == null)
                return;

            try
            {
                await DataRepo.RemoveFromWishlistAsync(game);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlertAsync("Wishlist error", ex.Message,"OK");
            }
        }
    }
}
