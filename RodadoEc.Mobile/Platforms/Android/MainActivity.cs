using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;

namespace RodadoEc.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);

		// Android 15+ dibuja la app detrás de la barra de estado y de la de gestos: se deja el contenido dentro de esas zonas
		// y el fondo de la ventana oscuro (mismo color que el encabezado) para que la barra de estado se vea integrada.
		Window?.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(Android.Graphics.Color.ParseColor("#141310")));
		var content = FindViewById(Android.Resource.Id.Content);
		content?.SetOnApplyWindowInsetsListener(new InsetsListener());
	}

	sealed class InsetsListener : Java.Lang.Object, Android.Views.View.IOnApplyWindowInsetsListener
	{
		public WindowInsets OnApplyWindowInsets(Android.Views.View v, WindowInsets insets)
		{
			if (OperatingSystem.IsAndroidVersionAtLeast(30))
			{
				var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
				v.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
			}
			else
			{
#pragma warning disable CA1422
				v.SetPadding(insets.SystemWindowInsetLeft, insets.SystemWindowInsetTop, insets.SystemWindowInsetRight, insets.SystemWindowInsetBottom);
#pragma warning restore CA1422
			}
			return WindowInsets.Consumed;
		}
	}
}
