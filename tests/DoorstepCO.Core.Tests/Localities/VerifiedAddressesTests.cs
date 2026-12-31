using DoorstepCO.Core.Localities;

namespace DoorstepCO.Core.Tests.Localities;

public sealed class VerifiedAddressesTests
{
    [Theory]
    [InlineData("CRA 10A # 15-20", "Carrera 10 A No. 15 - 20 apto 301 torre 2")]
    [InlineData("Avenida 19 # 10-20", "Av. 19 No 10 20")]
    [InlineData("Finca La Esperanza, vereda El Salitre", "finca  la esperanza vereda el salitre.")]
    public void Find_SameAddressWrittenDifferently_ReturnsLocality(string saved, string searched)
    {
        var verified = new VerifiedAddresses([new VerifiedAddressEntry(saved, Locality.Usme)]);

        verified.Find(searched)!.Locality.Should().Be(Locality.Usme);
    }

    [Theory]
    [InlineData("CRA 10A # 15-21")]
    [InlineData("CRA 10A # 15-20 Sur")]
    public void Find_DifferentAddress_ReturnsNull(string searched)
    {
        var verified = new VerifiedAddresses([new VerifiedAddressEntry("CRA 10A # 15-20", Locality.Usme)]);

        verified.Find(searched).Should().BeNull();
    }
}
