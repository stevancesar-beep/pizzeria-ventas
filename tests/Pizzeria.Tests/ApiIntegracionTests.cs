using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

// Pruebas de integración: levantan la API completa en memoria (sin SQLite) y la llaman por HTTP,
// como lo haría la pantalla web. Cada prueba usa su propia instancia, así no comparten datos.
public class ApiIntegracionTests
{
    private static HttpClient NuevoCliente()
    {
        var fabrica = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Almacenamiento", "Memoria"));
        return fabrica.CreateClient();
    }

    private static async Task<HttpClient> ClienteConSesion(string usuario, string clave)
    {
        var cliente = NuevoCliente();
        var resp = await cliente.PostAsJsonAsync("/api/auth/login", new { usuario, contrasena = clave });
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.GetProperty("token").GetString());
        return cliente;
    }

    private static object PedidoDelivery(int pizzaId = 3, string medio = "yape", int cantidad = 2, string tamano = "familiar") => new
    {
        cliente = "Ana Torres",
        telefono = "987654321",
        direccion = "Av. Ejército 123",
        pizzaId,
        cantidadPizzas = cantidad,
        tamano,
        tipoPedido = "delivery",
        distanciaKm = 4.5,
        medioDePago = medio
    };

    [Fact]
    public async Task Login_CredencialesCorrectas_DevuelveToken()
    {
        var cliente = NuevoCliente();

        var resp = await cliente.PostAsJsonAsync("/api/auth/login", new { usuario = "cajero1", contrasena = "Pizza2026" });
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("cajero", json.GetProperty("rol").GetString());
        Assert.Equal(64, json.GetProperty("token").GetString()!.Length);
    }

    [Fact]
    public async Task Login_ClaveIncorrecta_Devuelve400()
    {
        var resp = await NuevoCliente().PostAsJsonAsync("/api/auth/login", new { usuario = "cajero1", contrasena = "Equivocada" });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Theory]
    [InlineData("/api/pedidos")]
    [InlineData("/api/reportes/ventas")]
    [InlineData("/api/menu")]
    public async Task EndpointsProtegidos_SinToken_Devuelven401(string ruta)
    {
        var resp = await NuevoCliente().GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task TokenFalso_Devuelve401()
    {
        var cliente = NuevoCliente();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token-falso");

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/pedidos")).StatusCode);
    }

    [Fact]
    public async Task Respuestas_IncluyenCabecerasDeSeguridad()
    {
        var resp = await NuevoCliente().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("nosniff", resp.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", resp.Headers.GetValues("X-Frame-Options").Single());
        Assert.True(resp.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task Menu_TieneLasPizzasIniciales()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var menu = await cliente.GetFromJsonAsync<JsonElement>("/api/menu");

        Assert.Equal(5, menu.GetArrayLength());
    }

    [Fact]
    public async Task Cajero_NoPuedeModificarElMenu_Devuelve403()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var resp = await cliente.PostAsJsonAsync("/api/menu", new { nombre = "Napolitana", descripcion = "", recargo = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Admin_AgregaPizza_YApareceEnElMenu()
    {
        var cliente = await ClienteConSesion("admin", "Admin12345");

        var resp = await cliente.PostAsJsonAsync("/api/menu", new { nombre = "Napolitana", descripcion = "Tomate y albahaca", recargo = 1 });
        var menu = await cliente.GetFromJsonAsync<JsonElement>("/api/menu");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Contains(menu.EnumerateArray(), p => p.GetProperty("nombre").GetString() == "Napolitana");
    }

    [Fact]
    public async Task Pedido_Delivery_FlujoCompletoHastaEntregado()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var creado = await (await cliente.PostAsJsonAsync("/api/pedidos", PedidoDelivery())).Content.ReadFromJsonAsync<JsonElement>();
        var id = creado.GetProperty("datos").GetProperty("id").GetInt32();
        Assert.Equal(104m, creado.GetProperty("datos").GetProperty("total").GetDecimal());   // (45 + 3) x 2 + 8

        Assert.Equal(HttpStatusCode.OK, (await cliente.PutAsJsonAsync($"/api/pedidos/{id}/estado", new { estado = "EnPreparacion" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PutAsJsonAsync($"/api/pedidos/{id}/estado", new { estado = "Listo" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync($"/api/pedidos/{id}/asignar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync($"/api/pedidos/{id}/entregar", null)).StatusCode);

        var pedidos = await cliente.GetFromJsonAsync<JsonElement>("/api/pedidos");
        Assert.Equal("Entregado", pedidos[0].GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Pedido_ConTelefonoInvalido_Devuelve400ConMensaje()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");
        var pedido = new
        {
            cliente = "X", telefono = "12345", direccion = "Calle 1 de prueba", pizzaId = 1, cantidadPizzas = 1,
            tamano = "mediana", tipoPedido = "delivery", distanciaKm = 2, medioDePago = "efectivo"
        };

        var resp = await cliente.PostAsJsonAsync("/api/pedidos", pedido);
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal("Error: telefono invalido", json.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task Pedido_TarjetaPorEncimaDelLimite_PagoRechazado()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        // 10 familiares "Especial de la casa": (45 + 6) x 10 - 10 % = S/ 459, la tarjeta simulada aprueba hasta S/ 400.
        var resp = await cliente.PostAsJsonAsync("/api/pedidos", PedidoDelivery(pizzaId: 5, medio: "tarjeta", cantidad: 10));
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal("Error: el pago no pudo procesarse", json.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task Pedido_PizzaInexistente_Devuelve400()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var resp = await cliente.PostAsJsonAsync("/api/pedidos", PedidoDelivery(pizzaId: 999));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Cotizar_NoGuardaElPedido()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var resp = await cliente.PostAsJsonAsync("/api/pedidos/cotizar", PedidoDelivery());
        var pedidos = await cliente.GetFromJsonAsync<JsonElement>("/api/pedidos");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(0, pedidos.GetArrayLength());
    }

    [Fact]
    public async Task PedidoInexistente_CambiarEstado_Devuelve404()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var resp = await cliente.PutAsJsonAsync("/api/pedidos/999/estado", new { estado = "Listo" });

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Cancelar_YReportes_NoCuentanElCancelado()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");
        var creado = await (await cliente.PostAsJsonAsync("/api/pedidos", PedidoDelivery(medio: "efectivo"))).Content.ReadFromJsonAsync<JsonElement>();
        var id = creado.GetProperty("datos").GetProperty("id").GetInt32();

        var cancelar = await cliente.PostAsJsonAsync($"/api/pedidos/{id}/cancelar", new { motivo = "Cliente se arrepintió" });
        var reporte = await cliente.GetFromJsonAsync<JsonElement>("/api/reportes/ventas");

        Assert.Equal(HttpStatusCode.OK, cancelar.StatusCode);
        Assert.Equal(0m, reporte.GetProperty("totalHoy").GetDecimal());
        Assert.Equal(1, reporte.GetProperty("cancelados").GetInt32());
    }

    [Fact]
    public async Task Clientes_RegistrarYBuscarPorTelefono()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        var alta = await cliente.PostAsJsonAsync("/api/clientes", new { nombre = "Luis Pérez", telefono = "912345678", direccion = "Jr. Mercaderes 200" });
        var buscado = await cliente.GetFromJsonAsync<JsonElement>("/api/clientes/912345678");
        var noExiste = await cliente.GetAsync("/api/clientes/999999999");

        Assert.Equal(HttpStatusCode.OK, alta.StatusCode);
        Assert.Equal("Luis Pérez", buscado.GetProperty("nombre").GetString());
        Assert.Equal(HttpStatusCode.NotFound, noExiste.StatusCode);
    }

    [Fact]
    public async Task Logout_InvalidaElToken()
    {
        var cliente = await ClienteConSesion("cajero1", "Pizza2026");

        await cliente.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/pedidos")).StatusCode);
    }
}
