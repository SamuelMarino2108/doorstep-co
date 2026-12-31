using DoorstepCO.Core.Localities;

namespace DoorstepCO.Core.Tests.Localities;

public sealed class VerifiedAddressImportTests
{
    private static readonly VerifiedAddressEntry[] _current = [new("CRA 200 # 300-10", Locality.Suba)];

    [Theory]
    [InlineData("USME", "", Locality.Usme)]
    [InlineData("USME", "BOSA", Locality.Bosa)]
    [InlineData("BOGOTA", "BOSA", Locality.Bosa)]
    public void Plan_ReviewedRow_AddsCorrectionOrWrittenLocality(string written, string correction, Locality expected)
    {
        var import = VerifiedAddressImport.Plan(_current, [new("CL 1 # 2-3", written, correction)]);

        import.Added.Should().Equal(new VerifiedAddressEntry("CL 1 # 2-3", expected));
        import.Entries.Should().Equal(_current[0], import.Added[0]);
        import.Skipped.Should().BeEmpty();
    }

    [Theory]
    [InlineData("USME", "BOSA", "Otra localidad", SkipReason.PendingAlert)]
    [InlineData("BOGOTA", "", "", SkipReason.UnknownLocality)]
    [InlineData("", "", "", SkipReason.UnknownLocality)]
    [InlineData("USME", "Narnia", "", SkipReason.UnknownLocality)]
    public void Plan_UnusableRow_IsSkipped(string written, string correction, string alert, SkipReason reason)
    {
        var import = VerifiedAddressImport.Plan(_current, [new("CL 1 # 2-3", written, correction, alert)]);

        import.Skipped.Should().Equal(new SkippedAddress("CL 1 # 2-3", reason));
        import.Entries.Should().Equal(_current);
    }

    [Fact]
    public void Plan_SameAddressWithTwoLocalities_SkipsEveryOccurrence()
    {
        var import = VerifiedAddressImport.Plan(
            _current, [new("CL 1 # 2-3", "USME"), new("Calle 1 No. 2 - 3 apto 4", "BOSA")]);

        import.Skipped.Select(row => row.Reason).Should().Equal(
            SkipReason.ConflictingLocalities, SkipReason.ConflictingLocalities);
        import.Entries.Should().Equal(_current);
    }

    [Fact]
    public void Plan_KnownAddressWithAnotherLocality_ReportsChange()
    {
        var import = VerifiedAddressImport.Plan(_current, [new("Carrera 200 No. 300 - 10", "BOSA")]);

        import.Changed.Should().Equal(
            new VerifiedAddressChange("Carrera 200 No. 300 - 10", Locality.Suba, Locality.Bosa));
        import.Entries.Should().ContainSingle().Which.Locality.Should().Be(Locality.Bosa);
    }

    [Theory]
    [InlineData("760001")]
    [InlineData("11111")]
    [InlineData("11051A")]
    public void Plan_InvalidPostalCode_IsSkipped(string postalCode)
    {
        var import = VerifiedAddressImport.Plan(_current, [new("CL 1 # 2-3", "USME", PostalCode: postalCode)]);

        import.Skipped.Should().Equal(new SkippedAddress("CL 1 # 2-3", SkipReason.InvalidPostalCode));
    }

    [Theory]
    [InlineData("SUBA", "111121", "111121")]
    [InlineData("BOSA", "", null)]
    [InlineData("BOSA", "110711", "110711")]
    public void Plan_KnownAddressWithAnotherPostalCodeOrLocality_ReportsChange(
        string locality, string imported, string? expected)
    {
        VerifiedAddressEntry[] current = [_current[0] with { PostalCode = "111111" }];

        var import = VerifiedAddressImport.Plan(current, [new("CRA 200 # 300-10", locality, PostalCode: imported)]);

        import.Changed.Should().ContainSingle().Which.ToPostalCode.Should().Be(expected);
        import.Entries.Should().ContainSingle().Which.PostalCode.Should().Be(expected);
    }

    [Fact]
    public void Plan_KnownAddressWithoutPostalCode_KeepsTheSavedOne()
    {
        VerifiedAddressEntry[] current = [_current[0] with { PostalCode = "111111" }];

        var import = VerifiedAddressImport.Plan(current, [new("CRA 200 # 300-10", "SUBA")]);

        import.UnchangedCount.Should().Be(1);
        import.Entries.Should().Equal(current);
    }

    [Fact]
    public void Plan_SameAddressWithTwoPostalCodes_SkipsEveryOccurrence()
    {
        var import = VerifiedAddressImport.Plan(
            _current, [new("CL 1 # 2-3", "USME", PostalCode: "110511"), new("CLL 1 # 2-3", "USME", PostalCode: "110521")]);

        import.Skipped.Select(row => row.Reason).Should().Equal(
            SkipReason.ConflictingPostalCodes, SkipReason.ConflictingPostalCodes);
    }

    [Fact]
    public void Plan_RepeatedRows_AreAddedOnceAndKnownOnesCounted()
    {
        var import = VerifiedAddressImport.Plan(
            _current,
            [new("CL 1 # 2-3", "USME"), new("CLL 1 # 2-3", "USME"), new("CRA 200 # 300-10", "SUBA"), new(" ", "")]);

        import.Added.Should().ContainSingle();
        import.UnchangedCount.Should().Be(1);
        import.Skipped.Should().BeEmpty();
    }
}
