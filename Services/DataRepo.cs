using BagrutProject_2027.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace BagrutProject_2027.Services
{
    internal static class DataRepo// this class is used to store the users and their corresponding information
    {
        #region A list of users with their corresponding information
        public static List<User> Users = new List<User>()
        {
            new User { UserId = 1, Name = "admin", Email = "admin@gmail.com",
                       Password = "123456", PName = "Admin", FName = "Test",
                       BirthDate = new DateTime(1990, 1, 1) }
        };

        public static List<User> Users1 = new List<User>()
        {
            new User { UserId = 2, Name = "alex", Email = "alex@gmail.com",
                       Password = "123456", PName = "Alex", FName = "void",
                       BirthDate = new DateTime(2009, 1, 27) }
        };
        public static List<User> Users2 = new List<User>()
        {
            new User { UserId = 3, Name = "yonatan", Email = "yonatan@gmail.com",
                       Password = "123456", PName = "Yonatan", FName = "potato",
                       BirthDate = new DateTime(2009, 1, 3) }
        };
        public static List<User> Users3 = new List<User>()
        {
            new User { UserId = 4, Name = "yair", Email = "yair@gmail.com",
                       Password = "123456", PName = "Yair", FName = "guata",
                       BirthDate = new DateTime(2009 , 10, 4) }
        };
        #region Old commented-out code
        // returns the user if email+password match, otherwise null
        //public static User? Login(string email, string password)// checks if the email and password match a user in the list
        //{
        //    foreach (User u in Users)
        //    {
        //        if (u.Email == email && u.Password == password)
        //            return u;
        //    }
        //    return null;
        //}
        #endregion

        #endregion

        #region A list of games with their corresponding information
        public static ObservableCollection<Game> Games { get; }
           = CreateGames();// this list is used to store the games and their corresponding information

        private static ObservableCollection<Game> CreateGames()// this method is used to create the list of games and their corresponding information
        {
            // Define each platform and its icon once.
            var gamePlatformDict =
                new Dictionary<string, GameConsole>
                {
                    {
                        "nintendo_switch",
                        new GameConsole
                        {
                            GameConsoleName = "Nintendo Switch",
                            GameConsoleIcon = "nintendo_switch.png"
                        }
                    },
                    {
                        "playstation_4",
                        new GameConsole
                        {
                            GameConsoleName = "PlayStation 4",
                            GameConsoleIcon = "playstation_4.png"
                        }
                    },
                    {
                        "xbox_one",
                        new GameConsole
                        {
                            GameConsoleName = "Xbox One",
                            GameConsoleIcon = "xbox_one.png"
                        }
                    },
                    {
                        "pc",
                        new GameConsole
                        {
                            GameConsoleName = "PC",
                            GameConsoleIcon = "pc.png"
                        }
                    },
                    {
                        "mobile",
                        new GameConsole
                        {
                            GameConsoleName = "Mobile",
                            GameConsoleIcon = "mobile.png"
                        }
                    }
                };

            // The five game definitions.
            return new ObservableCollection<Game>
            {
                new Game
                {
                    GameId = 1,
                    Title = "The Legend of Zelda: Breath of the Wild",
                    genre = "Action-adventure",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["nintendo_switch"]
                    },
                    releaseDate = "March 3, 2017",
                    CoverImageURL =
                        "the_legend_of_zelda_breath_of_the_wild.jpg"
                },

                new Game
                {
                    GameId = 2,
                    Title = "Super Mario Odyssey",
                    genre = "Platform",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["nintendo_switch"]
                    },
                    releaseDate = "October 27, 2017",
                    CoverImageURL = "super_mario_odyssey.jpg"
                },

                new Game
                {
                    GameId = 3,
                    Title = "Red Dead Redemption 2",
                    genre = "Action-adventure",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["playstation_4"],
                        gamePlatformDict["xbox_one"],
                        gamePlatformDict["pc"]
                    },
                    releaseDate = "October 26, 2018",
                    CoverImageURL = "red_dead_red_2.jpg"
                },

                new Game
                {
                    GameId = 4,
                    Title = "The Witcher 3: Wild Hunt",
                    genre = "Action role-playing",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["playstation_4"],
                        gamePlatformDict["xbox_one"],
                        gamePlatformDict["pc"]
                    },
                    releaseDate = "May 19, 2015",
                    CoverImageURL = "witcher_3.jpg"
                },

                new Game
                {
                    GameId = 5,
                    Title = "Minecraft",
                    genre = "Sandbox, survival",
                    GameConsoles = new List<GameConsole>
                    {
                        gamePlatformDict["pc"],
                        gamePlatformDict["nintendo_switch"],
                        gamePlatformDict["mobile"]
                    },
                    releaseDate = "November 18, 2011",
                    CoverImageURL = "minecraft_cover.png"
                }
            };
        }
        #endregion

        #region Wishlist

        // The currently logged-in user.
        public static User? CurrentUser { get; private set; }

        // The Wishlist collection.
        public static ObservableCollection<Game> Wishlist { get; }
            = new ObservableCollection<Game>();

        // Called after a successful login.
        public static void SetCurrentUser(User user)
        {
            CurrentUser = user;
            LoadWishlist(user.Email);
        }

        // Each user gets a different storage key.
        private static string GetWishlistKey(string email)
        {
            return "wishlist_" + email.Trim().ToLowerInvariant();
        }

        // Add a games to wishlist.
        // Returns false if the game is already in the Wishlist.
        // and when the user isnt logged in they cannot add games to the wishlist
        public static bool AddToWishlist(Game game)
        {
            if (CurrentUser == null || game == null)
                return false;

            // Prevent duplicates.
            if (Wishlist.Any(g => g.GameId == game.GameId))
                return false;

            Wishlist.Add(game);
            game.IsInWishlist = true;

            SaveWishlist();

            return true;
        }

        // Remove a game.
        public static bool RemoveFromWishlist(Game game)
        {
            if (game == null)
                return false;

            Game? existingGame = Wishlist.FirstOrDefault(
                g => g.GameId == game.GameId);

            if (existingGame == null)
                return false;

            Wishlist.Remove(existingGame);
            existingGame.IsInWishlist = false;
            SaveWishlist();

            return true;
        }

        // Save the Wishlist to the device.
        private static void SaveWishlist()
        {
            if (CurrentUser == null)
                return;

            List<int> gameIds = Wishlist
                .Select(g => g.GameId)
                .ToList();

            string json = JsonSerializer.Serialize(gameIds);

            Preferences.Set(GetWishlistKey(CurrentUser.Email), json);
        }

        // Load a user's saved Wishlist.
        private static void LoadWishlist(string email)
        {
            Wishlist.Clear();

            foreach (Game game in Games)
                game.IsInWishlist = false;

            string key = GetWishlistKey(email);

            string json = Preferences.Get(key, string.Empty);

            if (string.IsNullOrWhiteSpace(json))
                return;

            try
            {
                
                List<int> gameIds = JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>();

                foreach (Game game in Games.Where( g => gameIds.Contains(g.GameId)))
                {
                    Wishlist.Add(game);
                    game.IsInWishlist = true;
                }
            }
            catch (JsonException)
            {
                Preferences.Remove(key);
            }
        }

        // Log out without deleting the saved Wishlist.
        public static void Logout()
        {
            CurrentUser = null;

            foreach (Game game in Wishlist)
                game.IsInWishlist = false;

            Wishlist.Clear();
        }

        #endregion

        #region new way of checking if the email is already registered
        // Search all sample user lists and newly registered users.
        private static IEnumerable<User> AllUsers =>
            Users.Concat(Users1)
                 .Concat(Users2)
                 .Concat(Users3);

        public static User? Login( string email, string password)
        {
            return AllUsers.FirstOrDefault(user =>string.Equals
            ( user.Email,email,StringComparison.OrdinalIgnoreCase) 
            && user.Password == password);
        }

        public static bool EmailExists(string email)
        {
            return AllUsers.Any(user =>
                string.Equals(
                    user.Email,
                    email,
                    StringComparison.OrdinalIgnoreCase));
        }

        public static void Add(User user)
        {
            user.UserId = AllUsers
                .Select(existingUser => existingUser.UserId)
                .DefaultIfEmpty(0)
                .Max() + 1;

            // Newly registered users are added to Users.
            Users.Add(user);
        }
        #endregion

        #region Old commented-out code 
        // true if this email is already registered
        //public static bool EmailExists(string email)// checks if the email is already registered
        //{
        //    foreach (User u in Users)
        //    {
        //        if (u.Email == email)
        //            return true;
        //    }
        //    return false;
        //}

        //public static void Add(User user)// adds a new user to the list of users
        //{
        //    user.UserId = Users.Count + 1;
        //    Users.Add(user);
        //}
        #endregion
    }
}
