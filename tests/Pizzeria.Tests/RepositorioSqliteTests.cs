using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pizzeria.Api.Data;
using Pizzeria.Core.Data;
using Pizzeria.Core.Models;
using Pizzeria.Core.Services;
using Xunit;

// Pruebas de integración con la base de datos real (SQLite en memoria):
// comprueban que lo que se guarda con Entity Framework se lee igual.
public class RepositorioSqliteTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly PizzeriaDbContext _contexto;

    public RepositorioSqliteTests()
    {
        _conexion = new SqliteConnection("DataSource=:memory:");
        _conexion.Open();
        _contexto = new PizzeriaDbContext(new DbContextOptionsBuilder<PizzeriaDbContext>().UseSqlite(_conexion).Options);
        _contexto.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public void Pedido_SeGuardaYSeLeeConDecimalesYEstado()
    {
        var repo = new PedidoRepositorioEf(_contexto);

        repo.Agregar(new Pedido { Cliente = "Ana", TipoPedido = "delivery", Total = 104.50m, Estado = EstadoPedido.EnCamino, Fecha = DateTime.Now });
        _contexto.ChangeTracker.Clear();   // obliga a leer de la base, no de memoria
        var leido = repo.ObtenerPorId(1)!;

        Assert.Equal(104.50m, leido.Total);
        Assert.Equal(EstadoPedido.EnCamino, leido.Estado);
    }

    [Fact]
    public void Actualizar_PersisteElCambio()
    {
        var repo = new RepositorioEf<Pizza>(_contexto);
        repo.Agregar(new Pizza { Nombre = "Americana", Recargo = 0 });

        var pizza = repo.ObtenerPorId(1)!;
        pizza.Recargo = 2.5m;
        repo.Actualizar(pizza);
        _contexto.ChangeTracker.Clear();

        Assert.Equal(2.5m, repo.ObtenerPorId(1)!.Recargo);
    }

    [Fact]
    public void CatalogoService_ConSqlite_RechazaNombreDuplicado()
    {
        var catalogo = new CatalogoService(new RepositorioEf<Pizza>(_contexto));
        catalogo.AgregarPizza("Hawaiana", "", 2);

        var (mensaje, _) = catalogo.AgregarPizza("hawaiana", "", 2);

        Assert.Equal("Error: ya existe una pizza con ese nombre", mensaje);
        Assert.Single(catalogo.ListarTodas());
    }

    [Fact]
    public void DatosIniciales_CargaMenuYRepartidoresUnaSolaVez()
    {
        var pizzas = new RepositorioEf<Pizza>(_contexto);
        var repartidores = new RepositorioEf<Repartidor>(_contexto);

        DatosIniciales.Cargar(pizzas, repartidores);
        DatosIniciales.Cargar(pizzas, repartidores);   // la segunda vez no duplica

        Assert.Equal(5, pizzas.ObtenerTodos().Count);
        Assert.Equal(2, repartidores.ObtenerTodos().Count);
    }

    [Fact]
    public void RepositorioEnMemoria_ActualizarInexistente_LanzaExcepcion()
    {
        var repo = new RepositorioEnMemoria<Pizza>();

        Assert.Throws<InvalidOperationException>(() => repo.Actualizar(new Pizza { Id = 7 }));
    }
}

// La API completa usando SQLite (como en producción), con un archivo temporal.
public class ApiConSqliteTests : IDisposable
{
    private readonly string _archivo = Path.Combine(Path.GetTempPath(), $"pizzeria-test-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_archivo)) File.Delete(_archivo);
    }

    private async Task<HttpClient> ClienteAdmin()
    {
        var cliente = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:Pizzeria", $"Data Source={_archivo}"))
            .CreateClient();
        var login = await (await cliente.PostAsJsonAsync("/api/auth/login", new { usuario = "admin", contrasena = "Admin12345" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("token").GetString());
        return cliente;
    }

    [Fact]
    public async Task Admin_GestionaElMenuSobreSqlite()
    {
        var cliente = await ClienteAdmin();

        var recargo = await cliente.PutAsJsonAsync("/api/menu/1/recargo", new { recargo = 1.5 });
        var agotar = await cliente.PutAsJsonAsync("/api/menu/1/disponible", new { disponible = false });
        var disponibles = await cliente.GetFromJsonAsync<JsonElement>("/api/menu");
        var todas = await cliente.GetFromJsonAsync<JsonElement>("/api/menu/todas");

        Assert.Equal(HttpStatusCode.OK, recargo.StatusCode);
        Assert.Equal(HttpStatusCode.OK, agotar.StatusCode);
        Assert.Equal(4, disponibles.GetArrayLength());
        Assert.Equal(5, todas.GetArrayLength());
    }

    [Fact]
    public async Task Pedido_SeGuardaEnSqliteYApareceEnElHistorial()
    {
        var cliente = await ClienteAdmin();
        var pedido = new
        {
            cliente = "Rosa", telefono = "", direccion = "", pizzaId = 2, cantidadPizzas = 1,
            tamano = "personal", tipoPedido = "local", distanciaKm = 0, medioDePago = "efectivo"
        };

        var resp = await cliente.PostAsJsonAsync("/api/pedidos", pedido);
        var historial = await cliente.GetFromJsonAsync<JsonElement>("/api/reportes/historial/rosa");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(1, historial.GetArrayLength());
        Assert.Equal(20m, historial[0].GetProperty("total").GetDecimal());   // 18 + 2 de recargo
    }

    [Fact]
    public async Task Admin_DesbloqueaUnaCuenta()
    {
        var cliente = await ClienteAdmin();

        var resp = await cliente.PostAsync("/api/auth/desbloquear/cajero1", null);
        var noExiste = await cliente.PostAsync("/api/auth/desbloquear/nadie", null);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noExiste.StatusCode);
    }

    [Fact]
    public async Task Repartidores_ListaLosIniciales()
    {
        var cliente = await ClienteAdmin();

        var repartidores = await cliente.GetFromJsonAsync<JsonElement>("/api/repartidores");

        Assert.Equal(2, repartidores.GetArrayLength());
    }
}
