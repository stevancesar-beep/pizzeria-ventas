using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Pizzeria.Api.Data;
using Pizzeria.Api.Servicios;
using Pizzeria.Core.Data;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;
using Pizzeria.Core.Services;

// API web + pantalla de la pizzería (wwwroot). Sirve para la demo en vivo,
// como objetivo de JMeter (carga/estrés) y de OWASP ZAP (seguridad).
var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// "Sqlite" (por defecto, archivo pizzeria.db) o "Memoria" (pruebas de integración).
var almacenamiento = builder.Configuration["Almacenamiento"] ?? "Sqlite";
if (almacenamiento == "Memoria")
{
    builder.Services.AddSingleton<IPedidoRepositorio, PedidoRepositorioEnMemoria>();
    builder.Services.AddSingleton<IRepositorio<Pizza>, RepositorioEnMemoria<Pizza>>();
    builder.Services.AddSingleton<IRepositorio<Cliente>, RepositorioEnMemoria<Cliente>>();
    builder.Services.AddSingleton<IRepositorio<Repartidor>, RepositorioEnMemoria<Repartidor>>();
}
else
{
    var cadena = builder.Configuration.GetConnectionString("Pizzeria") ?? "Data Source=pizzeria.db";
    builder.Services.AddDbContext<PizzeriaDbContext>(o => o.UseSqlite(cadena));
    builder.Services.AddScoped<IPedidoRepositorio, PedidoRepositorioEf>();
    builder.Services.AddScoped<IRepositorio<Pizza>, RepositorioEf<Pizza>>();
    builder.Services.AddScoped<IRepositorio<Cliente>, RepositorioEf<Cliente>>();
    builder.Services.AddScoped<IRepositorio<Repartidor>, RepositorioEf<Repartidor>>();
}

builder.Services.AddSingleton<AuthService>();
builder.Services.AddScoped<IPasarelaPago, PasarelaPagoSimulada>();
builder.Services.AddScoped<INotificacionService, NotificacionSimulada>();
builder.Services.AddScoped(sp => new PedidoService(sp.GetRequiredService<IPedidoRepositorio>(), sp.GetRequiredService<IPasarelaPago>()));
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddScoped<ClienteService>();
builder.Services.AddScoped<EstadoPedidoService>();
builder.Services.AddScoped<RepartidorService>();
builder.Services.AddScoped<ReporteVentasService>();

var app = builder.Build();

// Crear la base de datos y cargar el menú inicial.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetService<PizzeriaDbContext>()?.Database.EnsureCreated();
    DatosIniciales.Cargar(scope.ServiceProvider.GetRequiredService<IRepositorio<Pizza>>(),
                          scope.ServiceProvider.GetRequiredService<IRepositorio<Repartidor>>());
}

// Cabeceras de seguridad (hallazgos típicos de OWASP ZAP si faltan).
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'";
    await next();
});

