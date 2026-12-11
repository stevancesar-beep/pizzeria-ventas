using Pizzeria.Core.Data;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Services;

// API web de la pizzería. Sirve para la demo y como objetivo de JMeter (carga/estrés)
// y de OWASP ZAP (seguridad). Los datos se guardan en memoria (fake).
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IPedidoRepositorio, PedidoRepositorioEnMemoria>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<PedidoService>(sp => new PedidoService(sp.GetRequiredService<IPedidoRepositorio>()));
builder.Services.AddSingleton<ReporteVentasService>();

var app = builder.Build();

app.MapGet("/", () => "Pizzeria API - Construccion y Prueba de Software");

// Módulo 1: login
app.MapPost("/api/auth/login", (LoginRequest req, AuthService auth) =>
{
    var resultado = auth.IniciarSesion(req.Usuario, req.Contrasena);
    return resultado == "Sesion iniciada" ? Results.Ok(new { mensaje = resultado }) : Results.BadRequest(new { mensaje = resultado });
});

// Módulo 2 (central): registrar pedido local o delivery
app.MapPost("/api/pedidos", (PedidoRequest req, PedidoService servicio) =>
{
    var (mensaje, pedido) = servicio.RegistrarPedido(req.Cliente, req.CantidadPizzas, req.Tamano,
        req.UsuarioLogueado, req.TipoPedido, req.DistanciaKm, req.MedioDePago);

    return pedido is null ? Results.BadRequest(new { mensaje }) : Results.Ok(new { mensaje, pedido });
});

app.MapGet("/api/pedidos", (IPedidoRepositorio repo) => Results.Ok(repo.ObtenerTodos()));

// Módulo 3: reportes de ventas
app.MapGet("/api/reportes/ventas", (ReporteVentasService reportes) => Results.Ok(new
{
    totalHoy = reportes.TotalVendidoDelDia(DateTime.Now),
    porTipo = reportes.VentasPorTipo(),
    pizzasVendidas = reportes.PizzasVendidas(),
    ticketPromedio = reportes.TicketPromedio()
}));

app.MapGet("/api/reportes/historial/{cliente}", (string cliente, ReporteVentasService reportes) =>
    Results.Ok(reportes.HistorialCliente(cliente)));

app.Run();

public record LoginRequest(string Usuario, string Contrasena);

public record PedidoRequest(string Cliente, int CantidadPizzas, string Tamano, bool UsuarioLogueado,
    string TipoPedido, decimal DistanciaKm, string MedioDePago);

public partial class Program { }
