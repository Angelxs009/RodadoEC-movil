using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

public partial class CatalogoViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    public static readonly string[] Ciudades = ["Quito", "Guayaquil", "Cuenca"];

    IDispatcherTimer? _sondeo;
    bool _enCurso;
    bool _hayBusqueda;
    bool _visible;
    int _epoch; // descarta respuestas de sondeo que empezaron antes de una acción del usuario

    public ObservableCollection<ServicioModel> Servicios { get; } = new();
    public IReadOnlyList<string> ListaCiudades => Ciudades;

    [ObservableProperty] private string ciudadSeleccionada = Ciudades[0];
    [ObservableProperty] private DateTime fechaRecogida = DateTime.Today.AddDays(2);
    [ObservableProperty] private TimeSpan horaRecogida = TimeSpan.FromHours(10);
    [ObservableProperty] private DateTime fechaDevolucion = DateTime.Today.AddDays(5);
    [ObservableProperty] private TimeSpan horaDevolucion = TimeSpan.FromHours(10);
    [ObservableProperty] private string edadTexto = "30";

    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool cargando;
    [ObservableProperty] private string mensajeVacio = "Elige ciudad y fechas, y toca Buscar autos.";
    [ObservableProperty] private string? error;
    [ObservableProperty] private string resumen = "";
    [ObservableProperty] private bool tieneResultados;

    public DateTime MinimoFecha => DateTime.Today;

    DateTime Recogida => FechaRecogida.Date + HoraRecogida;
    DateTime Devolucion => FechaDevolucion.Date + HoraDevolucion;

    string? Validar()
    {
        if (!int.TryParse(EdadTexto, out var edad) || edad < 18 || edad > 99) return "La edad del conductor debe estar entre 18 y 99 años.";
        if (Recogida <= HoraEcuador.Ahora) return "La recogida debe ser en el futuro.";
        if (Devolucion <= Recogida) return "La devolución debe ser posterior a la recogida.";
        return null;
    }

    [RelayCommand]
    private async Task BuscarAsync()
    {
        Error = Validar();
        if (Error is not null) return;
        _epoch++;
        _hayBusqueda = true;
        Cargando = true;
        MensajeVacio = "Buscando autos…";
        await CargarAsync(silencioso: false);
        if (_visible) IniciarSondeo();
    }

    /// <summary>Pull-to-refresh: repite la última búsqueda.</summary>
    [RelayCommand]
    private async Task RefreshCatalogoAsync()
    {
        try
        {
            if (!_hayBusqueda) { await BuscarAsync(); return; }
            _epoch++;
            await CargarAsync(silencioso: false);
        }
        finally { IsRefreshing = false; }
    }

    async Task CargarAsync(bool silencioso)
    {
        if (_enCurso) return; // no solapar peticiones
        _enCurso = true;
        var epoch = _epoch;
        try
        {
            var (token, items) = await api.BuscarAsync(Math.Max(0, Array.IndexOf(Ciudades, CiudadSeleccionada)) + 1, Recogida, Devolucion, int.Parse(EdadTexto)); // ids: 1 Quito, 2 Guayaquil, 3 Cuenca
            if (epoch != _epoch) return; // el usuario hizo otra búsqueda mientras tanto
            sesion.SearchToken = token;
            Sincronizar.Aplicar(Servicios, items, s => s.Id,
                s => $"{s.Titulo}|{s.PrecioTotal}|{s.Disponible}|{s.EstadoApi}|{s.Agencia}|{s.FotoPrincipal}|{s.EdadMinima}");
            MensajeVacio = "No hay autos disponibles para esas fechas. Prueba con otro día u otra ciudad.";
            TieneResultados = items.Count > 0;
            Resumen = $"{items.Count(s => s.Reservable)} disponibles en {CiudadSeleccionada}";
        }
        catch (ApiException e)
        {
            // En el sondeo se conserva lo último real; en una carga explícita se informa.
            if (!silencioso && epoch == _epoch) { Servicios.Clear(); TieneResultados = false; MensajeVacio = $"No se pudo cargar el catálogo. {e.Message}"; }
        }
        finally
        {
            _enCurso = false;
            Cargando = false;
        }
    }

    /// <summary>Llamar desde CatalogoPage.OnAppearing.</summary>
    public void Aparecer()
    {
        _visible = true;
        if (_hayBusqueda) IniciarSondeo();
    }

    /// <summary>Llamar desde CatalogoPage.OnDisappearing: sin esto sigue llamando a la API.</summary>
    public void Desaparecer()
    {
        _visible = false;
        _sondeo?.Stop();
    }

    void IniciarSondeo()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        _sondeo ??= dispatcher.CreateTimer();
        _sondeo.Interval = TimeSpan.FromSeconds(12);
        _sondeo.Tick -= OnTick;
        _sondeo.Tick += OnTick;
        if (!_sondeo.IsRunning) _sondeo.Start();
    }

    async void OnTick(object? sender, EventArgs e)
    {
        if (Validar() is not null) return; // fechas vencidas: se espera a que el usuario las cambie
        await CargarAsync(silencioso: true);
    }

    [RelayCommand]
    private Task VerDetalleAsync(ServicioModel? servicio)
    {
        if (servicio is null) return Task.CompletedTask;
        sesion.Seleccionado = servicio;
        sesion.Previsualizacion = null;
        return Shell.Current.GoToAsync("detalle", new Dictionary<string, object> { ["servicio"] = servicio });
    }

    [RelayCommand]
    private async Task ElegirCiudadAsync()
    {
        var elegida = await Shell.Current.DisplayActionSheetAsync("Ciudad de recogida y entrega", "Cancelar", null, Ciudades);
        if (elegida is not null && Ciudades.Contains(elegida)) CiudadSeleccionada = elegida;
    }

    [RelayCommand]
    private Task IrAMisReservasAsync() => Shell.Current.GoToAsync("misreservas");
}
