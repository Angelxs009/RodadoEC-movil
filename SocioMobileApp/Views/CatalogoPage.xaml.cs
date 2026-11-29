using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class CatalogoPage : ContentPage
{
    readonly CatalogoViewModel _vm;

    public CatalogoPage(CatalogoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ListaCatalogo.SelectedItem = null; // permite volver a tocar el mismo auto al regresar de Detalle
        _vm.Aparecer();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.Desaparecer(); // sin esto el sondeo seguiría llamando a la API con la pantalla cerrada
    }
}
