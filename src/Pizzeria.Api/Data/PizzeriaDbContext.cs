using Microsoft.EntityFrameworkCore;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Api.Data
{
    // Base de datos SQLite (archivo pizzeria.db) con Entity Framework Core.
    public class PizzeriaDbContext : DbContext
    {
        public PizzeriaDbContext(DbContextOptions<PizzeriaDbContext> options) : base(options) { }

        public DbSet<Pedido> Pedidos => Set<Pedido>();
        public DbSet<Pizza> Pizzas => Set<Pizza>();
        public DbSet<Cliente> Clientes => Set<Cliente>();
        public DbSet<Repartidor> Repartidores => Set<Repartidor>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // SQLite no tiene tipo decimal: se guarda como double para poder sumar y ordenar.
            foreach (var propiedad in modelBuilder.Model.GetEntityTypes()
                         .SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(decimal)))
            {
                propiedad.SetColumnType("REAL");
                propiedad.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<decimal, double>(
                    v => (double)v, v => (decimal)v));
            }

            modelBuilder.Entity<Pedido>().Property(p => p.Estado).HasConversion<string>();
            modelBuilder.Entity<Pizza>().HasIndex(p => p.Nombre).IsUnique();
            modelBuilder.Entity<Cliente>().HasIndex(c => c.Telefono).IsUnique();
        }
    }

    public class RepositorioEf<T> : IRepositorio<T> where T : class, IEntidad
    {
        protected readonly PizzeriaDbContext Contexto;

        public RepositorioEf(PizzeriaDbContext contexto)
        {
            Contexto = contexto;
        }

        public void Agregar(T entidad)
        {
            Contexto.Set<T>().Add(entidad);
            Contexto.SaveChanges();
        }

        public void Actualizar(T entidad)
        {
            Contexto.Set<T>().Update(entidad);
            Contexto.SaveChanges();
        }

        public T? ObtenerPorId(int id) => Contexto.Set<T>().Find(id);

        public IReadOnlyList<T> ObtenerTodos() => Contexto.Set<T>().ToList();
    }

    public class PedidoRepositorioEf : RepositorioEf<Pedido>, IPedidoRepositorio
    {
        public PedidoRepositorioEf(PizzeriaDbContext contexto) : base(contexto) { }
    }

    // Datos iniciales para que el sistema arranque con menú y repartidores.
    public static class DatosIniciales
    {
        public static void Cargar(IRepositorio<Pizza> pizzas, IRepositorio<Repartidor> repartidores)
        {
            if (pizzas.ObtenerTodos().Count == 0)
            {
                pizzas.Agregar(new Pizza { Nombre = "Americana", Descripcion = "Jamón y queso mozzarella", Recargo = 0m });
                pizzas.Agregar(new Pizza { Nombre = "Hawaiana", Descripcion = "Jamón, piña y queso", Recargo = 2m });
                pizzas.Agregar(new Pizza { Nombre = "Pepperoni", Descripcion = "Pepperoni y queso", Recargo = 3m });
                pizzas.Agregar(new Pizza { Nombre = "Vegetariana", Descripcion = "Pimiento, champiñones, aceitunas", Recargo = 2m });
                pizzas.Agregar(new Pizza { Nombre = "Especial de la casa", Descripcion = "Lomo, chorizo, tocino y pimiento", Recargo = 6m });
            }

            if (repartidores.ObtenerTodos().Count == 0)
            {
                repartidores.Agregar(new Repartidor { Nombre = "Carlos (moto 1)", Telefono = "987111222" });
                repartidores.Agregar(new Repartidor { Nombre = "Lucía (moto 2)", Telefono = "987333444" });
            }
        }
    }
}
