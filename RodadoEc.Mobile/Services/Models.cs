using System.Text.Json.Serialization;

namespace RodadoEc.Mobile.Services;

public record SearchResult(
    [property: JsonPropertyName("vehicle_id")] string VehicleId,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("available")] bool Available,
    [property: JsonPropertyName("min_driver_age")] int MinDriverAge,
    [property: JsonPropertyName("depot_id")] int DepotId);

public record SearchResponse(
    [property: JsonPropertyName("data")] List<SearchResult> Data,
    [property: JsonPropertyName("search_token")] string SearchToken);

public record CarDetail(
    [property: JsonPropertyName("vehicle_id")] string VehicleId,
    [property: JsonPropertyName("make")] string Make,
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("doors")] int Doors,
    [property: JsonPropertyName("bag_capacity")] int BagCapacity,
    [property: JsonPropertyName("seats")] int Seats,
    [property: JsonPropertyName("image_url")] string? ImageUrl);

public record DetailsResponse([property: JsonPropertyName("data")] List<CarDetail> Data);

public record Depot(
    [property: JsonPropertyName("depot_id")] int DepotId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("location")] DepotLocation Location);

public record DepotLocation(
    [property: JsonPropertyName("city_id")] int? CityId,
    [property: JsonPropertyName("airport")] string? Airport);

public record DepotsResponse([property: JsonPropertyName("data")] List<Depot> Data);

/// <summary>Auto de la lista: resultado de búsqueda unido a su ficha.</summary>
public class Car
{
    public string VehicleId { get; init; } = "";
    public string Title { get; init; } = "";
    public decimal Price { get; init; }
    public bool Available { get; init; }
    public int MinDriverAge { get; init; }
    public int DepotId { get; init; }
    public int Seats { get; init; }
    public int Doors { get; init; }
    public int Bags { get; init; }
    public string? ImageUrl { get; init; }
}

public record HoldResponse([property: JsonPropertyName("hold_id")] string HoldId);

public record PreviewData(
    [property: JsonPropertyName("order_preview_id")] string OrderPreviewId,
    [property: JsonPropertyName("total_price")] decimal TotalPrice,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("breakdown")] PreviewBreakdown Breakdown);

public record PreviewBreakdown(
    [property: JsonPropertyName("base_price")] decimal BasePrice,
    [property: JsonPropertyName("extras_price")] decimal ExtrasPrice,
    [property: JsonPropertyName("days")] int Days);

public record PreviewResponse([property: JsonPropertyName("data")] PreviewData Data);

public record PaymentResponse(
    [property: JsonPropertyName("payment_reference")] string PaymentReference,
    [property: JsonPropertyName("status")] string Status);

public record OrderDetail(
    [property: JsonPropertyName("order_id")] string OrderId,
    [property: JsonPropertyName("locator")] string Locator,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("vehicle_details")] VehicleDetails? Vehicle,
    [property: JsonPropertyName("route_details")] RouteDetails? Route,
    [property: JsonPropertyName("extras")] List<string>? Extras,
    [property: JsonPropertyName("total_price")] decimal TotalPrice,
    [property: JsonPropertyName("currency")] string Currency);

public record VehicleDetails(
    [property: JsonPropertyName("make")] string? Make,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("image_url")] string? ImageUrl);

public record RouteDetails(
    [property: JsonPropertyName("pickup")] Endpoint? Pickup,
    [property: JsonPropertyName("dropoff")] Endpoint? Dropoff);

public record Endpoint([property: JsonPropertyName("datetime")] string? Datetime);

public record CancelResult(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("refund")] RefundInfo? Refund,
    [property: JsonPropertyName("inventory_restoration")] InventoryInfo? Inventory);

public record RefundInfo(
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("percentage")] int Percentage,
    [property: JsonPropertyName("message")] string? Message);

public record InventoryInfo([property: JsonPropertyName("message")] string? Message);

public record Profile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("first_name")] string FirstName,
    [property: JsonPropertyName("last_name")] string LastName,
    [property: JsonPropertyName("phone_number")] string? PhoneNumber);

public record AuthResponse(
    [property: JsonPropertyName("token")] string Token,
    [property: JsonPropertyName("profile")] Profile Profile);

public record TokenResponse([property: JsonPropertyName("token")] string Token);

/// <summary>Forma de GET /me/orders y GET /admin/orders.</summary>
public record OrderRow(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("locator")] string Locator,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("vehicle_details")] VehicleDetails? Vehicle,
    [property: JsonPropertyName("driver_details")] DriverInfo? Driver,
    [property: JsonPropertyName("total_price")] decimal TotalPrice,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("creation_date")] string CreationDate);

public record DriverInfo(
    [property: JsonPropertyName("first_name")] string? FirstName,
    [property: JsonPropertyName("last_name")] string? LastName);

public record DeliveryResult(
    [property: JsonPropertyName("estado_orden")] string EstadoOrden,
    [property: JsonPropertyName("km_salida")] int KmSalida);

public record ReturnResult(
    [property: JsonPropertyName("estado_orden")] string EstadoOrden,
    [property: JsonPropertyName("km_recorridos")] int KmRecorridos);

public record AnnexResult(
    [property: JsonPropertyName("contrato_id")] string ContratoId,
    [property: JsonPropertyName("total")] decimal Total,
    [property: JsonPropertyName("mensaje")] string? Mensaje);

public record ProblemDetails(
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("detail")] string? Detail,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("code")] string? Code);

public record Extra(string Id, string Label, string Price);

public static class Catalog
{
    public static readonly (int Id, string Label)[] Cities = [(1, "Quito"), (2, "Guayaquil"), (3, "Cuenca")];

    public static readonly Extra[] Extras =
    [
        new("GPS", "GPS", "5 USD/día"),
        new("SILLA_BEBE", "Silla de bebé", "5 USD/día"),
        new("CONDUCTOR_ADICIONAL", "Conductor adicional", "5 USD/día"),
    ];

    public static string CityName(int id) => Cities.FirstOrDefault(c => c.Id == id).Label ?? "Ecuador";
}
