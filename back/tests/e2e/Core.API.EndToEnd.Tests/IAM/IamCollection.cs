namespace Core.API.EndToEnd.Tests.Iam;

// Registration scenarios temporarily change global role parameters.
[CollectionDefinition(DisableParallelization = true)]
public sealed class IamCollection : ICollectionFixture<IamFixture>
{
}
