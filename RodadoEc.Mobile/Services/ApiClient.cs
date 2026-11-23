using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace RodadoEc.Mobile.Services;

/// <summary>Error de negocio devuelto por la API (RFC 7807). El mensaje ya es legible para el usuario.</summary>
public class ApiException(string message, int status, string? code) : Exception(message)
{
    public int Status { get; } = status;
    public string? Code { get; } = code;
}

public class ApiClient(HttpClient http, SessionState session)
{
    public const string BaseUrl = "https://rodadoec-api.azurewebsites.net";
    const string AffiliateId = "1001";
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public enum Auth { None, Anonymous, Customer, Admin }

    async Task<T> Send<T>(HttpMethod method, string path, object? body = null, Auth auth = Auth.None, bool idempotent = false)
    {
        using var req = new HttpRequestMessage(method, BaseUrl + path);
        req.Headers.Add("X-Affiliate-Id", AffiliateId);
        if (idempotent) req.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());

        var token = auth switch
        {
            Auth.Customer => session.CustomerToken,
            Auth.Admin => session.AdminToken,
            Auth.Anonymous => session.CustomerToken ?? "dev-token-autos",
            _ => null,
        };
        if (token is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        HttpResponseMessage res;
        try
        {
            res = await http.SendAsync(req);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException("No se pudo conectar con el servidor. Revisa tu conexión e inténtalo de nuevo.", 0, "NETWORK");
        }

        var raw = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
        {
            if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                if (auth == Auth.Customer) await session.SetCustomerAsync(null, null);
                if (auth == Auth.Admin) await session.SetAdminTokenAsync(null);
            }
            ProblemDetails? p = null;
            try { p = JsonSerializer.Deserialize<ProblemDetails>(raw, Json); } catch { /* cuerpo no JSON */ }
            throw new ApiException(p?.Detail ?? p?.Title ?? $"Error {(int)res.StatusCode}", (int)res.StatusCode, p?.Code);
        }
        if (typeof(T) == typeof(object) || string.IsNullOrWhiteSpace(raw)) return default!;
        return JsonSerializer.Deserialize<T>(raw, Json)!;
    }

    // ---- Búsqueda y catálogo (contrato v1, el mismo que usa la web) ----
    public Task<SearchResponse> SearchAsync(int cityId, string pickup, string dropoff, int age) =>
        Send<SearchResponse>(HttpMethod.Post, "/api/v1/search", new
        {
            booker = new { country = "ec" },
            currency = "USD",
            driver = new { age },
            route = new
            {
                pickup = new { datetime = $"{pickup}:00-05:00", location = new { city_id = cityId } },
                dropoff = new { datetime = $"{dropoff}:00-05:00", location = new { city_id = cityId } },
            },
        });

    public Task<DetailsResponse> DetailsAsync() => Send<DetailsResponse>(HttpMethod.Post, "/api/v1/details", new { });
    public Task<DepotsResponse> DepotsAsync() => Send<DepotsResponse>(HttpMethod.Post, "/api/v1/depots", new { });

    // ---- Reserva ----
    public Task<HoldResponse> HoldAsync(string vehicleId, string searchToken) =>
        Send<HoldResponse>(HttpMethod.Post, "/api/v1/orders/hold", new { vehicle_id = vehicleId, search_token = searchToken }, Auth.Anonymous);

    public Task<PreviewResponse> PreviewAsync(string vehicleId, string searchToken, string holdId, IEnumerable<string> extras) =>
        Send<PreviewResponse>(HttpMethod.Post, "/api/v1/orders/preview",
            new { vehicle_id = vehicleId, search_token = searchToken, hold_id = holdId, extras }, Auth.Anonymous);

    public Task<PaymentResponse> PayAsync(string previewId, string holder, string number, int month, int year, string cvv) =>
        Send<PaymentResponse>(HttpMethod.Post, "/api/v1/payments", new
        {
            order_preview_id = previewId,
            card = new { holder_name = holder, number, expiry_month = month, expiry_year = year, cvv },
        }, Auth.Anonymous);

    public Task<OrderDetail> CreateOrderAsync(string previewId, string paymentReference, string first, string last, string email, string phone) =>
        Send<OrderDetail>(HttpMethod.Post, "/api/v1/orders/create", new
        {
            order_preview_id = previewId,
            payment_reference = paymentReference,
            driver_details = new { first_name = first, last_name = last, email, phone_number = phone },
        }, Auth.Anonymous, idempotent: true);

    public Task<OrderDetail> GetOrderAsync(string orderId) =>
        Send<OrderDetail>(HttpMethod.Get, $"/api/v1/orders/{orderId}", null, Auth.Anonymous);

    public Task<CancelResult> CancelAsync(string orderId) =>
        Send<CancelResult>(HttpMethod.Post, $"/api/v1/orders/{orderId}/cancel", null, Auth.Anonymous, idempotent: true);

    // ---- Cuenta del cliente ----
    public Task<AuthResponse> LoginAsync(string email, string password) =>
        Send<AuthResponse>(HttpMethod.Post, "/api/v1/auth/login", new { email, password });

    public Task<AuthResponse> RegisterAsync(string email, string password, string first, string last, string? phone) =>
        Send<AuthResponse>(HttpMethod.Post, "/api/v1/auth/register",
            new { email, password, first_name = first, last_name = last, phone_number = string.IsNullOrWhiteSpace(phone) ? null : phone });

    public Task<List<OrderRow>> MyOrdersAsync() => Send<List<OrderRow>>(HttpMethod.Get, "/api/v1/me/orders", null, Auth.Customer);

    // ---- Mostrador (personal) ----
    public Task<TokenResponse> AdminLoginAsync(string username, string password) =>
        Send<TokenResponse>(HttpMethod.Post, "/api/v1/admin/auth/login", new { username, password });

    public Task<List<OrderRow>> AdminOrdersAsync() => Send<List<OrderRow>>(HttpMethod.Get, "/api/v1/admin/orders", null, Auth.Admin);

    public Task<DeliveryResult> DeliverAsync(string locator, string license, int kmOut, string? notes) =>
        Send<DeliveryResult>(HttpMethod.Post, $"/api/v3/autos/orders/{Uri.EscapeDataString(locator)}/checkin-entrega",
            new { licencia_conducir = license, km_salida = kmOut, observaciones = notes }, Auth.Admin, idempotent: true);

    public Task<ReturnResult> ReturnAsync(string locator, int kmBack, string? notes) =>
        Send<ReturnResult>(HttpMethod.Post, $"/api/v3/autos/orders/{Uri.EscapeDataString(locator)}/checkin-devolucion",
            new { km_retorno = kmBack, observaciones = notes }, Auth.Admin, idempotent: true);

    public Task<AnnexResult> AnnexAsync(string locator, string description, decimal unitPrice, int quantity) =>
        Send<AnnexResult>(HttpMethod.Post, $"/api/v3/autos/orders/{Uri.EscapeDataString(locator)}/contratos-anexos",
            new { conceptos = new[] { new { descripcion = description, precio_unitario = unitPrice, cantidad = quantity } } },
            Auth.Admin, idempotent: true);
}
