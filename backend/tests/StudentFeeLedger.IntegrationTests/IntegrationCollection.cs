using StudentFeeLedger.IntegrationTests.Infrastructure;

namespace StudentFeeLedger.IntegrationTests;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<LedgerApiFactory>;
