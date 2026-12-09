using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

public partial class MisReservasViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    IDispatcherTimer? _sondeo;
    bool _enCurso;
    int _epoch; // sube con cada cancelación o refresco manual: una respuesta de sondeo anterior se descarta
    readonly Dictionary<string, string> _clavesCancelacion = new(); // una Idempotency-Key por intención de cancelar

    public ObservableCollection<ReservaModel> Reservas { get; } = new();

    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool cargando = true;
    [ObservableProperty] private string mensajeVacio = "Cargando…";
    [ObservableProperty] private string? aviso;
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool sinSesion;

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try { _epoch++; await CargarAsync(silencioso: false); }
        finally { IsRefreshing = false; }
    }

    async Task CargarAsync(bool silencioso)
    {
        SinSesion = !sesion.HaySesion;
        if (SinSesion) { Reservas.Clear(); MensajeVacio = "Ingresa para ver tus reservas."; Cargando = false; return; }
        if (_enCurso) return;
        _enCurso = true;
        var epoch = _epoch;
        try
        {
            var lista = await api.MisReservasAsync();
            if (epoch != _epoch) return; // una cancelación o un refresco posterior ya actualizó la lista
            Sincronizar.Aplicar(Reservas, lista, r => r.Id,
                r => $"{r.Estado}|{r.Codigo}|{r.Total}|{r.FechaServicio}|{r.FechaDevolucion}|{r.PuedeCancelar}");
            MensajeVacio = "Aún no tienes reservas. Cuando reserves un auto aparecerá aquí.";
        }
        catch (ApiException e)
        {
            if (!silencioso) { Reservas.Clear(); MensajeVacio = $"No se pudieron cargar tus reservas. {e.Message}"; }
        }
        finally { _enCurso = false; Cargando = false; }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task CancelarAsync(ReservaModel? reserva)
    {
        if (reserva is null || !reserva.PuedeCancelar) return;
        Error = null; Aviso = null;
        var confirmar = await Shell.Current.DisplayAlertAsync("¿Cancelar la reserva?",
            $"{reserva.Vehiculo} · {reserva.Codigo}\nSe reembolsa el 100 % si faltan al menos 24 h para la recogida.", "Sí, cancelar", "Conservar");
        if (!confirmar) return;

        if (!_clavesCancelacion.TryGetValue(reserva.Id, out var clave)) _clavesCancelacion[reserva.Id] = clave = Guid.NewGuid().ToString();
        try
        {
            var res = await api.CancelarReservaAsync(reserva.Id, clave);
            _clavesCancelacion.Remove(reserva.Id); // éxito: la próxima cancelación sería otra intención
            _epoch++; // cualquier sondeo en vuelo es anterior a esta acción
            reserva.Estado = "CANCELLED"; // la tarjeta cambia al instante...
            var reembolso = res.ValueKind == System.Text.Json.JsonValueKind.Object && res.TryGetProperty("refund", out var r) ? r : default;
            var mensaje = JsonCampos.Texto(reembolso, "message");
            Aviso = mensaje ?? "Reserva cancelada.";
            await CargarAsync(silencioso: true); // ...y se recarga lo que el servidor registró
        }
        catch (ApiException e)
        {
            // El backend tiene la última palabra (p. ej. 409 fuera de plazo): se muestra su mensaje.
            if (e.Status is >= 400 and < 500) _clavesCancelacion.Remove(reserva.Id);
            Error = e.Message;
            await CargarAsync(silencioso: true);
        }
    }

    [RelayCommand]
    private Task VerVoucherAsync(ReservaModel? reserva) =>
        reserva is null ? Task.CompletedTask
            : Shell.Current.GoToAsync("voucher", new Dictionary<string, object> { ["reserva"] = reserva });

    [RelayCommand]
    private Task IngresarAsync() => Shell.Current.GoToAsync("login");

    /// <summary>Llamar desde OnAppearing de la página: carga y arranca el sondeo de 12 s.</summary>
    public async Task IniciarAsync(IDispatcher dispatcher)
    {
        await CargarAsync(silencioso: false);
        _sondeo ??= dispatcher.CreateTimer();
        _sondeo.Interval = TimeSpan.FromSeconds(12);
        _sondeo.Tick -= OnTick;
        _sondeo.Tick += OnTick;
        _sondeo.Start();
    }

    /// <summary>Llamar desde OnDisappearing: sin esto sigue llamando a la API.</summary>
    public void Detener() => _sondeo?.Stop();

    async void OnTick(object? sender, EventArgs e) => await CargarAsync(silencioso: true);
}
