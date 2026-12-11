# Pizzería — Control de ventas (local y delivery)

Proyecto del curso **Construcción y Prueba de Software (2026-II, ISUR)**.

Sistema para una pizzería que registra pedidos para consumir en el local o para delivery, cobra en efectivo, tarjeta o Yape, avisa al repartidor y genera reportes de ventas.

## Módulos

| Módulo | Clase | Qué hace |
|---|---|---|
| Login | `AuthService` | Inicia sesión de cajeros; bloquea la cuenta tras 3 intentos fallidos |
| **Pedidos (módulo central)** | `PedidoService` | Valida y registra pedidos local/delivery, confirma el pago y avisa al repartidor |
| Precios | `CalculadoraPrecios` | Precio por tamaño, descuento por volumen y costo de envío (hecha con TDD) |
| Reportes | `ReporteVentasService` | Total del día, ventas por tipo, ticket promedio, historial por cliente |

Dependencias externas (se simulan con Moq en las pruebas): `IPasarelaPago` (tarjeta/Yape) e `INotificacionService` (SMS al repartidor). El almacenamiento es un *fake* en memoria (`PedidoRepositorioEnMemoria`).

## Estructura

```
Pizzeria.slnx
src/Pizzeria.Core     -> lógica de negocio (biblioteca de clases)
src/Pizzeria.Api      -> API web (para la demo, JMeter y OWASP ZAP)
tests/Pizzeria.Tests  -> pruebas xUnit + Moq
.github/workflows/ci.yml -> pipeline: compila, prueba y mide cobertura
```

## Comandos

```
dotnet build Pizzeria.slnx
dotnet test Pizzeria.slnx --collect:"XPlat Code Coverage"
dotnet run --project src/Pizzeria.Api
```

Usuarios de demostración del login: `cajero1` / `Pizza2026`, `admin` / `Admin12345`.

## Endpoints de la API

| Método | Ruta | Uso |
|---|---|---|
| POST | `/api/auth/login` | `{ "usuario": "cajero1", "contrasena": "Pizza2026" }` |
| POST | `/api/pedidos` | `{ "cliente": "Ana", "cantidadPizzas": 2, "tamano": "mediana", "usuarioLogueado": true, "tipoPedido": "delivery", "distanciaKm": 4, "medioDePago": "yape" }` |
| GET | `/api/pedidos` | Lista de pedidos |
| GET | `/api/reportes/ventas` | Resumen de ventas |
| GET | `/api/reportes/historial/{cliente}` | Historial de un cliente |
