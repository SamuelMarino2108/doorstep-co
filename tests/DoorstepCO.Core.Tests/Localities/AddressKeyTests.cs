using DoorstepCO.Core.Localities;

namespace DoorstepCO.Core.Tests.Localities;

public sealed class AddressKeyTests
{
    [Theory]
    [InlineData("Carrera 11C # 22F-58", "KR11C", "22F", 58, false, false)]
    [InlineData("Carrera 11C # 22F-58 Sur", "KR11C", "22F", 58, true, false)]
    [InlineData("Calle 50C Sur # 5-41 Este", "CL50C", "5", 41, true, true)]
    [InlineData("Av. Calle 31 D Bis A # 33 Bis - 05", "CL31DBISA", "33BIS", 5, false, false)]
    [InlineData("AK 7 # 10-20", "KR7", "10", 20, false, false)]
    [InlineData("Diagonal 40 # 20-10", "DG40", "20", 10, false, false)]
    [InlineData("Transversal 5 # 10-20 Sur", "TV5", "10", 20, true, false)]
    [InlineData("Calle 010 # 05-07", "CL10", "5", 7, false, false)]
    [InlineData("Avenida 68 # 13-45", "KR68", "13", 45, false, false)]
    public void CandidatesFor_KnownRoadType_ReturnsOneKey(
        string input, string road, string cross, int plateNumber, bool isSouth, bool isEast)
    {
        CandidatesFor(input).Should().Equal(new AddressKey(road, cross, plateNumber, isSouth, isEast));
    }

    [Fact]
    public void CandidatesFor_PlainAvenida_ReturnsCalleAndCarrera()
    {
        CandidatesFor("Avenida 19 # 10-20").Select(key => key.Road).Should().Equal("CL19", "KR19");
    }

    [Theory]
    [InlineData("Avenida Inventada # 10-20")]
    [InlineData("Autopista Sur # 50-10")]
    public void CandidatesFor_NamedRoad_ReturnsNone(string input)
    {
        CandidatesFor(input).Should().BeEmpty();
    }

    private static IReadOnlyList<AddressKey> CandidatesFor(string input)
    {
        AddressParser.TryParse(input, out var address).Should().BeTrue();
        return AddressKey.CandidatesFor(address!);
    }
}
