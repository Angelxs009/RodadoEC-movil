using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

public partial class ConfirmacionViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    // La clave identifica UNA intención de compra: se genera al abrir la confirmación y se REUTILIZA si el usuario reintenta
    // tras un timeout o un error de red (el backend devuelve la misma reserva). Se renueva tras el éxito o si cambian los datos.
    string _idempotencyKey = Guid.NewGuid().ToString();
    string? _referenciaPago; // si el cobro ya se aprobó y falló la creación, el reintento no cobra otra vez
    string? _previewDelPago;

    [ObservableProperty] private string nombre = "";
    [ObservableProperty] private string apellido = "";
    [ObservableProperty] private string email = "";
    [ObservableProperty] private string telefono = "";
    [ObservableProperty] private string titular = "";
    [ObservableProperty] private string numeroTarjeta = "";
    [ObservableProperty] private string vencimiento = "";
    [ObservableProperty] private string cvv = "";
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool ocupado;

    public ServicioModel? Servicio => sesion.Seleccionado;
    public PrevisualizacionModel? Resumen => sesion.Previsualizacion;
    public string TituloAuto => Servicio?.Titulo ?? "Reserva";
    public string TextoBoton => Ocupado ? "Procesando el pago…" : $"Pagar {Resumen?.TotalTexto}";

    partial void OnOcupadoChanged(bool value) => OnPropertyChanged(nameof(TextoBoton));

    // Vista previa de la tarjeta: se actualiza mientras el usuario escribe.
    public string NumeroVista
    {
        get
        {
            var d = new string(NumeroTarjeta.Where(char.IsDigit).Take(16).ToArray()).PadRight(16, '•');
            return string.Join(' ', Enumerable.Range(0, 4).Select(i => d.Substring(i * 4, 4)));
        }
    }
    public string TitularVista => string.IsNullOrWhiteSpace(Titular) ? "NOMBRE DEL TITULAR" : Titular.Trim().ToUpperInvariant();
    public string VenceVista => string.IsNullOrWhiteSpace(Vencimiento) ? "MM/AA" : Vencimiento;

    partial void OnNumeroTarjetaChanged(string value) => OnPropertyChanged(nameof(NumeroVista));
    partial void OnTitularChanged(string value) => OnPropertyChanged(nameof(TitularVista));
    partial void OnVencimientoChanged(string value) => OnPropertyChanged(nameof(VenceVista));

    /// <summary>Llamar desde OnAppearing de la página: precarga los datos del conductor desde la cuenta.</summary>
    public void Preparar()
    {
        if (string.IsNullOrEmpty(Nombre)) Nombre = sesion.Nombre;
        if (string.IsNullOrEmpty(Apellido)) Apellido = sesion.Apellido;
        if (string.IsNullOrEmpty(Email)) Email = sesion.Email;
        if (string.IsNullOrEmpty(Telefono)) Telefono = sesion.Telefono;
        OnPropertyChanged(nameof(Servicio));
        OnPropertyChanged(nameof(Resumen));
        OnPropertyChanged(nameof(TituloAuto));
        OnPropertyChanged(nameof(TextoBoton));
    }

    [RelayCommand]
    private void UsarTarjetaDePrueba()
    {
        // Tarjeta de prueba de la pasarela simulada del nodo (aprobada).
        Titular = string.IsNullOrWhiteSpace(Titular) ? $"{Nombre} {Apellido}".Trim() : Titular;
        NumeroTarjeta = "4242 4242 4242 4242";
        Vencimiento = "12/30";
        Cvv = "123";
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task PagarAsync()
    {
        Error = null;
        var prev = sesion.Previsualizacion;
        if (prev is null) { Error = "No hay una reserva en curso. Vuelve al catálogo."; return; }
        if (new[] { Nombre, Apellido, Email, Telefono, Titular, NumeroTarjeta, Vencimiento, Cvv }.Any(string.IsNullOrWhiteSpace))
        { Error = "Completa los datos del conductor y de la tarjeta."; return; }
        var partes = Vencimiento.Split('/');
        if (partes.Length != 2 || !int.TryParse(partes[0], out var mes) || !int.TryParse(partes[1], out var aa))
        { Error = "El vencimiento debe tener el formato MM/AA."; return; }

        Ocupado = true;
        try
        {
            if (_referenciaPago is null || _previewDelPago != prev.Id)
            {
                _referenciaPago = await api.PagarAsync(prev.Id, Titular.Trim(), NumeroTarjeta.Replace(" ", ""), mes, 2000 + aa, Cvv.Trim());
                _previewDelPago = prev.Id;
            }
            var reserva = await api.CrearReservaAsync(prev.Id, _referenciaPago, Nombre.Trim(), Apellido.Trim(), Email.Trim(), Telefono.Trim(), _idempotencyKey);

            // Éxito: la siguiente compra es otra intención.
            _idempotencyKey = Guid.NewGuid().ToString();
            _referenciaPago = null;
            sesion.Previsualizacion = null;
            await Shell.Current.GoToAsync("voucher", new Dictionary<string, object> { ["reserva"] = reserva });
        }
        catch (ApiException e)
        {
            // Si el servidor ya rechazó el pago o la reserva, el reintento debe empezar limpio; si fue un corte de red, se conserva la clave.
            if (e.Status is >= 400 and < 500) { _referenciaPago = null; _idempotencyKey = Guid.NewGuid().ToString(); }
            Error = e.Status == 0 ? $"{e.Message} Reintenta: no se duplicará tu reserva." : e.Message;
        }
        finally { Ocupado = false; }
    }
}
