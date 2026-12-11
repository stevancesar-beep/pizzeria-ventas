# Unidad 5 — Ciclo de vida, enfoque ágil y TDD

## Enfoque del proyecto

Se trabajó de forma **iterativa e incremental** (estilo Scrum con iteraciones cortas), donde cada incremento agrega un módulo junto con sus pruebas:

| Incremento | Contenido | Pruebas que entran |
|---|---|---|
| 1 | Módulo central de pedidos + calculadora | Unitarias con partición, límites y tabla de decisión |
| 2 | Pasarela de pago y SMS como interfaces | Mocks con Moq |
| 3 | API web | Integración + JMeter + ZAP |
| 4 | Menú, clientes, estados, reparto, SQLite, pantalla | Unitarias, integración con SQLite, usabilidad |
| 5 | Pipeline de CI | Todo corre en cada push |

**¿En qué momento entran las pruebas?** En todos los incrementos, no al final: las pruebas unitarias se escriben junto con el código (o antes, con TDD), y el pipeline las ejecuta en cada cambio. Es el principio de *shift-left*: encontrar los errores cuando son baratos de arreglar.

## TDD: red → green → refactor

> ⚠️ **Esta evidencia la generas tú.** El docente pide capturas del Explorador de pruebas en rojo y en verde, en orden. Sigue estos pasos sobre una regla nueva; no copies el código final de una vez.

### Kata propuesta: recargo nocturno

**Regla nueva:** *los pedidos registrados entre las 22:00 y las 23:59 tienen un recargo de S/ 3 por pedido (no por pizza).*

Ciclo 1 — **Rojo**: en `CalculadoraPreciosTests.cs` agrega

```csharp
[Fact]
public void RecargoNocturno_A_Las_22_Cobra3Soles()
{
    var calculadora = new CalculadoraPrecios();

    var recargo = calculadora.RecargoNocturno(new DateTime(2026, 12, 14, 22, 0, 0));

    Assert.Equal(3m, recargo);
}
```

No compila (el método no existe) → **captura 1 (rojo)**.

Ciclo 1 — **Verde**: crea el código mínimo en `CalculadoraPrecios`:

```csharp
public decimal RecargoNocturno(DateTime hora) => 3m;
```

Corre la prueba → pasa → **captura 2 (verde)**.

Ciclo 2 — **Rojo**: agrega el caso límite que rompe el código "tramposo":

```csharp
[Theory]
[InlineData(21, 59, 0)]   // un minuto antes del límite
[InlineData(22, 0, 3)]    // límite inferior
[InlineData(23, 59, 3)]   // límite superior
[InlineData(12, 0, 0)]    // mediodía
public void RecargoNocturno_ValoresLimite(int hora, int minuto, decimal esperado)
{
    var calculadora = new CalculadoraPrecios();

    Assert.Equal(esperado, calculadora.RecargoNocturno(new DateTime(2026, 12, 14, hora, minuto, 0)));
}
```

Falla con 21:59 y 12:00 → **captura 3 (rojo)**.

Ciclo 2 — **Verde**:

```csharp
public decimal RecargoNocturno(DateTime hora) => hora.Hour >= 22 ? 3m : 0m;
```

**Captura 4 (verde)**.

**Refactor**: saca los números mágicos a constantes (`HoraInicioNocturno = 22`, `MontoRecargoNocturno = 3m`), vuelve a correr → sigue verde → **captura 5**.

Después, haz commit y push: el pipeline correrá las nuevas pruebas y sumará la cobertura.

## Pruebas unitarias con casos límite ya existentes

`CalculadoraPreciosTests` ya muestra el estilo: una prueba por regla y casos límite (4 y 5 pizzas para el descuento; 3 y 3,1 km para el envío; 0 y 8,5 km fuera de zona).
