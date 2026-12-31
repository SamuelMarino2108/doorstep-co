using DoorstepCO.Api.Batch;
using DoorstepCO.Core;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DoorstepCO.Api.Tests.Batch;

public sealed class IssueTextsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Detail = "frente al parque";

    public static TheoryData<IssueCode> Codes => new(Enum.GetValues<IssueCode>());

    [Theory]
    [MemberData(nameof(Codes))]
    public async Task For_EachIssue_ReturnsTheTextOfTheWebUi(IssueCode code)
    {
        var text = IssueTexts.For(new AddressIssue(code, "message") { Detail = Detail });

        var script = await factory.CreateClient().GetStringAsync("/app.js");
        script.Should().Contain($"    {code}: ").And.Contain(text.Replace(Detail, "${detail}"));
    }
}
