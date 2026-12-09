using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SocioMobileApp.Models;

namespace SocioMobileApp.Services;

public class ApiException(int status, string mensaje) : Exception(mensaje)
{
    public int Status { get; } = status;
}

/// <summary>
/// Cliente HTTP del nodo RodadoEc (Azure). Solo consume rutas que ya existen; no modifica nada del backend.
/// Las cabeceras variables van en cada HttpRequestMessage: nunca en DefaultRequestHeaders (se comparte entre peticiones).
/// </summary>
public class ApiService(SesionService sesion)
{
    // URL HTTPS vigente del nodo. Se usa el contrato /api/v1 (el mismo de la web): /api/v3 exige la X-API-Key privada de Booking,
    // que no puede viajar dentro de un APK.
    public const string BaseUrl = "https://rodadoec-api.azurewebsites.net/api/v1/";
    static readonly TimeSpan TimeoutLectura = TimeSpan.FromSeconds(20);
    static readonly TimeSpan TimeoutReserva = TimeSpan.FromSeconds(45); // reservas, pagos y cancelaciones

    readonly HttpClient _http = new() { BaseAddress = new Uri(BaseUrl), Timeout = Timeout.InfiniteTimeSpan };

    async Task<JsonElement> EnviarAsync(HttpMethod metodo, string ruta, object? cuerpo, string? idempotencyKey, TimeSpan timeout, bool conSesion = false)
    {
        using var req = new HttpRequestMessage(metodo, ruta);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Headers.Add("X-Correlation-Id", Guid.NewGuid().ToString());
        req.Headers.Add("X-Affiliate-Id", "1001");
        if (idempotencyKey is not null) req.Headers.Add("Idempotency-Key", idempotencyKey);
        // El contrato solo exige que exista un Bearer; si hay sesión de cliente se manda el token real.
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token ?? (conSesion ? "" : "dev-token-autos"));
        if (cuerpo is not null)
            req.Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

        using var cts = new CancellationTokenSource(timeout);
        HttpResponseMessage res;
        try
        {
            res = await _http.SendAsync(req, cts.Token);
        }
        catch (OperationCanceledException)
        {
            throw new ApiException(0, "El servidor tardó demasiado en responder.");
        }
        catch (Exception) // en Android un corte llega como WebException o Java.IO.IOException, no solo HttpRequestException
        {
            throw new ApiException(0, "No se pudo conectar con el servidor. Revisa tu conexión.");
        }

        using (res)
        {
            string texto;
            try { texto = await res.Content.ReadAsStringAsync(cts.Token); }
            catch (Exception) { throw new ApiException(0, "La respuesta del servidor llegó incompleta. Inténtalo de nuevo."); }
            JsonElement json = default;
            try { if (!string.IsNullOrWhiteSpace(texto)) json = JsonDocument.Parse(texto).RootElement.Clone(); } catch (JsonException) { }

            if (res.IsSuccessStatusCode) return json;

            if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized && conSesion) await sesion.CerrarAsync();

