using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

public partial class ExtraOpcion(string id, string nombre, string precio, string icono) : ObservableObject
{
    public string Id { get; } = id;
    public string Icono { get; } = icono;
    public string Nombre { get; } = nombre;
    public string Precio { get; } = precio;
    [ObservableProperty] private bool seleccionado;

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Alternar() => Seleccionado = !Seleccionado;
}

[QueryProperty(nameof(Servicio), "servicio")]
public partial class DetalleViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    // Extras que acepta el contrato del nodo (GPS, silla de bebé y conductor adicional).
    public ObservableCollection<ExtraOpcion> Extras { get; } =
    [
        new("GPS", "GPS", "5 USD por día", "i_gps_o"),
        new("SILLA_BEBE", "Silla de bebé", "5 USD por día", "i_baby_o"),
        new("CONDUCTOR_ADICIONAL", "Conductor adicional", "5 USD por día", "i_users_o"),
    ];

    [ObservableProperty] private ServicioModel? servicio;
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool ocupado;

    [RelayCommand(AllowConcurrentExecutions = false)] // el botón se deshabilita mientras corre: sin doble toque
    private async Task ContinuarAsync()
    {
        Error = null;
        if (Servicio is null) return;
        if (!Servicio.Reservable) { Error = Servicio.Distintivo ?? "Este auto no está disponible."; return; }
        if (!sesion.HaySesion)
        {
            // La reserva queda ligada a la cuenta del cliente; al volver del login se toca "Continuar" otra vez.
            await Shell.Current.GoToAsync("login");
            return;
        }

        Ocupado = true;
        try
        {
            var elegidos = Extras.Where(e => e.Seleccionado).Select(e => e.Id).ToList();
            sesion.Previsualizacion = await api.BloquearYPrevisualizarAsync(Servicio.Id, sesion.SearchToken, elegidos);
            sesion.Seleccionado = Servicio;
            await Shell.Current.GoToAsync("confirmacion");
        }
        catch (ApiException e) { Error = e.Message; }
        finally { Ocupado = false; }
    }
}
