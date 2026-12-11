# Unidad 3 — Pruebas de rendimiento (JMeter) y seguridad (OWASP ZAP)

> ⚠️ **Esta unidad la ejecutas tú.** El plan de JMeter y los pasos de ZAP están listos, pero los resultados (tablas y capturas) tienen que salir de tus propias ejecuciones. No inventes números: el docente puede pedirte que lo corras en vivo.

## Preparación

1. Levantar la aplicación:
   ```
   dotnet run --project src/Pizzeria.Api --urls http://localhost:5080
   ```
2. Abrir http://localhost:5080 y comprobar que carga el login.

## A. Prueba de carga con JMeter

Plan: `pruebas-rendimiento/PlanCarga_Pedidos.jmx`

| Elemento | Configuración |
|---|---|
| Thread Group | 20 usuarios, ramp-up 5 s, 10 vueltas (Sesión 9) |
| Una sola vez por usuario | `POST /api/auth/login` y guarda el token con un JSON Extractor |
| Por cada vuelta | `POST /api/pedidos` (delivery en efectivo, pizza y cantidad al azar) y `GET /api/reportes/ventas` |
| Aserción | El pedido debe responder 200 |
| Listeners | Summary Report y View Results Tree |

Pasos:
1. Abrir JMeter → **File → Open** → `PlanCarga_Pedidos.jmx`.
2. **Start** (Ctrl + R).
3. Captura del **Summary Report**.

Sin interfaz (más preciso, recomendado para el informe):
```
jmeter -n -t pruebas-rendimiento/PlanCarga_Pedidos.jmx -l resultados/carga.jtl -e -o resultados/reporte-carga
```

### Resultados (completar)

| Muestra | # Muestras | Promedio (ms) | Percentil 95 (ms) | Throughput (req/s) | Error % |
|---|---|---|---|---|---|
| POST /api/auth/login | | | | | |
| POST /api/pedidos | | | | | |
| GET /api/reportes/ventas | | | | | |

## B. Prueba de estrés (encontrar el límite)

Repetir cambiando la cantidad de usuarios sin editar el plan:
```
jmeter -n -t pruebas-rendimiento/PlanCarga_Pedidos.jmx -Jusuarios=50 -Jrampup=5 -l resultados/estres-50.jtl
jmeter -n -t pruebas-rendimiento/PlanCarga_Pedidos.jmx -Jusuarios=100 -Jrampup=5 -l resultados/estres-100.jtl
jmeter -n -t pruebas-rendimiento/PlanCarga_Pedidos.jmx -Jusuarios=200 -Jrampup=5 -l resultados/estres-200.jtl
```

| Usuarios | Promedio (ms) | P95 (ms) | Throughput | Error % | ¿Responde bien? |
|---|---|---|---|---|---|
| 20 | | | | | |
| 50 | | | | | |
| 100 | | | | | |
| 200 | | | | | |

**Límite encontrado:** ______ usuarios (el primer nivel donde el error supera 1 % o el P95 pasa de 1 segundo).

Interpretación sugerida (completar con tus datos): qué métrica se degradó primero, por qué (la base SQLite escribe un pedido a la vez) y qué harías (índices, pasar a SQL Server/PostgreSQL, caché del reporte).

## C. Seguridad con OWASP ZAP

1. Con la aplicación corriendo, abrir ZAP → **Automated Scan**.
2. URL: `http://localhost:5080` → **Attack**.
3. Al terminar, pestaña **Alerts** → captura y **Report → Generate HTML Report**.

Para que ZAP también ataque la API con sesión: **Tools → Options → Replacer** → agregar una regla que añada la cabecera `Authorization: Bearer <token>` (el token se obtiene iniciando sesión en la pantalla y copiándolo desde las herramientas de desarrollador → Application → Session Storage).

### Controles de seguridad que ya tiene el sistema

| Control | Riesgo OWASP Top 10 (2021) | Evidencia automatizada |
|---|---|---|
| Todo `/api` exige token; sin token → 401 | A01 Broken Access Control / A07 Identification and Authentication Failures | `EndpointsProtegidos_SinToken_Devuelven401`, `TokenFalso_Devuelve401` |
| Solo el admin modifica el menú → 403 | A01 Broken Access Control | `Cajero_NoPuedeModificarElMenu_Devuelve403` |
| Bloqueo tras 3 intentos fallidos | A07 | `IniciarSesion_TresIntentosFallidos_BloqueaLaCuenta` |
| Sesión vence a las 8 h; logout invalida el token | A07 | `ObtenerSesion_DespuesDeOchoHoras_LaSesionVence`, `Logout_InvalidaElToken` |
| Token aleatorio criptográfico de 256 bits | A02 Cryptographic Failures | `AuthService.Login` usa `RandomNumberGenerator` |
| Cabeceras `X-Content-Type-Options`, `X-Frame-Options`, `Content-Security-Policy`, `Referrer-Policy` | A05 Security Misconfiguration | `Respuestas_IncluyenCabecerasDeSeguridad` |
| La pantalla escapa los textos antes de mostrarlos | A03 Injection (XSS) | Función `esc()` en `wwwroot/app.js` |
| Entity Framework usa consultas parametrizadas | A03 Injection (SQL) | `RepositorioEf<T>` |

### Debilidades conocidas (para discutir en el informe)

| Debilidad | Riesgo | Mejora propuesta |
|---|---|---|
| Las contraseñas de demo están en el código y sin hash | A02 / A07 | Guardar usuarios en la base con hash (BCrypt o ASP.NET Identity) |
| Se usa HTTP, no HTTPS | A02 | Activar HTTPS y HSTS en producción |
| Sin límite de peticiones por IP | A04 Insecure Design | Rate limiting de ASP.NET Core en `/api/auth/login` |
| El bloqueo de cuenta permite que alguien bloquee a un cajero a propósito | A04 | Bloqueo temporal (15 min) en vez de permanente |

### Hallazgos de ZAP (completar)

| Alerta | Riesgo (ZAP) | URL | Relación con OWASP Top 10 | ¿Qué se hizo? |
|---|---|---|---|---|
| | | | | |
