using Xunit;

namespace TaskManager.IntegrationTests.Infrastructure
{
    [CollectionDefinition("IntegrationTests")]
    public class IntegrationTestsCollection : ICollectionFixture<TaskManagerFactory>
    {
    }
}
