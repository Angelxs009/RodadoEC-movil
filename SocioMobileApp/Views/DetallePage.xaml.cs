using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class DetallePage : ContentPage
{
    public DetallePage(DetalleViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
