using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel;

namespace BagrutProject_2027.Models
{
    public class Game : INotifyPropertyChanged
    {

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }

        // Indicates whether the game is in the Wishlist.
        private bool isInWishlist;

        public bool IsInWishlist
        {
            get
            {
                return isInWishlist;
            }
            set
            {
                if (isInWishlist == value)
                    return;

                isInWishlist = value;

                OnPropertyChanged(nameof(IsInWishlist));
            }
        }

        public int GameId{ get; set; }
        public string? Title { get; set; }
        public string? genre { get; set; }
        public List<GameConsole>? GameConsoles{  get; set; }
        public string? releaseDate {  get; set; }
        public string?  CoverImageURL {  get; set; }
    }
}
