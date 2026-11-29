using CommunityToolkit.Mvvm.ComponentModel;

namespace SocioMobileApp.Services;

/// <summary>Sesión del cliente (token en SecureStorage) y la reserva en curso que viaja entre pantallas.</summary>
public partial class SesionService : ObservableObject
{
    const string ClaveToken = "rodadoec_token";
    const string ClavePerfil = "rodadoec_perfil";

    public string? Token { get; private set; }
    public string Nombre { get; private set; } = "";
    public string Apellido { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Telefono { get; private set; } = "";
    public bool HaySesion => !string.IsNullOrEmpty(Token);

    // ---- Reserva en curso (se limpia al terminar o al cambiar la búsqueda) ----
    public string SearchToken { get; set; } = "";
    public Models.ServicioModel? Seleccionado { get; set; }
    public PrevisualizacionModel? Previsualizacion { get; set; }

    public async Task CargarAsync()
    {
        try
        {
            Token = await SecureStorage.Default.GetAsync(ClaveToken);
            var perfil = await SecureStorage.Default.GetAsync(ClavePerfil);
            if (perfil is not null)
            {
                var p = perfil.Split('\u001f');
                if (p.Length == 4) (Nombre, Apellido, Email, Telefono) = (p[0], p[1], p[2], p[3]);
            }
        }
        catch { /* el almacén seguro puede no estar disponible: se sigue sin sesión */ }
    }

    public async Task GuardarAsync(string token, string nombre, string apellido, string email, string telefono)
    {
        (Token, Nombre, Apellido, Email, Telefono) = (token, nombre, apellido, email, telefono);
        try
        {
            await SecureStorage.Default.SetAsync(ClaveToken, token);
            await SecureStorage.Default.SetAsync(ClavePerfil, string.Join('\u001f', nombre, apellido, email, telefono));
        }
        catch { /* no crítico */ }
        OnPropertyChanged(nameof(HaySesion));
    }

    public Task CerrarAsync()
    {
        Token = null;
        (Nombre, Apellido, Email, Telefono) = ("", "", "", "");
        try { SecureStorage.Default.Remove(ClaveToken); SecureStorage.Default.Remove(ClavePerfil); } catch { }
        OnPropertyChanged(nameof(HaySesion));
        return Task.CompletedTask;
    }
}
