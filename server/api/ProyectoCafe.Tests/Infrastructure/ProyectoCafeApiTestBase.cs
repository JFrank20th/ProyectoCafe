using Xunit;

namespace ProyectoCafe.Tests.Infrastructure;

/// <summary>
/// Base para pruebas que comparten una �nica instancia de <see cref="ProyectoCafeApiFactory"/>
/// dentro de la clase (IClassFixture). Antes de cada prueba se limpia la base en memoria,
/// manteniendo el aislamiento equivalente a crear una factor�a nueva por prueba.
/// </summary>
public abstract class ProyectoCafeApiTestBase : IAsyncLifetime
{
    protected ProyectoCafeApiTestBase(ProyectoCafeApiFactory factory)
    {
        Factory = factory;
    }

    protected ProyectoCafeApiFactory Factory { get; }

    public Task InitializeAsync() => Factory.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
