using BagrutProject_2027.ViewModels;

namespace BagrutProject_2027.Views;

public partial class WishlistPage : ContentPage
{
	public WishlistPage()
	{
		InitializeComponent();

        BindingContext = new WishlistViewModel();
    }
}