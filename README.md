# RodadoEc móvil (.NET MAUI Blazor Hybrid)

App Android híbrida: la interfaz es HTML/CSS/Razor dentro de un WebView y el código es C# (.NET 10).
Consume la misma API que la web (`https://rodadoec-api.azurewebsites.net`), así que cumple las mismas reglas:
cancelación gratis con 24 h de anticipación, saga de pago y flujo de mostrador.

## Arquitectura

![Arquitectura de RodadoEc móvil](docs/arquitectura-movil.png)

## Pantallas
- **Buscar** (ciudad, fechas, edad) y agencias.
- **Resultados** y **detalle del auto** con extras.
- **Pago** con tarjeta de prueba y **confirmación** con cancelación (modal y refresco cada 5 s).
- **Reservas** del cliente (se actualiza solo) y **cuenta** (ingreso y registro).
- **Mostrador** (personal): entrega de llaves, devolución y contrato anexo.

## Compilar y correr
```bash
dotnet workload install maui-android      # una sola vez
cd RodadoEc.Mobile
dotnet build -f net10.0-android -t:Install   # con un emulador o celular conectado
```
APK de depuración: `RodadoEc.Mobile/bin/Debug/net10.0-android/ec.rodadoec.app-Signed.apk`

## Estructura
- `Services/`: `ApiClient` (HTTP y errores RFC 7807), `SessionState` (tokens en SecureStorage y reserva en curso), `Models`.
- `Components/Pages/`: una página Razor por pantalla. `Components/Shared/`: iconos, imagen de auto, hoja modal.
- `wwwroot/app.css`: mismos tokens de color de la web (naranja de marca sobre neutros cálidos).
