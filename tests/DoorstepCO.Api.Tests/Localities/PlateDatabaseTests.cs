using DoorstepCO.Api.Localities;
using DoorstepCO.Core.Localities;

namespace DoorstepCO.Api.Tests.Localities;

public sealed class PlateDatabaseTests(TestPlates plates) : IClassFixture<TestPlates>
{
    [Fact]
    public void FindPlates_KnownCrossing_ReturnsEveryVersion()
    {
        var found = new PlateDatabase(plates.DatabasePath).FindPlates("KR200", "300A");

        found.Should().BeEquivalentTo<Plate>(
        [
            new(10, IsSouth: false, IsEast: false, Locality.Suba, PostalCode: "111111"),
            new(10, IsSouth: true, IsEast: false, Locality.Usme, IsAmbiguous: true),
        ]);
    }

    [Fact]
    public void FindPlates_UnknownCrossing_ReturnsNone()
    {
        new PlateDatabase(plates.DatabasePath).FindPlates("KR200", "999").Should().BeEmpty();
    }

    [Fact]
    public void FindBlocks_KnownRoad_ReturnsEveryBlockOnce()
    {
        var found = new PlateDatabase(plates.DatabasePath).FindBlocks("KR200");

        found.Should().BeEquivalentTo<Block>(
        [
            new("300A", IsSouth: false, IsEast: false, Locality.Suba),
            new("300A", IsSouth: true, IsEast: false, Locality.Usme),
            new("301", IsSouth: false, IsEast: true, Locality.Kennedy),
        ]);
    }

    [Fact]
    public void FindBlocks_MixedBlock_ReturnsLocalityOfMostPlates()
    {
        new PlateDatabase(plates.DatabasePath).FindBlocks("KR210")
            .Should().ContainSingle().Which.Locality.Should().Be(Locality.Bosa);
    }

    [Fact]
    public void Constructor_MissingFile_Throws()
    {
        var act = () => new PlateDatabase(Path.Combine(plates.Folder, "missing.db"));

        act.Should().Throw<FileNotFoundException>().WithMessage("*missing.db*");
    }

    [Fact]
    public void FindPlates_BundledDatabase_HasPlates()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "placas.db");

        new PlateDatabase(path).FindPlates("KR7", "72").Should().NotBeEmpty();
    }
}
