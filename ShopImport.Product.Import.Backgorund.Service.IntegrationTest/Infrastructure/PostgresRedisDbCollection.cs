using Test.DbContainer.Abstractions;
using Test.PostgresqlTestContainer;
using Test.RedisTestContainer;

namespace ShopImport.Product.Import.Background.Service.IntegrationTest.Infrastructure;

[CollectionDefinition("PostgresRedisDbCollection")]
public class PostgresRedisDbCollection : ICollectionFixture<DbTestContainerFixture<PostgresqlTestDbContainer>>, 
    ICollectionFixture<DbTestContainerFixture<RedisTestDbContainer>>
{ }