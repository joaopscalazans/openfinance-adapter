using Infrastructure.Common;

namespace InfrastructureTest.Common;

public class SessionIdGeneratorTests
{
    [Fact]
    public void Generate_ShouldReturnUrlSafeBase64IdWithExpectedLength()
    {
        var generator = new SessionIdGenerator();

        var id = generator.Generate();

        Assert.Matches("^[A-Za-z0-9_-]{43}$", id);
    }

    [Fact]
    public void Generate_ShouldProduceDistinctIds()
    {
        var generator = new SessionIdGenerator();

        var ids = Enumerable.Range(0, 100)
            .Select(_ => generator.Generate())
            .ToArray();

        Assert.Equal(ids.Length, ids.Distinct().Count());
    }
}
