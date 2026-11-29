using SocioMobileApp.Views;

namespace SocioMobileApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		Routing.RegisterRoute("detalle", typeof(DetallePage));
		Routing.RegisterRoute("confirmacion", typeof(ConfirmacionPage));
		Routing.RegisterRoute("voucher", typeof(VoucherQrPage));
		Routing.RegisterRoute("misreservas", typeof(MisReservasPage));
		Routing.RegisterRoute("login", typeof(LoginPage));
	}
}
