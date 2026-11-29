using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QRCoder;
using SocioMobileApp.Models;

namespace SocioMobileApp.ViewModels;

[QueryProperty(nameof(Reserva), "reserva")]
public partial class VoucherViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Qr))]
    private ReservaModel? reserva;

    /// <summary>QR para el check-in: contiene el código real que devolvió el backend.</summary>
    public ImageSource? Qr => Reserva is null || string.IsNullOrWhiteSpace(Reserva.Codigo) ? null : GenerarQr(Reserva.ContenidoQr);

    public static ImageSource GenerarQr(string contenido)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(datos).GetGraphic(20);
        return ImageSource.FromStream(() => new MemoryStream(png));
    }

    [RelayCommand]
    private Task IrAMisReservasAsync() => Shell.Current.GoToAsync("//catalogo/misreservas");

    [RelayCommand]
    private Task VolverAlCatalogoAsync() => Shell.Current.GoToAsync("//catalogo");
}
