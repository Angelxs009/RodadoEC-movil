using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

public partial class LoginViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(TextoBoton), nameof(TextoCambio))] private bool registro;
    [ObservableProperty] private string email = "";
    [ObservableProperty] private string password = "";
    [ObservableProperty] private string nombre = "";
    [ObservableProperty] private string apellido = "";
    [ObservableProperty] private string telefono = "";
    [ObservableProperty] private string? error;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(TextoBoton))] private bool ocupado;

    public string TextoBoton => Ocupado ? "Un momento…" : Registro ? "Crear cuenta" : "Ingresar";
    public string TextoCambio => Registro ? "¿Ya tienes cuenta? Ingresa" : "¿No tienes cuenta? Crea una";

    [RelayCommand]
    private void CambiarModo() { Registro = !Registro; Error = null; }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task EnviarAsync()
    {
        Error = null;
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password)) { Error = "Escribe tu correo y tu contraseña."; return; }
        if (Registro && (string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Apellido))) { Error = "Escribe tu nombre y apellido."; return; }
        if (Registro && Password.Length < 8) { Error = "La contraseña debe tener al menos 8 caracteres."; return; }

        Ocupado = true;
        try
        {
            if (Registro) await api.RegistrarseAsync(Email.Trim(), Password, Nombre.Trim(), Apellido.Trim(), Telefono);
            else await api.IniciarSesionAsync(Email.Trim(), Password);
            Password = "";
            await Shell.Current.GoToAsync(".."); // vuelve a donde estaba (detalle o mis reservas)
        }
        catch (ApiException e) { Error = e.Message; }
        finally { Ocupado = false; }
    }
}
