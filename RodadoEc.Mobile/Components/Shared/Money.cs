namespace RodadoEc.Mobile.Components.Shared;

public static class Fmt
{
    public static string Money(decimal v, string c = "USD") => $"{v:N2} {c}";

    public static string Date(string? iso) =>
        DateTimeOffset.TryParse(iso, out var d) ? d.ToLocalTime().ToString("dd MMM yyyy · HH:mm", new System.Globalization.CultureInfo("es-EC")) : "—";

    public static (string Label, string Css) Status(string status) => status switch
    {
        "CONFIRMED" => ("Confirmada", "ok"),
        "CANCELLED" => ("Cancelada", "bad"),
        "ENTREGADO" => ("Entregado", "info"),
        "COMPLETADA" => ("Completada", ""),
        _ => (status, "warn"),
    };
}
