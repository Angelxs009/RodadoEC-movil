using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SocioMobileApp.Models;

/// <summary>Reserva del cliente. Se arma desde GET /me/orders, GET /orders/{id} o POST /orders/create sin lanzar por campos faltantes.</summary>
public partial class ReservaModel : ObservableObject
{
    public string Id { get; init; } = "";
    public string Codigo { get; init; } = "";
    public string Vehiculo { get; init; } = "Auto";
    public string? Foto { get; init; }
    public double? Total { get; init; }
    public string Moneda { get; init; } = "USD";
    public DateTime? FechaServicio { get; init; }
    public DateTime? FechaDevolucion { get; init; }
    public string Extras { get; init; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeCancelar), nameof(EstadoTexto), nameof(EstadoColor), nameof(EstadoFondo), nameof(Mensaje))]
    private string estado = "";

    /// <summary>
    /// Refleja la regla del backend (24 h) solo para no ofrecer un botón que fallará; el backend tiene la última palabra.
    /// Solo se puede cancelar una reserva CONFIRMED: ENTREGADO, COMPLETADA y CANCELLED ocultan el botón.
    /// </summary>
    public bool PuedeCancelar => Estado == "CONFIRMED" && (FechaServicio is null || (FechaServicio.Value - DateTime.Now).TotalHours >= 24);

    public string Mensaje => Estado switch
    {
        "CONFIRMED" when !PuedeCancelar => "Faltan menos de 24 h: ya no se puede cancelar.",
        "ENTREGADO" => "Vehículo entregado. Alquiler en curso (no cancelable).",
        "COMPLETADA" => "Alquiler completado.",
        "CANCELLED" => "Reserva cancelada.",
        _ => "",
    };

    public string EstadoTexto => Estado switch
    {
        "CONFIRMED" => "Confirmada",
        "CANCELLED" => "Cancelada",
        "ENTREGADO" => "Entregado",
        "COMPLETADA" => "Completada",
        "" => "—",
        _ => Estado,
    };

    public Color EstadoColor => Estado switch
    {
        "CONFIRMED" => Color.FromArgb("#17803D"),
        "CANCELLED" => Color.FromArgb("#B91C1C"),
        "ENTREGADO" => Color.FromArgb("#1D4ED8"),
        "COMPLETADA" => Color.FromArgb("#4A4A44"),
        _ => Color.FromArgb("#B45309"),
    };

    public Color EstadoFondo => Estado switch
    {
        "CONFIRMED" => Color.FromArgb("#ECFDF3"),
        "CANCELLED" => Color.FromArgb("#FEF3F2"),
        "ENTREGADO" => Color.FromArgb("#EFF6FF"),
        "COMPLETADA" => Color.FromArgb("#EEEEEC"),
        _ => Color.FromArgb("#FFFAEB"),
    };

    public string TotalTexto => Total is double t ? $"{t:0.00} {Moneda}" : "Total no disponible";
    public string RecogidaTexto => Formato(FechaServicio);
    public string DevolucionTexto => Formato(FechaDevolucion);
    public string FotoOMarcador => Foto ?? "";
    public bool TieneFoto => Foto is not null;

    static string Formato(DateTime? d) => d is null ? "—" : d.Value.ToString("dd MMM yyyy · HH:mm", new CultureInfo("es-EC"));

    /// <summary>Contenido del QR: el código real que devolvió el backend.</summary>
    public string ContenidoQr => $"BOOKING-RESERVA:{Codigo}";

    public static ReservaModel Desde(JsonElement el)
    {
        var id = JsonCampos.Texto(el, "id", "order_id", "_id") ?? "";
        var ruta = el.ValueKind == JsonValueKind.Object && el.TryGetProperty("route_details", out var r) ? r : default;

        var veh = el.ValueKind == JsonValueKind.Object && el.TryGetProperty("vehicle_details", out var v) ? v : default;
        var nombre = $"{JsonCampos.Texto(veh, "make")} {JsonCampos.Texto(veh, "model")}".Trim();
        var foto = JsonCampos.Texto(veh, "image_url");
        if (foto is not null && foto.StartsWith('/')) foto = ServicioModel.SitioWeb + foto;
        if (foto is not null && !foto.StartsWith("http")) foto = null;

        var extras = el.ValueKind == JsonValueKind.Object && el.TryGetProperty("extras", out var ex) && ex.ValueKind == JsonValueKind.Array
            ? string.Join(", ", ex.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()))
            : "";

        return new ReservaModel
        {
            Id = id,
            Codigo = JsonCampos.Texto(el, "locator", "codigo", "pnr") ?? id,
            Vehiculo = string.IsNullOrWhiteSpace(nombre) ? "Auto" : nombre,
            Foto = foto,
            Total = JsonCampos.Numero(el, "total_price", "total"),
            Moneda = JsonCampos.Texto(el, "currency", "moneda") ?? "USD",
            FechaServicio = Fecha(ruta, "pickup"),
            FechaDevolucion = Fecha(ruta, "dropoff"),
            Extras = extras,
            Estado = JsonCampos.Texto(el, "status", "estado") ?? "",
        };
    }

    static DateTime? Fecha(JsonElement ruta, string punto)
    {
        if (ruta.ValueKind != JsonValueKind.Object || !ruta.TryGetProperty(punto, out var p)) return null;
        var texto = JsonCampos.Texto(p, "datetime");
        return DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.LocalDateTime : null;
    }
}
