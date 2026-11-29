# RodadoEc móvil (.NET MAUI, C# / XAML)

App Android del cliente final de **RodadoEc**, el nodo de renta de autos del Booking Prototipo (RDA3, Integración de Sistemas).
Es **solo un cliente HTTP** de la API que ya está desplegada en Azure: no modifica el backend ni sus contratos.

## Arquitectura

![Arquitectura de RodadoEc móvil](docs/arquitectura-movil.png)

- **Vistas XAML con Shell**, sin TabBar: Catálogo → Detalle → Confirmación → Voucher, más "Mis Reservas" (botón de la barra superior) y el login cuando hace falta.
- **MVVM** con `CommunityToolkit.Mvvm` y registro de dependencias en `MauiProgram.cs`.
- **Modelos tolerantes** (`[JsonExtensionData]` + `JsonElement`): un cambio de tipo en la API no rompe la lista.
- **Voucher con QR** generado con `QRCoder` a partir del código real que devuelve el backend.

## Pantallas

![Pantallas de la app](docs/capturas.png)

> Catálogo y detalle muestran autos reales de la API. Las capturas de pago, voucher, reservas y login usan datos de demostración en memoria (no hay reservas reales detrás).

## Rutas reales que consume (§2.1 de la guía)

Base: `https://rodadoec-api.azurewebsites.net/api/v1/`

> Se usa el contrato `/api/v1` (el mismo de la web) porque `/api/v3` exige la `X-API-Key` privada de Booking, y una clave dentro de un APK se puede extraer.

| Función en la app | Método + ruta | Body / query | Respuesta |
| :--- | :--- | :--- | :--- |
| Listar catálogo | `POST /search` + `POST /details` + `POST /depots` | ciudad, fechas con hora, edad | `{ data: [...], search_token }` |
| Detalle de un auto | Ya viene en `/details` (se une por `vehicle_id`) | — | objeto |
| Disponibilidad (fechas y cooldown) | Campo `available` de `/search` y `status` de `/details` | fechas elegidas | `CLEANING` se muestra como "En inspección técnica" |
| Crear reserva | `POST /orders/hold` → `POST /orders/preview` → `POST /payments` → `POST /orders/create` | `Idempotency-Key` solo en `create` | orden con `locator` |
| Listar mis reservas | `GET /me/orders` | token del cliente | lista con `route_details` |
| Cancelar reserva | `POST /orders/{id}/cancel` | — (con `Idempotency-Key`) | refund + inventario |
| Cuenta | `POST /auth/login`, `POST /auth/register` | correo y contraseña | token + perfil |

## Cumplimiento de la guía

| Regla | Cómo se cumple |
| :--- | :--- |
| No tocar el backend ni los contratos | Repositorio aparte; el backend no está en este repo |
| Sin carrito | Una reserva = un `POST /orders/create` |
| Sin mocks ni datos inventados | Lista vacía → "No hay autos disponibles" con **Reintentar**; error → mensaje con Reintentar; precio ausente → "Precio no disponible"; foto ausente → "Sin foto" |
| Sin consola de administración | No hay vistas de mostrador ni de personal |
| Sin navegación inventada | `Shell` con rutas registradas, sin `TabBar` |
| `Idempotency-Key` por intención | Se genera al abrir la confirmación y se reutiliza en los reintentos; se renueva tras el éxito o un rechazo del servidor (`ConfirmacionViewModel`). Si el cobro ya se aprobó, el reintento no cobra otra vez |
| Cabeceras por petición | En cada `HttpRequestMessage`, nunca en `DefaultRequestHeaders` (`ApiService`) |
| Timeouts | 20 s en lecturas, 45 s en reservas, pagos y cancelaciones |
| Errores RFC 7807 | Se muestra el `detail` del servidor |
| Cancelación de 24 h | `PuedeCancelar` oculta el botón si faltan menos de 24 h o el estado no es `CONFIRMED`; el backend tiene la última palabra |
| Sin estado viejo tras cancelar | La tarjeta cambia al instante, se recarga la lista y un contador (`_epoch`) descarta sondeos anteriores |
| Sondeo en vivo | Catálogo y reservas cada 12 s; el temporizador arranca en `OnAppearing` y se detiene en `OnDisappearing` |
| Pull-to-refresh | `RefreshView` con `IsRefreshing` en `TwoWay` |
| Sin secretos en el APK | Solo la URL pública; el token del cliente va en `SecureStorage` |
| Vertical de Autos | Fecha y hora de retiro y devolución, desglose de días y total desde la vista previa, y distintivo de inspección técnica según el estado que informa la API |

## Compilar

```powershell
dotnet workload install maui-android
cd SocioMobileApp
dotnet restore
dotnet build -f net10.0-android
dotnet build -t:Run -f net10.0-android
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk
```

APK firmado: `SocioMobileApp/bin/Release/net10.0-android/publish/ec.rodadoec.socio-Signed.apk`

## Estructura

```text
SocioMobileApp/
├── MauiProgram.cs        # Registro DI
├── AppShell.xaml(.cs)    # Shell con rutas registradas (sin TabBar)
├── Models/               # JsonCampos, ServicioModel, ReservaModel
├── Services/             # ApiService (HTTP), SesionService (sesión y reserva en curso)
├── ViewModels/           # Catalogo, Detalle, Confirmacion, Voucher, MisReservas, Login
├── Views/                # Páginas XAML
└── Converters/           # Conversores de enlace
```
