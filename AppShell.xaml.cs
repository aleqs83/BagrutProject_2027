using BagrutProject_2027.Views;

namespace BagrutProject_2027
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(
            nameof(WishlistPage),
            typeof(WishlistPage));

            Routing.RegisterRoute(
                nameof(GameDetailsPage),
                typeof(GameDetailsPage));
        }
    }
}
