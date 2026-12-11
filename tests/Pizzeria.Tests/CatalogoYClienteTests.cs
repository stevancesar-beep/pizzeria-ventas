using Pizzeria.Core.Data;
using Pizzeria.Core.Models;
using Pizzeria.Core.Services;
using Xunit;

public class CatalogoServiceTests
{
    private static CatalogoService CatalogoConPizzas(out RepositorioEnMemoria<Pizza> repo)
    {
        repo = new RepositorioEnMemoria<Pizza>();   // fake
        var catalogo = new CatalogoService(repo);
        catalogo.AgregarPizza("Americana", "Jamón y queso", 0);
        catalogo.AgregarPizza("Hawaiana", "Jamón y piña", 2);
        return catalogo;
    }

    [Fact]
    public void AgregarPizza_DatosValidos_LaGuarda()
    {
        var catalogo = CatalogoConPizzas(out var repo);

        var (mensaje, pizza) = catalogo.AgregarPizza("  Pepperoni  ", "Pepperoni y queso", 3);

        Assert.Equal("Pizza agregada", mensaje);
        Assert.Equal("Pepperoni", pizza!.Nombre);   // quita espacios
        Assert.Equal(3, repo.ObtenerTodos().Count);
    }

    // Valores límite del nombre (3 a 40 caracteres) y del recargo (0 a 20).
    [Theory]
    [InlineData("Ab", 0, "Error: el nombre debe tener entre 3 y 40 caracteres")]
    [InlineData("Abc", 0, "Pizza agregada")]
    [InlineData("1234567890123456789012345678901234567890", 0, "Pizza agregada")]
    [InlineData("12345678901234567890123456789012345678901", 0, "Error: el nombre debe tener entre 3 y 40 caracteres")]
    [InlineData("Napolitana", -1, "Error: recargo fuera de rango")]
    [InlineData("Napolitana", 20, "Pizza agregada")]
    [InlineData("Napolitana", 20.5, "Error: recargo fuera de rango")]
    public void AgregarPizza_ValoresLimite(string nombre, double recargo, string esperado)
    {
        var catalogo = new CatalogoService(new RepositorioEnMemoria<Pizza>());

        var (mensaje, _) = catalogo.AgregarPizza(nombre, "", (decimal)recargo);

        Assert.Equal(esperado, mensaje);
    }

    [Fact]
    public void AgregarPizza_NombreRepetidoSinImportarMayusculas_DevuelveError()
    {
        var catalogo = CatalogoConPizzas(out _);

        var (mensaje, pizza) = catalogo.AgregarPizza("HAWAIANA", "", 0);

        Assert.Equal("Error: ya existe una pizza con ese nombre", mensaje);
        Assert.Null(pizza);
    }

    [Fact]
    public void CambiarDisponibilidad_Agotada_NoAparecePeroSigueEnElCatalogo()
    {
        var catalogo = CatalogoConPizzas(out _);
        var hawaiana = catalogo.ListarTodas().Single(p => p.Nombre == "Hawaiana");

        var mensaje = catalogo.CambiarDisponibilidad(hawaiana.Id, false);

        Assert.Equal("Pizza agotada", mensaje);
        Assert.DoesNotContain(catalogo.ListarDisponibles(), p => p.Nombre == "Hawaiana");
        Assert.Equal(2, catalogo.ListarTodas().Count);
        Assert.Null(catalogo.ObtenerParaPedido(hawaiana.Id));
    }

    [Fact]
    public void CambiarDisponibilidad_Reponer_VuelveAlMenu()
    {
        var catalogo = CatalogoConPizzas(out _);
        catalogo.CambiarDisponibilidad(1, false);

        var mensaje = catalogo.CambiarDisponibilidad(1, true);

        Assert.Equal("Pizza disponible", mensaje);
        Assert.NotNull(catalogo.ObtenerParaPedido(1));
    }

    [Fact]
    public void CambiarRecargo_ValoresValidoEInvalido()
    {
        var catalogo = CatalogoConPizzas(out _);

        Assert.Equal("Recargo actualizado", catalogo.CambiarRecargo(1, 4));
        Assert.Equal(4m, catalogo.ObtenerParaPedido(1)!.Recargo);
        Assert.Equal("Error: recargo fuera de rango", catalogo.CambiarRecargo(1, 25));
    }

    [Fact]
    public void Operaciones_PizzaInexistente_DevuelvenNoEncontrada()
    {
        var catalogo = CatalogoConPizzas(out _);

        Assert.Equal("Error: pizza no encontrada", catalogo.CambiarRecargo(99, 1));
        Assert.Equal("Error: pizza no encontrada", catalogo.CambiarDisponibilidad(99, true));
        Assert.Null(catalogo.ObtenerParaPedido(99));
    }
}

public class ClienteServiceTests
{
    [Fact]
    public void Registrar_DatosValidos_LoGuardaYSePuedeBuscar()
    {
        var servicio = new ClienteService(new RepositorioEnMemoria<Cliente>());

        var (mensaje, _) = servicio.Registrar("Ana Torres", "987654321", "Av. Ejército 123");

        Assert.Equal("Cliente registrado", mensaje);
        Assert.Equal("Ana Torres", servicio.BuscarPorTelefono("987654321")!.Nombre);
    }

    // Partición de equivalencia del teléfono: válido = 9 dígitos que empiezan con 9.
    [Theory]
    [InlineData("987654321", "Cliente registrado")]       // válido
    [InlineData("98765432", "Error: telefono invalido")]  // 8 dígitos (límite inferior - 1)
    [InlineData("9876543210", "Error: telefono invalido")] // 10 dígitos (límite superior + 1)
    [InlineData("887654321", "Error: telefono invalido")] // no empieza con 9
    [InlineData("98765432a", "Error: telefono invalido")] // contiene letras
    [InlineData("", "Error: telefono invalido")]          // vacío
    public void Registrar_ParticionesDelTelefono(string telefono, string esperado)
    {
        var servicio = new ClienteService(new RepositorioEnMemoria<Cliente>());

        var (mensaje, _) = servicio.Registrar("Luis", telefono, "");

        Assert.Equal(esperado, mensaje);
    }

    [Theory]
    [InlineData("A", "Error: nombre invalido")]
    [InlineData("", "Error: nombre invalido")]
    public void Registrar_NombreInvalido_DevuelveError(string nombre, string esperado)
    {
        var servicio = new ClienteService(new RepositorioEnMemoria<Cliente>());

        Assert.Equal(esperado, servicio.Registrar(nombre, "987654321", "").Mensaje);
    }

    [Fact]
    public void Registrar_DireccionMuyCorta_DevuelveError()
    {
        var servicio = new ClienteService(new RepositorioEnMemoria<Cliente>());

        Assert.Equal("Error: direccion invalida", servicio.Registrar("Luis", "987654321", "Av").Mensaje);
    }

    [Fact]
    public void Registrar_TelefonoRepetido_DevuelveError()
    {
        var servicio = new ClienteService(new RepositorioEnMemoria<Cliente>());
        servicio.Registrar("Ana", "987654321", "");

        var (mensaje, cliente) = servicio.Registrar("Otra persona", "987654321", "");

        Assert.Equal("Error: ya existe un cliente con ese telefono", mensaje);
        Assert.Null(cliente);
        Assert.Single(servicio.ListarTodos());
    }
}
