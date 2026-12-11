# Unidad 7 — Causa raíz, CI/CD y métricas

## A. Análisis de causa raíz (DEF-04)

**Problema (con datos):** después de crear la estructura del proyecto con `dotnet new`, el archivo `src/Pizzeria.Api/Program.cs` tenía solo 6 líneas ("Hello World!") en vez de los endpoints del sistema. La API compilaba, pero no tenía ninguna ruta del negocio.

**5 porqués:**
1. ¿Por qué la API no tenía endpoints? → Porque `Program.cs` tenía el contenido de la plantilla vacía.
2. ¿Por qué tenía el contenido de la plantilla? → Porque `dotnet new web` se ejecutó **después** de escribir `Program.cs`.
3. ¿Por qué la plantilla reemplazó el archivo existente? → Porque se usó la opción `--force`, que sobrescribe sin preguntar.
4. ¿Por qué se usó `--force`? → Para que el comando no fallara porque la carpeta ya existía.
5. ¿Por qué no se detectó con las pruebas? → Porque en ese momento ninguna prueba llamaba a la API (solo a la lógica de negocio).

**Causa raíz:** no había pruebas sobre la API, así que un archivo sobrescrito no hacía fallar nada.

**Acciones:**
| Acción | Tipo | Estado |
|---|---|---|
| Restaurar `Program.cs` | Corrección | Hecho |
| Crear la estructura con plantillas **antes** de escribir código, sin `--force` | Prevención (proceso) | Adoptado |
| Pruebas de integración de la API (`ApiIntegracionTests`): si falta un endpoint, el pipeline queda en rojo | Prevención (detección) | Hecho |

> Para el informe, agrega también el análisis del **rojo provocado a propósito** en el taller de la Sesión 27 (romper una prueba, leer el registro, corregir).

## B. Pipeline de CI/CD

Archivo: `.github/workflows/ci.yml`. Se ejecuta en cada push y pull request a `main`.

| Paso | Qué hace |
|---|---|
| Descargar el código | `actions/checkout` |
| Instalar .NET 10 | `actions/setup-dotnet` |
| Restaurar y compilar | Si no compila, el pipeline se detiene |
| Ejecutar pruebas con cobertura | `dotnet test --collect:"XPlat Code Coverage"` |
| Generar reporte | ReportGenerator (HTML + resumen) |
| Mostrar resumen | El porcentaje aparece en el Summary de la ejecución |
| Guardar el reporte | Artefacto `reporte-cobertura` descargable |

Evidencias a capturar: ejecución en verde con todos los pasos, registro con el porcentaje de cobertura, una ejecución en rojo y su corrección.

## C. Métricas e indicadores del pipeline

Ver `Ficha_Indicadores_Sesion28.md`. Para el informe final, compara la ejecución #1 con la última:

| Indicador | Ejecución #1 | Última ejecución | Tendencia | Decisión |
|---|---|---|---|---|
| Pruebas totales | 57 | | | |
| Tasa de aprobación | 100 % | | | |
| Cobertura de líneas | 97,7 % | | | |
| Cobertura de ramas | 94,3 % | | | |
| Duración | 49 s | | | |
