# Guía del informe final y la exposición

Mapa entre la pre-rúbrica del docente (Sesiones 31 y 32) y lo que hay en el repositorio.

| Unidad (rúbrica) | Documento | Ya está | Te falta hacer a ti |
|---|---|---|---|
| U1 Estrategia, plan, casos | `U1_Estrategia_Plan_y_Casos.md` | Estrategia, estimación, partición, límites, tabla de decisión, casos de los 4 enfoques | Revisarlo y pasarlo al formato del informe |
| U2 xUnit + Moq | `U2_Automatizacion_y_Mocks.md` | Suite completa, stub/mock/fake explicados | Captura del Explorador de pruebas en verde |
| U3 JMeter + ZAP | `U3_Rendimiento_y_Seguridad.md` + `pruebas-rendimiento/` | Plan `.jmx`, pasos, controles de seguridad | **Ejecutar JMeter (carga y estrés) y ZAP**, llenar tablas, capturas |
| U4 Usabilidad | `U4_Usabilidad_UX.md` | Heurísticas y walkthrough iniciales, formulario SUS | **Prueba con 3-5 personas**, calcular SUS, revisar heurísticas |
| U5 Ciclo de vida + TDD | `U5_Ciclo_de_Vida_y_TDD.md` | Enfoque iterativo, kata propuesta | **Hacer la kata con capturas rojo/verde/refactor** |
| U6 Riesgos, estado, cobertura, defectos | `U6_Riesgos_Estado_Cobertura_Defectos.md` | Matriz de riesgos, 4 defectos reales, plantilla de informe de estado | Completar números, análisis del reporte de cobertura, defectos que encuentres |
| U7 Causa raíz, CI, métricas | `U7_Causa_Raiz_CI_y_Metricas.md` + `Ficha_Indicadores_Sesion28.md` | Causa raíz real, pipeline, ficha | Ejercicio rojo → verde con capturas; tabla de tendencia |

## Guion sugerido para la exposición (rúbrica de 20 puntos)

1. **Proyecto y contexto (2 pts):** qué hace, para quién (pizzería con local y delivery), objetivo de las pruebas (no cobrar mal, que el pedido llegue).
2. **Demo en vivo (4 pts):** registrar un delivery en la pantalla → avanzarlo hasta entregado → mostrar el reporte → `dotnet test` → pestaña Actions en verde → reporte de cobertura.
3. **Pruebas aplicadas (4 pts):** recorrer U1 a U7 diciendo *por qué* se eligió cada técnica (usa la columna "Justificación" de U1 y la matriz de riesgos).
4. **Resultados y lecciones (3 pts):** números de cobertura, defectos encontrados, resultados de JMeter, qué decidiste con ellos.
5. **Preguntas (4 pts):** prepárate para explicar cualquier prueba. Ejemplos de preguntas probables:
   - ¿Por qué 0, 1, 10 y 11 en la cantidad de pizzas?
   - ¿Cuál es la diferencia entre el `Setup` y el `Verify` en `RegistrarPedido_PagoAprobado_CobraElTotalYGuarda`?
   - ¿Por qué el repositorio en memoria es un fake y no un mock?
   - ¿Qué pasa si quito la prueba de 8,1 km? ¿Qué rama queda sin cubrir?
   - ¿Por qué cobertura alta no significa que no haya errores?

## Cómo correr todo

```
dotnet test Pizzeria.slnx
dotnet run --project src/Pizzeria.Api --urls http://localhost:5080
```

Usuarios de demostración: `cajero1` / `Pizza2026` (cajero) · `admin` / `Admin12345` (administrador).