// Autenticación por token: todo /api excepto el login exige "Authorization: Bearer <token>".
app.Use(async (ctx, next) =>
{
    var ruta = ctx.Request.Path.Value ?? "";
    if (ruta.StartsWith("/api") && !ruta.StartsWith("/api/auth/login"))
    {
        var auth = ctx.RequestServices.GetRequiredService<AuthService>();
        var cabecera = ctx.Request.Headers.Authorization.ToString();
        var token = cabecera.StartsWith("Bearer ") ? cabecera["Bearer ".Length..] : null;
        var sesion = auth.ObtenerSesion(token);
        if (sesion is null)
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(new { mensaje = "Error: sesion no iniciada" });
            return;
        }
        ctx.Items["sesion"] = sesion;
    }
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();

static Sesion SesionDe(HttpContext ctx) => (Sesion)ctx.Items["sesion"]!;

static IResult Respuesta(string mensaje, object? datos = null)
{
    if (!mensaje.StartsWith("Error"))
        return Results.Ok(new { mensaje, datos });

    return mensaje.Contains("no encontrad")
        ? Results.NotFound(new { mensaje })
        : Results.BadRequest(new { mensaje });
}

static IResult SoloAdmin() => Results.Json(new { mensaje = "Error: solo el administrador puede hacer esto" }, statusCode: 403);

// ---------- Módulo 1: login ----------
app.MapPost("/api/auth/login", (LoginRequest req, AuthService auth) =>
{
    var (mensaje, token, rol) = auth.Login(req.Usuario, req.Contrasena);
    return token is null ? Results.BadRequest(new { mensaje }) : Results.Ok(new { mensaje, token, rol, usuario = req.Usuario });
});

app.MapPost("/api/auth/logout", (HttpContext ctx, AuthService auth) =>
{
    var token = ctx.Request.Headers.Authorization.ToString()["Bearer ".Length..];
    auth.CerrarSesion(token);
    return Results.Ok(new { mensaje = "Sesion cerrada" });
});

app.MapPost("/api/auth/desbloquear/{usuario}", (string usuario, HttpContext ctx, AuthService auth) =>
    SesionDe(ctx).Rol != "admin" ? SoloAdmin() : Respuesta(auth.Desbloquear(usuario)));

// ---------- Módulo 4: menú ----------
app.MapGet("/api/menu", (CatalogoService catalogo) => Results.Ok(catalogo.ListarDisponibles()));

app.MapGet("/api/menu/todas", (HttpContext ctx, CatalogoService catalogo) =>
    SesionDe(ctx).Rol != "admin" ? SoloAdmin() : Results.Ok(catalogo.ListarTodas()));

app.MapPost("/api/menu", (PizzaRequest req, HttpContext ctx, CatalogoService catalogo) =>
{
    if (SesionDe(ctx).Rol != "admin") return SoloAdmin();
    var (mensaje, pizza) = catalogo.AgregarPizza(req.Nombre, req.Descripcion, req.Recargo);
    return Respuesta(mensaje, pizza);
});

app.MapPut("/api/menu/{id:int}/recargo", (int id, RecargoRequest req, HttpContext ctx, CatalogoService catalogo) =>
    SesionDe(ctx).Rol != "admin" ? SoloAdmin() : Respuesta(catalogo.CambiarRecargo(id, req.Recargo)));

app.MapPut("/api/menu/{id:int}/disponible", (int id, DisponibleRequest req, HttpContext ctx, CatalogoService catalogo) =>
    SesionDe(ctx).Rol != "admin" ? SoloAdmin() : Respuesta(catalogo.CambiarDisponibilidad(id, req.Disponible)));

// ---------- Módulo 5: clientes ----------
app.MapGet("/api/clientes", (ClienteService clientes) => Results.Ok(clientes.ListarTodos()));

app.MapGet("/api/clientes/{telefono}", (string telefono, ClienteService clientes) =>
    clientes.BuscarPorTelefono(telefono) is { } c ? Results.Ok(c) : Results.NotFound(new { mensaje = "Error: cliente no encontrado" }));

app.MapPost("/api/clientes", (ClienteRequest req, ClienteService clientes) =>
{
    var (mensaje, cliente) = clientes.Registrar(req.Nombre, req.Telefono, req.Direccion);
    return Respuesta(mensaje, cliente);
});

// ---------- Módulo 2 (central): pedidos ----------
SolicitudPedido? ArmarSolicitud(PedidoRequest req, CatalogoService catalogo, out string? error)
{
    error = null;
    var pizza = catalogo.ObtenerParaPedido(req.PizzaId);
    if (pizza is null)
    {
        error = "Error: la pizza no existe o esta agotada";
        return null;
    }

    return new SolicitudPedido
    {
        Cliente = req.Cliente ?? "",
        Telefono = req.Telefono ?? "",
        Direccion = req.Direccion ?? "",
        Sabor = pizza.Nombre,
        RecargoSabor = pizza.Recargo,
        CantidadPizzas = req.CantidadPizzas,
        Tamano = req.Tamano ?? "",
        UsuarioLogueado = true,   // el middleware ya exigió el token
        TipoPedido = req.TipoPedido ?? "",
        DistanciaKm = req.DistanciaKm,
        MedioDePago = req.MedioDePago ?? ""
    };
}

app.MapPost("/api/pedidos/cotizar", (PedidoRequest req, CatalogoService catalogo, PedidoService servicio) =>
{
    var solicitud = ArmarSolicitud(req, catalogo, out var error);
    if (solicitud is null) return Respuesta(error!);
    var (mensaje, pedido) = servicio.Cotizar(solicitud);
    return Respuesta(mensaje == "Pedido registrado" ? "Cotizacion lista" : mensaje, pedido);
});

app.MapPost("/api/pedidos", (PedidoRequest req, CatalogoService catalogo, PedidoService servicio) =>
{
    var solicitud = ArmarSolicitud(req, catalogo, out var error);
    if (solicitud is null) return Respuesta(error!);
    var (mensaje, pedido) = servicio.RegistrarPedido(solicitud);
    return Respuesta(mensaje, pedido);
});

app.MapGet("/api/pedidos", (bool? activos, IPedidoRepositorio repo, EstadoPedidoService estados) =>
    Results.Ok(activos == true ? estados.PedidosActivos() : repo.ObtenerTodos().OrderByDescending(p => p.Fecha).ToList()));

app.MapPut("/api/pedidos/{id:int}/estado", (int id, EstadoRequest req, EstadoPedidoService estados) =>
    Respuesta(estados.CambiarEstado(id, req.Estado)));

app.MapPost("/api/pedidos/{id:int}/cancelar", (int id, CancelarRequest req, EstadoPedidoService estados) =>
    Respuesta(estados.Cancelar(id, req.Motivo)));

// ---------- Módulo 7: reparto ----------
app.MapGet("/api/repartidores", (RepartidorService reparto) => Results.Ok(reparto.ListarTodos()));

app.MapPost("/api/pedidos/{id:int}/asignar", (int id, RepartidorService reparto) => Respuesta(reparto.AsignarRepartidor(id)));

app.MapPost("/api/pedidos/{id:int}/entregar", (int id, RepartidorService reparto) => Respuesta(reparto.RegistrarEntrega(id)));

// ---------- Módulo 3: reportes ----------
app.MapGet("/api/reportes/ventas", (ReporteVentasService reportes) => Results.Ok(new
{
    totalHoy = reportes.TotalVendidoDelDia(DateTime.Now),
    porTipo = reportes.VentasPorTipo(),
    pizzasVendidas = reportes.PizzasVendidas(),
    ticketPromedio = reportes.TicketPromedio(),
    cancelados = reportes.PedidosCancelados(),
    saboresMasVendidos = reportes.SaboresMasVendidos(5).Select(s => new { sabor = s.Sabor, cantidad = s.Cantidad })
}));

app.MapGet("/api/reportes/historial/{cliente}", (string cliente, ReporteVentasService reportes) =>
    Results.Ok(reportes.HistorialCliente(cliente)));

app.Run();

public record LoginRequest(string Usuario, string Contrasena);
public record PizzaRequest(string Nombre, string Descripcion, decimal Recargo);
public record RecargoRequest(decimal Recargo);
public record DisponibleRequest(bool Disponible);
public record ClienteRequest(string Nombre, string Telefono, string Direccion);
public record PedidoRequest(string? Cliente, string? Telefono, string? Direccion, int PizzaId, int CantidadPizzas,
    string? Tamano, string? TipoPedido, decimal DistanciaKm, string? MedioDePago);
public record EstadoRequest(EstadoPedido Estado);
public record CancelarRequest(string Motivo);

public partial class Program { }
