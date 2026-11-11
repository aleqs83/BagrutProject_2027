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
                new Command<Game>(RemoveGame);
        }

        private void RemoveGame(Game game)
        {
            if (game == null)
                return;

            DataRepo.RemoveFromWishlist(game);
        }
    }
}
