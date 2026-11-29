using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class ConfirmacionPage : ContentPage
{
    readonly ConfirmacionViewModel _vm;

    public ConfirmacionPage(ConfirmacionViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.Preparar();
    }
}
