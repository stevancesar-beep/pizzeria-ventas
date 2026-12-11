# Unidad 1 — Estrategia, planificación y casos de prueba

Sistema: **Pizzería — Control de ventas (local y delivery)**.

## 1. Estrategia de pruebas

Se combinan las tres estrategias vistas en la Sesión 1:

| Estrategia | Cómo se aplica en la pizzería |
|---|---|
| **Basada en riesgo** (por dónde empezar) | Primero se prueba lo que cuesta dinero o clientes si falla: el **registro y cobro del pedido** (montos, descuentos, envío, pasarela de pago) y el **login** (protege todo el sistema). Los reportes y el menú van después. |
| **Basada en requisitos** (que nada quede sin probar) | Cada regla de negocio escrita en los comentarios de cada servicio (`PedidoService`, `CalculadoraPrecios`, `AuthService`, etc.) tiene al menos un caso de prueba automatizado. |
| **Exploratoria** (lo que nadie escribió) | Sesiones de 20 minutos usando la pantalla como cajero: pedidos con datos extraños, dos pestañas a la vez, volver atrás, sesión vencida. Los hallazgos se anotan en el registro de defectos (U6). |

**Justificación:** el módulo central maneja dinero (precio, descuento, envío y cobro con tarjeta/Yape). Un error ahí cobra mal a un cliente real; un error en el listado del menú casi no tiene impacto. Por eso el esfuerzo se concentra en pedidos y login.

### Niveles de prueba
| Nivel | Herramienta | Qué cubre |
|---|---|---|
| Unitarias | xUnit | Reglas de cada servicio en aislamiento |
| Con dobles de prueba | Moq + fake en memoria | Pasarela de pago, SMS al repartidor, repositorio |
| Integración | `WebApplicationFactory` + SQLite en memoria | API completa por HTTP y base de datos real |
| Rendimiento | JMeter | Carga y estrés sobre `POST /api/pedidos` |
| Seguridad | OWASP ZAP + pruebas de 401/403 | Autenticación, roles, cabeceras |
| Usabilidad | Heurísticas de Nielsen, walkthrough, SUS | Pantalla del cajero |

## 2. Plan y estimación del esfuerzo

Técnica: **puntos de prueba** (se cuentan entradas, salidas y condiciones de cada módulo) contrastados con **juicio experto**.

| Módulo | Entradas | Condiciones / reglas | Salidas | Esfuerzo | Justificación |
|---|---|---|---|---|---|
| Pedidos (central) | 9 (cliente, teléfono, dirección, pizza, cantidad, tamaño, tipo, distancia, pago) | 8 (rango de cantidad, sesión, tipo, zona, pago, dirección, teléfono, cobro) | Pedido con subtotal, envío, total, estado | **Alto** | Maneja dinero y tiene más combinaciones (tabla de decisión) |
| Precios (calculadora) | 4 (tamaño, cantidad, recargo, distancia) | 5 (precio por tamaño, descuento, recargo, tramos de envío, errores) | Subtotal y envío | **Alto** | Un error de cálculo afecta a todos los pedidos |
| Login | 2 | 4 (vacíos, longitud, bloqueo, vencimiento de sesión) | Token y rol | **Medio** | Pocas entradas pero crítico para seguridad |
| Estados del pedido | 2 (pedido, nuevo estado) | 6 transiciones + cancelación | Estado nuevo | **Medio** | Máquina de estados con varias combinaciones |
| Reparto | 1 (pedido) | 5 (delivery, listo, cupo, SMS, entrega) | Asignación | **Medio** | Depende de un servicio externo (SMS) |
| Menú | 3 | 3 (nombre, recargo, duplicado) | Pizza | **Bajo** | Lo usa solo el administrador |
| Clientes | 3 | 3 (nombre, teléfono, duplicado) | Cliente | **Bajo** | Datos de apoyo |
| Reportes | 0 | 2 (excluir cancelados, top) | Resúmenes | **Bajo** | Solo lectura |

## 3. Casos de prueba del módulo central

