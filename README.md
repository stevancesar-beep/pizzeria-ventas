# Pizzería — Control de ventas (local y delivery)

Proyecto del curso **Construcción y Prueba de Software (2026-II, ISUR)**.

Sistema para una pizzería: el cajero registra pedidos para el local o para delivery, cobra en efectivo, tarjeta o Yape, sigue el pedido en cocina, lo asigna a un repartidor y consulta los reportes de ventas.

![CI](https://github.com/stevancesar-beep/pizzeria-ventas/actions/workflows/ci.yml/badge.svg)

## Módulos

| Módulo | Clase | Qué hace |
|---|---|---|
| Login | `AuthService` | Sesión con token (8 h), roles admin/cajero, bloqueo tras 3 intentos |
| **Pedidos (módulo central)** | `PedidoService` | Valida, cotiza, cobra con la pasarela y registra pedidos local/delivery |
| Precios | `CalculadoraPrecios` | Precio por tamaño, recargo del sabor, descuento por volumen, envío (hecha con TDD) |
| Menú | `CatalogoService` | Pizzas, recargos y disponibilidad (solo admin) |
| Clientes | `ClienteService` | Clientes frecuentes, búsqueda por celular |
| Estados | `EstadoPedidoService` | Recibido → En preparación → Listo → (En camino) → Entregado; cancelación |
| Reparto | `RepartidorService` | Asigna al repartidor con menos pedidos (máx. 3) y le envía un SMS |
| Reportes | `ReporteVentasService` | Vendido hoy, local vs. delivery, ticket promedio, sabores más vendidos |

Dependencias externas (simuladas en la API y reemplazadas por mocks en las pruebas): `IPasarelaPago` e `INotificacionService`. Datos en **SQLite** con Entity Framework Core (`pizzeria.db`).

## Estructura

```
Pizzeria.slnx
src/Pizzeria.Core            lógica de negocio (sin dependencias)
src/Pizzeria.Api             API REST + pantalla web (wwwroot) + SQLite
tests/Pizzeria.Tests         pruebas unitarias, con Moq, de integración y con SQLite
pruebas-rendimiento/         plan de JMeter
docs/                        documentación de pruebas por unidad
.github/workflows/ci.yml     pipeline: compila, prueba y mide cobertura
```

## Cómo usarlo

```
dotnet run --project src/Pizzeria.Api --urls http://localhost:5080
```

Abrir http://localhost:5080 · Usuarios de demostración: `cajero1` / `Pizza2026` (cajero), `admin` / `Admin12345` (administrador).

## Pruebas

```
dotnet test Pizzeria.slnx --collect:"XPlat Code Coverage"
```

Documentación de pruebas: empezar por [docs/00_Guia_del_Informe_Final.md](docs/00_Guia_del_Informe_Final.md).

## API

| Método | Ruta | Rol |
|---|---|---|
| POST | `/api/auth/login` · `/api/auth/logout` | — |
| POST | `/api/auth/desbloquear/{usuario}` | admin |
| GET | `/api/menu` | todos |
| GET / POST / PUT | `/api/menu/todas` · `/api/menu` · `/api/menu/{id}/recargo` · `/api/menu/{id}/disponible` | admin |
| GET / POST | `/api/clientes` · `/api/clientes/{telefono}` | todos |
| POST | `/api/pedidos/cotizar` · `/api/pedidos` | todos |
| GET | `/api/pedidos?activos=true` | todos |
| PUT / POST | `/api/pedidos/{id}/estado` · `/cancelar` · `/asignar` · `/entregar` | todos |
| GET | `/api/repartidores` · `/api/reportes/ventas` · `/api/reportes/historial/{cliente}` | todos |

Todo `/api` excepto el login exige la cabecera `Authorization: Bearer <token>`.