            // ProblemDetails RFC 7807: { title, detail, status }
            var mensaje = $"Error del servidor (HTTP {(int)res.StatusCode}).";
            if (json.ValueKind == JsonValueKind.Object)
                foreach (var k in new[] { "detail", "message", "title" })
                    if (json.TryGetProperty(k, out var m) && m.ValueKind == JsonValueKind.String) { mensaje = m.GetString()!; break; }
            throw new ApiException((int)res.StatusCode, mensaje);
        }
    }

    // ---------------- Catálogo ----------------

    /// <summary>Resultado de una búsqueda: token de la búsqueda y los autos ya unidos a su ficha. Lanza ApiException.</summary>
    public async Task<(string Token, List<ServicioModel> Items)> BuscarAsync(int ciudadId, DateTime recogida, DateTime devolucion, int edad)
    {
        var busqueda = await EnviarAsync(HttpMethod.Post, "search", new
        {
            booker = new { country = "ec" },
            currency = "USD",
            driver = new { age = edad },
            route = new
            {
                pickup = new { datetime = Iso(recogida), location = new { city_id = ciudadId } },
                dropoff = new { datetime = Iso(devolucion), location = new { city_id = ciudadId } },
            },
        }, null, TimeoutLectura);

        var fichas = await EnviarAsync(HttpMethod.Post, "details", new { }, null, TimeoutLectura);
        var agencias = await AgenciasAsync();

        var porId = new Dictionary<string, ServicioModel>();
        foreach (var el in JsonCampos.Lista(fichas))
        {
            try { if (el.Deserialize<ServicioModel>() is { } s && s.Id != "") porId[s.Id] = s; }
            catch (JsonException) { } // un ítem malformado se omite
        }

        var items = new List<ServicioModel>();
        foreach (var el in JsonCampos.Lista(busqueda))
        {
            var id = JsonCampos.Texto(el, "vehicle_id", "id");
            if (id is null || !porId.TryGetValue(id, out var s)) continue;
            s.PrecioTotal = JsonCampos.Numero(el, "price", "total");
            s.Disponible = !(el.TryGetProperty("available", out var a) && a.ValueKind == JsonValueKind.False);
            s.EdadMinima = (int)(JsonCampos.Numero(el, "min_driver_age") ?? 0);
            var depot = (int)(JsonCampos.Numero(el, "depot_id") ?? 0);
            s.Agencia = agencias.TryGetValue(depot, out var nombre) ? nombre : null;
            items.Add(s);
        }
        var token = JsonCampos.Texto(busqueda, "search_token") ?? "";
        return (token, items.OrderByDescending(x => x.Reservable).ThenBy(x => x.PrecioTotal ?? double.MaxValue).ToList());
    }

    async Task<Dictionary<int, string>> AgenciasAsync()
    {
        var map = new Dictionary<int, string>();
        try
        {
            var raiz = await EnviarAsync(HttpMethod.Post, "depots", new { }, null, TimeoutLectura);
            foreach (var el in JsonCampos.Lista(raiz))
                if (JsonCampos.Numero(el, "depot_id") is double id && JsonCampos.Texto(el, "name") is { } n) map[(int)id] = n;
        }
        catch (ApiException) { /* las agencias son un adorno: sin ellas la lista igual se muestra */ }
        return map;
    }

    // ---------------- Reserva ----------------

    public async Task<PrevisualizacionModel> BloquearYPrevisualizarAsync(string vehicleId, string searchToken, IEnumerable<string> extras)
    {
        var hold = await EnviarAsync(HttpMethod.Post, "orders/hold", new { vehicle_id = vehicleId, search_token = searchToken }, null, TimeoutReserva);
        var holdId = JsonCampos.Texto(hold, "hold_id") ?? throw new ApiException(0, "No se pudo apartar el auto.");
        var prev = await EnviarAsync(HttpMethod.Post, "orders/preview",
            new { vehicle_id = vehicleId, search_token = searchToken, hold_id = holdId, extras }, null, TimeoutReserva);
        var datos = prev.TryGetProperty("data", out var d) ? d : prev;
        var desglose = datos.TryGetProperty("breakdown", out var b) ? b : default;
        return new PrevisualizacionModel
        {
            Id = JsonCampos.Texto(datos, "order_preview_id") ?? "",
            Total = JsonCampos.Numero(datos, "total_price"),
            Moneda = JsonCampos.Texto(datos, "currency") ?? "USD",
            Base = JsonCampos.Numero(desglose, "base_price"),
            Extras = JsonCampos.Numero(desglose, "extras_price"),
            Dias = (int)(JsonCampos.Numero(desglose, "days") ?? 0),
        };
    }

    public async Task<string> PagarAsync(string previewId, string titular, string numero, int mes, int anio, string cvv)
    {
        var pago = await EnviarAsync(HttpMethod.Post, "payments", new
        {
            order_preview_id = previewId,
            card = new { holder_name = titular, number = numero, expiry_month = mes, expiry_year = anio, cvv },
        }, null, TimeoutReserva);
        return JsonCampos.Texto(pago, "payment_reference") ?? throw new ApiException(0, "El pago no devolvió referencia.");
    }

    /// <summary>Reserva atómica: UN POST con la clave de idempotencia del intento actual (ver ConfirmacionViewModel).</summary>
    public async Task<ReservaModel> CrearReservaAsync(string previewId, string paymentReference, string nombre, string apellido, string email, string telefono, string idempotencyKey)
    {
        var res = await EnviarAsync(HttpMethod.Post, "orders/create", new
        {
            order_preview_id = previewId,
            payment_reference = paymentReference,
            driver_details = new { first_name = nombre, last_name = apellido, email, phone_number = telefono },
        }, idempotencyKey, TimeoutReserva);
        return ReservaModel.Desde(res);
    }

    public async Task<ReservaModel> GetReservaAsync(string id) =>
        ReservaModel.Desde(await EnviarAsync(HttpMethod.Get, $"orders/{Uri.EscapeDataString(id)}", null, null, TimeoutLectura));

    public async Task<List<ReservaModel>> MisReservasAsync()
    {
        var raiz = await EnviarAsync(HttpMethod.Get, "me/orders", null, null, TimeoutLectura, conSesion: true);
        var lista = new List<ReservaModel>();
        foreach (var el in JsonCampos.Lista(raiz))
        {
            try { lista.Add(ReservaModel.Desde(el)); }
            catch (JsonException) { }
        }
        return lista.OrderByDescending(r => r.FechaServicio ?? DateTime.MinValue).ToList();
    }

    public Task<JsonElement> CancelarReservaAsync(string reservaId, string idempotencyKey) =>
        EnviarAsync(HttpMethod.Post, $"orders/{Uri.EscapeDataString(reservaId)}/cancel", null, idempotencyKey, TimeoutReserva);

    // ---------------- Cuenta ----------------

    public async Task IniciarSesionAsync(string email, string password)
    {
        var r = await EnviarAsync(HttpMethod.Post, "auth/login", new { email, password }, null, TimeoutLectura);
        await GuardarSesionAsync(r);
    }

    public async Task RegistrarseAsync(string email, string password, string nombre, string apellido, string? telefono)
    {
        var r = await EnviarAsync(HttpMethod.Post, "auth/register",
            new { email, password, first_name = nombre, last_name = apellido, phone_number = string.IsNullOrWhiteSpace(telefono) ? null : telefono }, null, TimeoutLectura);
        await GuardarSesionAsync(r);
    }

    async Task GuardarSesionAsync(JsonElement r)
    {
        var token = JsonCampos.Texto(r, "token") ?? throw new ApiException(0, "La respuesta no trae sesión.");
        var perfil = r.TryGetProperty("profile", out var p) ? p : default;
        await sesion.GuardarAsync(token, JsonCampos.Texto(perfil, "first_name") ?? "", JsonCampos.Texto(perfil, "last_name") ?? "",
            JsonCampos.Texto(perfil, "email") ?? "", JsonCampos.Texto(perfil, "phone_number") ?? "");
    }

    // La API compara con la zona horaria de Ecuador (UTC-5).
    static string Iso(DateTime d) => $"{d:yyyy-MM-ddTHH:mm}:00-05:00";
}

public class PrevisualizacionModel
{
    public string Id { get; init; } = "";
    public double? Total { get; init; }
    public string Moneda { get; init; } = "USD";
    public double? Base { get; init; }
    public double? Extras { get; init; }
    public int Dias { get; init; }

    public string TotalTexto => Total is double t ? $"{t:0.00} {Moneda}" : "Total no disponible";
    public string BaseTexto => Base is double b ? $"{Dias} día(s) de alquiler: {b:0.00} {Moneda}" : "";
    public string ExtrasTexto => Extras is double e && e > 0 ? $"Extras: {e:0.00} {Moneda}" : "Sin extras";
}
