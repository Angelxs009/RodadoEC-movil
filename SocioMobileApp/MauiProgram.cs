using Microsoft.Extensions.Logging;
using SocioMobileApp.Services;
using SocioMobileApp.ViewModels;
using SocioMobileApp.Views;

namespace SocioMobileApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		// Fechas y números en español de Ecuador, sin importar el idioma del teléfono.
		var cultura = new System.Globalization.CultureInfo("es-EC");
		System.Globalization.CultureInfo.DefaultThreadCurrentCulture = cultura;
		System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = cultura;
		System.Globalization.CultureInfo.CurrentCulture = cultura;

		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		QuitarSubrayados();

		// Servicios: un solo HttpClient (dentro de ApiService) y una sola sesión para toda la app.
		builder.Services.AddSingleton<SesionService>();
		builder.Services.AddSingleton<ApiService>();

		builder.Services.AddSingleton<CatalogoViewModel>();
		builder.Services.AddTransient<DetalleViewModel>();
		builder.Services.AddTransient<ConfirmacionViewModel>();
		builder.Services.AddTransient<VoucherViewModel>();
		builder.Services.AddTransient<MisReservasViewModel>();
		builder.Services.AddTransient<LoginViewModel>();

		builder.Services.AddSingleton<CatalogoPage>();
		builder.Services.AddTransient<DetallePage>();
		builder.Services.AddTransient<ConfirmacionPage>();
		builder.Services.AddTransient<VoucherQrPage>();
		builder.Services.AddTransient<MisReservasPage>();
		builder.Services.AddTransient<LoginPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();
		// La sesión guardada se lee en segundo plano; las pantallas la consultan cuando la necesitan.
		_ = app.Services.GetRequiredService<SesionService>().CargarAsync();
		return app;
	}

	/// <summary>
	/// Los campos viven dentro de "tiles" con borde propio: se quita el subrayado y el relleno nativos de Android
	/// para que no se dibuje una segunda línea debajo del texto.
	/// </summary>
	static void QuitarSubrayados()
	{
#if ANDROID
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SinSubrayado", (h, _) =>
		{
			h.PlatformView.Background = null;
			h.PlatformView.SetPadding(0, 0, 0, 0);
		});
		Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("SinSubrayado", (h, _) =>
		{
			h.PlatformView.Background = null;
			h.PlatformView.SetPadding(0, 0, 0, 0);
		});
		Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping("SinSubrayado", (h, _) =>
		{
			h.PlatformView.Background = null;
			h.PlatformView.SetPadding(0, 0, 0, 0);
		});
#endif
	}
}
