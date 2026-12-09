using System.Globalization;
using System.Text.RegularExpressions;

namespace SocioMobileApp.Models;

/// <summary>
/// Las agencias están en Ecuador (UTC-5, sin horario de verano): las fechas se muestran y comparan en esa zona,
/// aunque el teléfono tenga otra configurada.
/// </summary>
public static class HoraEcuador
{
    static readonly TimeSpan Desfase = TimeSpan.FromHours(-5);

    public static DateTime Ahora => DateTimeOffset.UtcNow.ToOffset(Desfase).DateTime;

    /// <summary>Convierte una fecha ISO de la API a hora de Ecuador. Sin zona se asume que ya es de Ecuador.</summary>
    public static DateTime? Leer(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var traeZona = Regex.IsMatch(texto, @"(Z|[+-]\d{2}:?\d{2})$");
        if (traeZona)
            return DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var o) ? o.ToOffset(Desfase).DateTime : null;
        return DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    }
}
