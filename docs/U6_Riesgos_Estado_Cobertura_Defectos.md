# Unidad 6 — Riesgos, informe de estado, cobertura y defectos

## A. Matriz de riesgos del proyecto

Probabilidad e impacto de 1 (bajo) a 3 (alto). Nivel = P × I.

| ID | Riesgo | P | I | Nivel | Mitigación con pruebas |
|---|---|---|---|---|---|
| R1 | Se cobra un monto incorrecto (descuento, recargo o envío mal calculado) | 2 | 3 | **6 Alto** | Pruebas de límites en `CalculadoraPreciosTests`; mock verifica el monto exacto enviado a la pasarela |
| R2 | Se guarda un pedido cuyo pago fue rechazado | 2 | 3 | **6 Alto** | `RegistrarPedido_PagoRechazado_NoGuardaElPedido` |
| R3 | Alguien sin sesión registra o ve pedidos | 2 | 3 | **6 Alto** | Pruebas 401/403 de la API; escaneo ZAP |
| R4 | Pedido delivery sin dirección o con celular erróneo (no llega) | 2 | 2 | 4 Medio | Partición del teléfono y validación de dirección |
| R5 | El sistema se pone lento en hora punta (viernes noche) | 2 | 2 | 4 Medio | JMeter: carga y estrés |
| R6 | Un pedido salta de estado (p. ej. "Entregado" sin salir a reparto) | 1 | 2 | 2 Bajo | Tabla de transiciones en `EstadoPedidoServiceTests` |
| R7 | El repartidor no se entera del pedido (falla el SMS) | 1 | 2 | 2 Bajo | Mock del notificador: si falla, no se asigna |
| R8 | Reportes inflados por contar pedidos cancelados | 1 | 2 | 2 Bajo | `Reportes_NoCuentanLosPedidosCancelados` |

## B. Informe de estado de pruebas (para el dueño de la pizzería)

**Proyecto:** Pizzería — Control de ventas · **Fecha:** ____ · **Ejecución CI:** #__

**Resumen en una línea:** el sistema está listo para una prueba piloto en el local; quedan pendientes las pruebas de carga con usuarios reales y la evaluación con cajeros.

| Indicador | Valor | Semáforo |
|---|---|---|
| Pruebas automatizadas | ___ de ___ pasan | 🟢 |
| Cobertura de líneas / ramas | ___ % / ___ % | 🟢 |
| Defectos abiertos críticos | 0 | 🟢 |
| Defectos abiertos menores | ___ | 🟡 |
| Prueba de carga (20 usuarios) | Error ___ %, P95 ___ ms | ⬜ pendiente |
| Escaneo de seguridad ZAP | ___ alertas altas | ⬜ pendiente |
| SUS con usuarios | ___ / 100 | ⬜ pendiente |

**Lo que ya está probado:** cálculo de precios, cobro, registro de pedidos local y delivery, estados, reparto, login y permisos.
**Riesgos que siguen abiertos:** contraseñas sin hash y sin HTTPS (ver U3).
**Recomendación:** ___

## C. Cobertura de código

Se mide en cada push con Coverlet + ReportGenerator (artefacto `reporte-cobertura` en GitHub Actions).

Análisis de lo no cubierto (revisar el reporte HTML de la última ejecución):

| Clase | Qué no se cubre | ¿Por qué? | ¿Se agrega prueba? |
|---|---|---|---|
| `Program` (API) | Algunas ramas de mensajes de error | Rutas de error poco probables | Opcional |
| `Validaciones` | Rama de texto `null` | La API nunca envía null porque usa cadenas vacías | No, bajo riesgo |
| | | | |

## D. Registro de defectos

Defectos reales encontrados mientras se construía y probaba el sistema.

| ID | Título | Módulo | Cómo se encontró | Severidad | Prioridad | Estado |
|---|---|---|---|---|---|---|
| DEF-01 | El caso "pago rechazado" no se podía demostrar: la pasarela simulada aprobaba hasta S/ 500 y el pedido más caro posible es S/ 459 | Pagos (API) | Prueba exploratoria del flujo completo | Menor | Media | Corregido: límite S/ 400 + prueba `Pedido_TarjetaPorEncimaDelLimite_PagoRechazado` |
| DEF-02 | En pantallas angostas el menú superior se apilaba en vertical y tapaba el formulario | Pantalla | Prueba visual en ventana pequeña | Menor | Baja | Corregido en `styles.css` (menú con desplazamiento horizontal) |
| DEF-03 | El constructor de `AuthService` con usuarios propios no tenía ninguna prueba (cobertura de líneas 86 %) | Login | Reporte de cobertura, ejecución #1 | Trivial | Baja | Corregido: `ConstructorConUsuariosPropios_LosUsaComoCajeros` |
| DEF-04 | `Program.cs` de la API fue reemplazado por la plantilla vacía al crear el proyecto | Configuración | Al revisar los archivos antes de compilar | Mayor | Alta | Corregido; ver análisis de causa raíz (U7) |
| | | | | | | |

Severidad = cuánto daño hace · Prioridad = qué tan pronto hay que arreglarlo.
Agrega aquí lo que encuentres en tus pruebas exploratorias, de usabilidad, JMeter y ZAP.
