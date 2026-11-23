namespace RodadoEc.Mobile.Services;

/// <summary>Sesión (tokens guardados de forma segura) y datos de la reserva en curso.</summary>
public class SessionState
{
    const string CustomerKey = "rodadoec_customer_token";
    const string ProfileKey = "rodadoec_customer_profile";
    const string AdminKey = "rodadoec_admin_token";

    public event Action? Changed;

    public string? CustomerToken { get; private set; }
    public Profile? Profile { get; private set; }
    public string? AdminToken { get; private set; }

    // Reserva en curso
    public int CityId { get; set; } = 1;
    public string Pickup { get; set; } = "";
    public string Dropoff { get; set; } = "";
    public int DriverAge { get; set; } = 30;
    public string SearchToken { get; set; } = "";
    public List<Car> Results { get; set; } = [];
    public Car? Selected { get; set; }
    public PreviewData? Preview { get; set; }
    public string? ReturnUrl { get; set; }

    public bool IsLoggedIn => CustomerToken is not null;
    public bool IsStaff => AdminToken is not null;

    public SessionState()
    {
        // Las reservas deben empezar con al menos 24 h de margen para poder cancelarse.
        var start = DateTime.Now.Date.AddDays(2).AddHours(10);
        Pickup = start.ToString("yyyy-MM-ddTHH:mm");
        Dropoff = start.AddDays(3).ToString("yyyy-MM-ddTHH:mm");
    }

    public async Task LoadAsync()
    {
        try
        {
            CustomerToken = await SecureStorage.Default.GetAsync(CustomerKey);
            AdminToken = await SecureStorage.Default.GetAsync(AdminKey);
            var p = await SecureStorage.Default.GetAsync(ProfileKey);
            if (p is not null) Profile = System.Text.Json.JsonSerializer.Deserialize<Profile>(p);
        }
        catch { /* el almacén seguro puede no estar disponible: se sigue sin sesión */ }
        Changed?.Invoke();
    }

    public async Task SetCustomerAsync(string? token, Profile? profile)
    {
        CustomerToken = token;
        Profile = profile;
        try
        {
            if (token is null) { SecureStorage.Default.Remove(CustomerKey); SecureStorage.Default.Remove(ProfileKey); }
            else
            {
                await SecureStorage.Default.SetAsync(CustomerKey, token);
                await SecureStorage.Default.SetAsync(ProfileKey, System.Text.Json.JsonSerializer.Serialize(profile));
            }
        }
        catch { /* no crítico */ }
        Changed?.Invoke();
    }

    public async Task SetAdminTokenAsync(string? token)
    {
        AdminToken = token;
        try
        {
            if (token is null) SecureStorage.Default.Remove(AdminKey);
            else await SecureStorage.Default.SetAsync(AdminKey, token);
        }
        catch { /* no crítico */ }
        Changed?.Invoke();
    }

    public void ResetBooking()
    {
        Selected = null;
        Preview = null;
    }
}
