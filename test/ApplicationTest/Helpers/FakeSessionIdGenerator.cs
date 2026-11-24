using Application.Abstractions.Common;

namespace ApplicationTest.Helpers;

public class FakeSessionIdGenerator : ISessionIdGenerator
{
    private readonly string _id;

    public FakeSessionIdGenerator(string id) => _id = id;

    public string Generate() => _id;
}
