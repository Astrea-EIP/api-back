using System.Reflection;
using proto_back.Shared.Errors;

namespace proto_back.Tests.Shared;

public class ErrorCodesTests
{
    private static readonly HashSet<string> DeclaredCodes = typeof(ErrorCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToHashSet();

    public static IEnumerable<object[]> ApiExceptions() => new ApiException[]
    {
        new AddressNotFoundException("a"),
        new EmailAlreadyUsedException(),
        new InvalidCredentialsException(),
        new InvalidEngineInputException("a"),
        new PointOutOfMapException("a"),
        new RouteNotFoundException("a"),
        new TooManyRequestsException(TimeSpan.FromSeconds(1)),
        new UnknownWheelchairModelException("a"),
    }.Select(e => new object[] { e });

    [Fact]
    public void ErrorCodes_AreUniqueAndUpperSnakeCase()
    {
        var all = typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();

        Assert.Equal(all.Count, all.Distinct().Count());
        Assert.All(all, code => Assert.Matches("^[A-Z]+(_[A-Z]+)*$", code));
    }

    [Theory]
    [MemberData(nameof(ApiExceptions))]
    public void ApiException_Code_IsADeclaredErrorCode(ApiException exception)
    {
        Assert.Contains(exception.Code, DeclaredCodes);
    }

    [Fact]
    public void EveryApiException_IsCoveredByTheTest()
    {
        var subclasses = typeof(ApiException).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ApiException)) && !t.IsAbstract)
            .Select(t => t.Name)
            .ToHashSet();
        var covered = ApiExceptions().Select(row => row[0].GetType().Name).ToHashSet();

        Assert.Equal(subclasses, covered);
    }
}
