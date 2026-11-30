using System.Net.Http.Json;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class PermissionCatalogEndpointTests
{
    [Fact]
    public async Task GetCatalog_ReflectsOnlyActionsExposedByEndpoints()
    {
        await using var factory = new ProyectoCafeApiFactory();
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

        // El alcance actual del proyecto expone Administración, Compras e Inventario de café terminado.
        Assert.Equal(19, catalog!.Length);
        Assert.Equal(
            new[]
            {
                "Administracion.Permisos",
                "Administracion.Roles",
                "Administracion.Usuarios",
                "Compras.Caficultores",
                "Compras.Compras",
                "Compras.Incentivos",
                "Compras.Secado",
                "Compras.Tipos",
                "Inventario.Existencias",
                "Inventario.Lotes",
                "Inventario.Movimientos",
                "Inventario.Presentaciones",
                "Inventario.TiposCafe",
                "Inventario.TiposProceso",
                "Inventario.TiposTueste",
                "Inventario.Variedades",
                "Ventas.Clientes",
                "Ventas.Precios",
                "Ventas.Ventas",
            },
            catalog.Select(item => item.Modulo).ToArray());

        // Usuarios se activa/desactiva y se le asignan roles, pero no se crea desde administración.
        Assert.Equal(new[] { "Ver", "Editar", "Eliminar" }, byModule["Administracion.Usuarios"]);

        // Roles permite el ciclo CRUD completo.
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Administracion.Roles"]);

        // El propio módulo de permisos se descubre por sus endpoints de consulta y edición.
        Assert.Equal(new[] { "Ver", "Editar" }, byModule["Administracion.Permisos"]);

        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Caficultores"]);
        Assert.Equal(new[] { "Ver", "Crear" }, byModule["Compras.Compras"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Incentivos"]);
        Assert.Equal(new[] { "Crear" }, byModule["Compras.Secado"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Compras.Tipos"]);

        Assert.Equal(new[] { "Ver" }, byModule["Inventario.Existencias"]);
        Assert.Equal(new[] { "Ver", "Crear" }, byModule["Inventario.Lotes"]);
        Assert.Equal(new[] { "Ver", "Crear" }, byModule["Inventario.Movimientos"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.Presentaciones"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.TiposCafe"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.TiposProceso"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.TiposTueste"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Eliminar" }, byModule["Inventario.Variedades"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar" }, byModule["Ventas.Precios"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar" }, byModule["Ventas.Clientes"]);
        Assert.Equal(new[] { "Ver", "Crear", "Editar", "Anular", "Cancelar" }, byModule["Ventas.Ventas"]);
    }

    private sealed record CatalogItem(string Modulo, string[] Acciones);
}
