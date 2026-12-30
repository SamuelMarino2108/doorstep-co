using DoorstepCO.Core.Localities;

namespace DoorstepCO.Core.Tests.Localities;

public sealed class LocalityNamesTests
{
    [Fact]
    public void For_EveryLocality_RoundTrips()
    {
        var localities = Enum.GetValues<Locality>();

        localities.Should().HaveCount(20);
        foreach (var locality in localities)
        {
            LocalityNames.TryParse(LocalityNames.For(locality), out var parsed).Should().BeTrue();
            parsed.Should().Be(locality);
        }
    }

    [Theory]
    [InlineData("Los Mártires", Locality.LosMartires)]
    [InlineData("  antonio   nariño ", Locality.AntonioNarino)]
    [InlineData("La Candelaria", Locality.LaCandelaria)]
    [InlineData("CANDELARIA", Locality.LaCandelaria)]
    [InlineData("Rafael Uribe", Locality.RafaelUribeUribe)]
    public void TryParse_NameVariants_ReturnsLocality(string text, Locality expected)
    {
        LocalityNames.TryParse(text, out var locality).Should().BeTrue();

        locality.Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("BOGOTA")]
    [InlineData("Narnia")]
    public void TryParse_UnknownName_ReturnsFalse(string? text)
    {
        LocalityNames.TryParse(text, out _).Should().BeFalse();
    }
}
