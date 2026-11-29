using System.Text.Json;
using System.Text.Json.Serialization;

namespace SocioMobileApp.Models;

/// <summary>Un auto del catálogo. Todos los campos de la API entran como JsonElement: un cambio de tipo no rompe la lista.</summary>
public class ServicioModel
{
    /// <summary>Las fotos del catálogo son rutas relativas (/cars/veh-006.jpg) que sirve el sitio web.</summary>
    public const string SitioWeb = "https://rodado-ec.vercel.app";

    [JsonExtensionData]
    public Dictionary<string, JsonElement> Campos { get; set; } = new();

    // ---- Datos que agrega la app a partir de la búsqueda (no vienen de /details) ----
    [JsonIgnore] public double? PrecioTotal { get; set; }
    [JsonIgnore] public bool Disponible { get; set; } = true;
    [JsonIgnore] public int EdadMinima { get; set; }
    [JsonIgnore] public string? Agencia { get; set; }

    public string Id => JsonCampos.Texto(Campos, "id", "_id", "auto_id", "vehicle_id", "vehiculo_id") ?? "";

    public string Titulo
    {
        get
        {
            var marca = JsonCampos.Texto(Campos, "make", "marca");
            var modelo = JsonCampos.Texto(Campos, "model", "modelo");
            if (marca is not null || modelo is not null) return $"{marca} {modelo}".Trim();
            return JsonCampos.Texto(Campos, "nombre", "name", "titulo", "title", "vehiculo") ?? "Auto sin nombre";
        }
    }

    // Precio: el total del período calculado por la búsqueda. null = "Precio no disponible" (no se inventa).
    public double? Precio => PrecioTotal is > 0 ? PrecioTotal : null;
    public string PrecioTexto => Precio is double p ? $"US$ {p:0.00}" : "Precio no disponible";

    public int? Asientos => JsonCampos.Numero(Campos, "seats", "asientos") is double d ? (int)d : null;
    public int? Puertas => JsonCampos.Numero(Campos, "doors", "puertas") is double d ? (int)d : null;
    public int? Maletas => JsonCampos.Numero(Campos, "bag_capacity", "maletas") is double d ? (int)d : null;

    public string Caracteristicas
    {
        get
        {
            var partes = new List<string>();
            if (Asientos is int a) partes.Add($"{a} asientos");
            if (Puertas is int p) partes.Add($"{p} puertas");
            if (Maletas is int m) partes.Add($"{m} maletas");
            return string.Join(" · ", partes);
        }
    }

    /// <summary>Estado del auto según la API (AVAILABLE, RESERVED, CLEANING, MAINTENANCE…).</summary>
    public string? EstadoApi => JsonCampos.Texto(Campos, "status", "estado");

    /// <summary>Texto del distintivo, o null si no hay nada que advertir.</summary>
    public string? Distintivo
    {
        get
        {
            if (EstadoApi is "CLEANING" or "EN_LIMPIEZA") return "En inspección técnica";
            if (EstadoApi is "MAINTENANCE" or "EN_MANTENIMIENTO") return "En mantenimiento";
            if (!Disponible) return "Reservado en esas fechas";
            return null;
        }
    }

    public bool Reservable => Disponible && Distintivo is null;
    public string BadgeTexto => Distintivo ?? "Disponible";
    public Color BadgeColor => Reservable ? Color.FromArgb("#17803D") : Color.FromArgb("#B91C1C");
    public Color BadgeFondo => Reservable ? Color.FromArgb("#ECFDF3") : Color.FromArgb("#FEF3F2");

    public string? FotoPrincipal
    {
        get
        {
            var directa = JsonCampos.Texto(Campos, "image_url", "foto_url", "imagen_url", "imagen", "image");
            if (directa is null && Campos.TryGetValue("photos", out var f) && f.ValueKind == JsonValueKind.Array && f.GetArrayLength() > 0)
            {
                var primera = f[0];
                directa = primera.ValueKind == JsonValueKind.String ? primera.GetString()
                    : primera.ValueKind == JsonValueKind.Object && primera.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
            }
            if (string.IsNullOrWhiteSpace(directa)) return null;
            if (directa.StartsWith("http")) return directa;
            return directa.StartsWith('/') ? SitioWeb + directa : null;
        }
    }

    public bool TieneFoto => FotoPrincipal is not null;
    public bool SinFoto => FotoPrincipal is null;
}
