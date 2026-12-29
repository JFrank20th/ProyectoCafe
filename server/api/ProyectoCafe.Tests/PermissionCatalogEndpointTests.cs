using System.Net.Http.Json;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class PermissionCatalogEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public PermissionCatalogEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    [Fact]
    public async Task GetCatalog_ReflectsOnlyActionsExposedByEndpoints()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "catalog-viewer@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("catalog-viewer@test.local");

        var response = await client.GetAsync("/api/v1/admin/permissions/catalog");
        response.EnsureSuccessStatusCode();

        var catalog = await response.Content.ReadFromJsonAsync<CatalogItem[]>();
        Assert.NotNull(catalog);

        var byModule = catalog!
            .ToDictionary(item => item.Modulo, item => item.Acciones, StringComparer.OrdinalIgnoreCase);

        // El alcance actual del proyecto expone Administración, Compras, Costos,
        // Inventario, Ventas y la capa Web administrativa.
        Assert.Equal(27, catalog!.Length);
        Assert.Equal(
            new[]
            {
                "Administracion.Permisos",
                "Administracion.Roles",
                "Administracion.Usuarios",
                "Compras.Caficultores",
                "Compras.Compras",
                "Compras.Inventario",
                "Compras.Secado",
                "Compras.Tipos",
                "Compras.Variedades",
                "Costos.Lotes",
                "Costos.Rentabilidad",
                "Inventario.Existencias",
                "Inventario.Lotes",
                "Inventario.Movimientos",
                "Inventario.Presentaciones",
                "Inventario.TiposCafe",
                "Inventario.TiposTueste",
                "Ventas.Clientes",
                "Ventas.Comisiones",
                "Ventas.Precios",
                "Ventas.Vendedores",
                "Ventas.Ventas",
                "Web.Ajustes",
                "Web.Historias",
                "Web.Medios",
                "Web.Pedidos",
                "Web.Productos",
            },
            catalog.Select(item => item.Modulo).ToArray());

        // Usuarios se crea por invitación y se activa/desactiva con roles y ajustes.
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Administracion.Usuarios"]);

        // Roles permite el ciclo CRUD completo.
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Administracion.Roles"]);

        // El propio módulo de permisos se descubre por sus endpoints de consulta y edición.
        Assert.Equal(new[] { "Ver", "Editar" }, byModule["Administracion.Permisos"]);

        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Caficultores"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Compras"]);
        Assert.Equal(new[] { "Crear" }, byModule["Compras.Inventario"]);
        Assert.Equal(new[] { "Crear" }, byModule["Compras.Secado"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Tipos"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Variedades"]);

        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Costos.Lotes"]);
        Assert.Equal(new[] { "Ver" }, byModule["Costos.Rentabilidad"]);

        Assert.Equal(new[] { "Ver" }, byModule["Inventario.Existencias"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.Lotes"]);
        Assert.Equal(new[] { "Ver", "Crear" }, byModule["Inventario.Movimientos"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.Presentaciones"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.TiposCafe"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.TiposTueste"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar" }, byModule["Ventas.Precios"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar" }, byModule["Ventas.Clientes"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Ventas.Vendedores"]);
        Assert.Equal(new[] { "Ver", "Editar", "Anular" }, byModule["Ventas.Comisiones"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar", "Anular", "Cancelar", "Obsequio" }, byModule["Ventas.Ventas"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Web.Productos"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Web.Historias"]);
        Assert.Equal(new[] { "Ver", "Editar" }, byModule["Web.Pedidos"]);
        Assert.Equal(new[] { "Ver", "Crear", "Eliminar" }, byModule["Web.Medios"]);
        Assert.Equal(new[] { "Ver", "Editar" }, byModule["Web.Ajustes"]);
    }

    private sealed record CatalogItem(string Modulo, string[] Acciones);
}