Función: `PedidoService.ValidarPedido(cantidadPizzas, usuarioLogueado, tipoPedido, distanciaKm, medioDePago)`.

### 3.1 Partición de equivalencia

| Campo | Clase válida | Clases inválidas |
|---|---|---|
| cantidadPizzas | 1 a 10 | menor a 1 · mayor a 10 |
| tipoPedido | "local", "delivery" | cualquier otro texto |
| distanciaKm (solo delivery) | mayor a 0 y hasta 8 | 0 o negativa · mayor a 8 |
| medioDePago | "efectivo", "tarjeta", "yape" | cualquier otro |
| teléfono (delivery) | 9 dígitos que empiezan con 9 | 8 dígitos · 10 dígitos · no empieza con 9 · letras · vacío |

### 3.2 Valores límite

| Campo | Valores probados | Resultado esperado |
|---|---|---|
| cantidadPizzas | 0 · **1** · **10** · 11 | error · válido · válido · error |
| distanciaKm | 0 · **0.1** · **8** · 8.1 | error · válido · válido · error |
| descuento por volumen | **4** · **5** pizzas | sin descuento · 10 % |
| tramo de envío | **3** km · 3.1 km | S/ 5 · S/ 8 |
| contraseña | 7 · **8** · **20** · 21 caracteres | error · válida · válida · error |
| nombre de pizza | 2 · **3** · **40** · 41 caracteres | error · válido · válido · error |
| motivo de cancelación | 4 · **5** caracteres | error · válido |

### 3.3 Tabla de decisión (registro de pedido)

| Regla | Sesión iniciada | Tipo | Dentro de zona | Pago válido | Resultado |
|---|---|---|---|---|---|
| R1 | Sí | local | (no aplica) | Sí | Pedido registrado |
| R2 | Sí | delivery | Sí | Sí | Pedido registrado |
| R3 | **No** | delivery | Sí | Sí | Error: sesión no iniciada |
| R4 | Sí | delivery | **No** | Sí | Error: dirección fuera de la zona de reparto |
| R5 | Sí | delivery | Sí | **No** | Error: medio de pago inválido |
| R6 | Sí | **otro** | — | Sí | Error: tipo de pedido inválido |

Automatizada en `PedidoServiceTests.ValidarPedido_TablaDeDecision`.

### 3.4 Casos de los cuatro enfoques

| ID | Enfoque | Caso | Esperado | Dónde |
|---|---|---|---|---|
| CP-F01 | Funcional | Delivery 2 familiares Pepperoni a 4,5 km con Yape | Total S/ 104 | `RegistroCompletoTests` |
| CP-F02 | Funcional | Pago con tarjeta rechazado por la pasarela | No se guarda el pedido | `RegistroCompletoTests` |
| CP-F03 | Funcional | Flujo Recibido → … → Entregado por la API | 200 en cada paso | `ApiIntegracionTests` |
| CP-R01 | Rendimiento | 20 cajeros, rampa de 5 s, 10 pedidos cada uno | Error % = 0, promedio bajo 500 ms | `pruebas-rendimiento/PlanCarga_Pedidos.jmx` |
| CP-R02 | Rendimiento (estrés) | Subir usuarios hasta que Error % > 1 % | Encontrar el límite | U3 |
| CP-S01 | Seguridad | Llamar `/api/pedidos` sin token | 401 | `ApiIntegracionTests` |
| CP-S02 | Seguridad | Cajero intenta agregar pizza | 403 | `ApiIntegracionTests` |
| CP-S03 | Seguridad | 3 contraseñas erróneas | Cuenta bloqueada | `AuthServiceTests` |
| CP-S04 | Seguridad | Nombre de cliente `<script>alert(1)</script>` | Se muestra como texto, no se ejecuta | Prueba manual + ZAP |
| CP-U01 | Usabilidad | Cajero nuevo registra un delivery sin ayuda | Menos de 1 minuto, sin errores | U4 |
| CP-U02 | Usabilidad | El total se actualiza al cambiar cantidad | Visible antes de confirmar | U4 |
