using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class WebModelTests
{
    [Fact]
    public void Model_ConfiguresWebSchema_KeysIndexesAndRowVersions()
    {
        using var db = CreateContext();

        foreach (var type in new[]
                 {
                     typeof(ProductoPublico),
                     typeof(ProductoPublicoVariante),
                     typeof(ArticuloHistoria),
                     typeof(RecursoMultimedia),
                     typeof(PedidoPublico),
                     typeof(PedidoPublicoItem),
                     typeof(PedidoPublicoEvento),
                     typeof(AjusteSitio),
                 })
        {
            var entity = db.Model.FindEntityType(type);
            Assert.NotNull(entity);
            Assert.Equal("Web", entity!.GetSchema());
        }

        var product = db.Model.FindEntityType(typeof(ProductoPublico))!;
        Assert.Contains(product.GetIndexes(), i =>
            i.IsUnique && i.Properties.Any(p => p.Name == nameof(ProductoPublico.Slug)));

        var variant = db.Model.FindEntityType(typeof(ProductoPublicoVariante))!;
        Assert.Contains(variant.GetIndexes(), i =>
            i.IsUnique &&
            i.Properties.Select(p => p.Name).SequenceEqual(new[]
            {
                nameof(ProductoPublicoVariante.ProductoPublicoId),
                nameof(ProductoPublicoVariante.PresentacionGramos),
                nameof(ProductoPublicoVariante.Molienda),
            }));

        var story = db.Model.FindEntityType(typeof(ArticuloHistoria))!;
        Assert.Contains(story.GetIndexes(), i =>
            i.IsUnique && i.Properties.Any(p => p.Name == nameof(ArticuloHistoria.Slug)));

        var order = db.Model.FindEntityType(typeof(PedidoPublico))!;
        Assert.Contains(order.GetIndexes(), i =>
            i.IsUnique && i.Properties.Any(p => p.Name == nameof(PedidoPublico.CodigoPublico)));
        var idempotency = Assert.Single(order.GetIndexes(), i =>
            i.Properties.Any(p => p.Name == nameof(PedidoPublico.IdempotencyKey)));
        Assert.True(idempotency.IsUnique);
        Assert.Contains("IdempotencyKey", idempotency.GetFilter(), StringComparison.Ordinal);
        Assert.True(order.FindProperty(nameof(PedidoPublico.VentaId))!.IsNullable);
        Assert.Equal(64, order.FindProperty(nameof(PedidoPublico.TokenConsultaHash))!.GetMaxLength());

        Assert.True(order.FindProperty(nameof(PedidoPublico.RowVersion))!.IsConcurrencyToken);
        Assert.True(product.FindProperty(nameof(ProductoPublico.RowVersion))!.IsConcurrencyToken);
        Assert.True(variant.FindProperty(nameof(ProductoPublicoVariante.RowVersion))!.IsConcurrencyToken);
        Assert.True(story.FindProperty(nameof(ArticuloHistoria.RowVersion))!.IsConcurrencyToken);

        var item = db.Model.FindEntityType(typeof(PedidoPublicoItem))!;
        Assert.True(item.FindProperty(nameof(PedidoPublicoItem.LoteCafeId))!.IsNullable);
        Assert.True(item.FindProperty(nameof(PedidoPublicoItem.ProductoPublicoVarianteId))!.IsNullable);
        Assert.True(item.FindProperty(nameof(PedidoPublicoItem.NombreProducto))!.GetMaxLength() > 0);

        var settings = db.Model.FindEntityType(typeof(AjusteSitio))!;
        Assert.False(settings.FindProperty(nameof(AjusteSitio.AjusteSitioId))!.ValueGenerated
            is ValueGenerated.OnAdd);
    }

    private static ProyectoCafeDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"web-model-{Guid.NewGuid():N}")
            .Options);
}
