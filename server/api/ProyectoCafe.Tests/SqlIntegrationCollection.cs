using Xunit;

namespace ProyectoCafe.Tests;

[CollectionDefinition("SqlIntegration")]
public sealed class SqlIntegrationCollection : ICollectionFixture<Infrastructure.ProyectoCafeSqlIntegrationFactory>
{
}
