# Unidad 2 — Automatización con xUnit y dobles de prueba con Moq

## Cómo está organizada la suite

| Archivo | Qué prueba | Técnica |
|---|---|---|
| `PedidoServiceTests.cs` | Validaciones del módulo central | Partición, valores límite, tabla de decisión (`[Theory]` + `[InlineData]`) |
| `PedidoMockTests.cs` | Pasarela de pago y SMS al repartidor | **Mock** con `Setup` + `Verify` |
| `RegistroCompletoTests.cs` | Flujo completo con cobro | Mock de la pasarela; verifica que se cobra **el total exacto** una vez |
| `CalculadoraPreciosTests.cs` | Precios, descuento, envío | TDD (Unidad 5) |
| `CatalogoYClienteTests.cs` | Menú y clientes | **Fake** (repositorio en memoria) |
| `EstadoYRepartoTests.cs` | Estados y reparto | Fake + mock del notificador |
| `AuthAndReporteTests.cs` | Login y reportes | **Stub** de Moq que devuelve pedidos fijos |
| `ApiIntegracionTests.cs` | API completa por HTTP | `WebApplicationFactory` |
| `RepositorioSqliteTests.cs` | Base de datos | SQLite en memoria |

Todas siguen **Arrange – Act – Assert**.

## Stub, mock y fake en este proyecto

| Tipo | Qué es | Ejemplo en el proyecto |
|---|---|---|
| **Stub** | Devuelve una respuesta fija, no se verifica cómo lo llamaron | `ReporteVentasServiceTests`: `repo.Setup(r => r.ObtenerTodos()).Returns(pedidos)` solo entrega datos |
| **Mock** | Además verifica que lo llamaron, cuántas veces y con qué datos | `pasarela.Verify(p => p.ProcesarPago("tarjeta", 104m), Times.Once)` comprueba que se cobró el monto correcto una sola vez |
| **Fake** | Implementación real pero simplificada | `RepositorioEnMemoria<T>`: guarda de verdad, pero en una lista en vez de SQLite |

## Dependencias externas aisladas

```csharp
public interface IPasarelaPago
{
    bool ProcesarPago(string medioDePago, decimal monto);
}

public interface INotificacionService
{
    bool NotificarRepartidor(string telefono, int pedidoId);
}
```

Los servicios reciben estas interfaces (por constructor o por parámetro); por eso en las pruebas se les pasa un mock y nunca se cobra dinero real ni se envían SMS de verdad (Sesión 7: lentitud, poca confiabilidad, costo y efectos secundarios).

### Ejemplo: pago rechazado no guarda el pedido

```csharp
[Fact]
public void RegistrarPedido_PagoRechazado_NoGuardaElPedido()
{
    var repo = new PedidoRepositorioEnMemoria();                 // fake
    var pasarela = new Mock<IPasarelaPago>();                    // mock
    pasarela.Setup(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>())).Returns(false);
    var servicio = new PedidoService(repo, pasarela.Object);

    var (mensaje, pedido) = servicio.RegistrarPedido(SolicitudDelivery("yape"));

    Assert.Equal("Error: el pago no pudo procesarse", mensaje);
    Assert.Null(pedido);
    Assert.Empty(repo.ObtenerTodos());
}
```

### Ejemplo: si el SMS falla, no se asigna el repartidor

`RepartidorServiceTests.AsignarRepartidor_SiFallaElSms_NoAsigna` configura `NotificarRepartidor` para devolver `false` y verifica que el pedido sigue en **Listo** y el repartidor sigue con 0 pedidos en ruta.

## Cómo correr las pruebas

```
dotnet test Pizzeria.slnx
```

O desde Visual Studio: **Prueba → Explorador de pruebas → Ejecutar todas**.

Resultado actual: ver el resumen de la última ejecución en la pestaña **Actions** de GitHub.
