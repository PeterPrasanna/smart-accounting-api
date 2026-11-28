
using Xunit;

namespace Accounting.IntegrationTests.Infrastructure;

[CollectionDefinition("IntegrationTests")]
public class IntegrationTestCollection
    : ICollectionFixture<AccountingApiFactory>
{
}
