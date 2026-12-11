# Ficha de indicadores de mi proyecto

Construcción y Prueba de Software · Sesión 28 · Métricas e indicadores de calidad

**Integrantes:** Stevan César Gómez Bustinza (trabajo individual: mi pareja se retiró de la carrera)   **Grupo:** ____
**Proyecto:** Pizzería — Control de ventas (local y delivery)
**Repositorio:** `https://github.com/<tu-usuario>/pizzeria-ventas`  ← completar
**Fecha de la ejecución:** ____  ← completar con la fecha de la ejecución en Actions

> ⚠️ Los valores de pruebas y cobertura salen de la ejecución local con los mismos comandos del pipeline (`dotnet test --collect:"XPlat Code Coverage"`). Cuando corra el pipeline en GitHub Actions, verificar que coinciden y completar **Duración** con la que muestra la pestaña Actions.

## 1. Números reales de mi última ejecución

| Indicador | Valor real | Qué significa (una frase) |
|---|---|---|
| Resultado de la ejecución (verde o rojo) | Verde ← confirmar en Actions | Todos los pasos del pipeline (compilar, probar, cobertura) terminaron sin error. |
| Duración de la ejecución | ____ ← copiar de Actions | Cuánto tarda el pipeline completo en darnos respuesta después de un push. |
| Pruebas totales | 57 | La suite tiene 57 casos (contando cada `InlineData` de los `[Theory]`). |
| Pruebas pasadas | 57 | Ninguna prueba encontró un comportamiento distinto al esperado. |
| Pruebas fallidas | 0 | No hay reglas de negocio rotas en esta versión. |
| Tasa de aprobación (pasadas ÷ total × 100) | 57 ÷ 57 × 100 = **100 %** | Toda la suite pasa; se puede integrar el cambio. |
| Cobertura de líneas | **97,7 %** (168 de 172) | Casi todo el código de `Pizzeria.Core` se ejecuta al correr las pruebas. |
| Cobertura de ramas | **94,3 %** (66 de 70) | Faltan 4 caminos de decisiones (`if`) por recorrer. |

Cobertura por clase (reporte HTML del artefacto `reporte-cobertura`):

| Clase | Líneas | Ramas |
|---|---|---|
| `PedidoService` (módulo central) | 100 % | 94 % |
| `CalculadoraPrecios` | 100 % | 94 % |
| `AuthService` (login) | 86 % | 94 % |
| `ReporteVentasService` | 100 % | 100 % |

## 2. Dos cadenas: pregunta → indicador → decisión

| N.° | Pregunta | Indicador | Decisión concreta |
|---|---|---|---|
| 1 | ¿Nuestras pruebas recorren todas las decisiones del módulo de pedidos? | Cobertura de ramas de `PedidoService` (94 %) | Revisar en el reporte HTML qué rama falta y agregar el caso de prueba que la recorra antes del Avance 1. |
| 2 | ¿El login está probado tan a fondo como el resto? | Cobertura de líneas de `AuthService` (86 %, la más baja) | Agregar pruebas para el constructor con usuarios propios y el caso de usuario inexistente, porque el login protege todo el sistema. |

## 3. Umbral de cobertura que propongo

Cobertura mínima que aceptaría para subir un cambio: **85 %** (X) ramas

¿Por qué ese valor? El módulo de pedidos maneja dinero (cobros con tarjeta o Yape y costos de envío): un camino sin probar puede cobrar mal a un cliente. Por eso uso ramas y no líneas, que es la medida más exigente. Hoy el proyecto tiene 94,3 %, así que 85 % deja margen para crecer sin bloquear cada cambio, pero avisa si alguien sube código nuevo sin pruebas.

## 4. Mirando la tendencia

| Indicador | Ejecución anterior | Ejecución actual | ¿Sube, baja o igual? |
|---|---|---|---|
| Cobertura de líneas | — (primera ejecución) | 97,7 % | — |
| Cobertura de ramas | — (primera ejecución) | 94,3 % | — |
| Duración | — | ____ | — |

(Si hago la práctica de la Sesión 27 de romper una prueba y volver a verde, la ejecución en rojo sirve como "anterior".)

## 5. Mi conclusión

El indicador que más me preocupa es la cobertura de ramas, porque es la que muestra qué decisiones del código nunca se probaron, aunque la tasa de aprobación sea 100 %. Antes del Avance 1 (lunes 14) voy a cubrir las ramas que faltan en `PedidoService` y `AuthService` y comprobar que el pipeline sigue en verde.
