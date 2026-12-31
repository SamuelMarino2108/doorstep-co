namespace DoorstepCO.Core.Tests;

public sealed class AddressValidatorTests
{
    [Theory]
    [InlineData("cll 59 a bis sur # 80-12 apto 302", "CL 59A BIS SUR 80 12 AP 302")]
    [InlineData("Cra. 7 No. 32-16", "CRA 7 32 16")]
    [InlineData("ak 15 # 100-20 torre 2 apto 302", "AK 15 100 20 TO 2 AP 302")]
    public void Validate_ValidAddress_ReturnsNormalizedWithFullConfidence(string input, string expected)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().NotBeNull();
        result.Normalized.Should().Be(expected);
        result.Confidence.Should().Be(1.0);
        result.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Validate_ValidAddress_ReturnsParsedAddress()
    {
        var result = AddressValidator.Validate("calle 59 # 80-12");

        result.Address.Should().Be(new Address(RoadType.Calle, new RoadNumber(59), new RoadNumber(80), 12));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Validate_BlankInput_ReturnsEmptyIssueWithZeroConfidence(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().BeNull();
        result.Normalized.Should().BeNull();
        result.Confidence.Should().Be(0.0);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.Empty);
    }

    [Theory]
    [InlineData("calle 59 # 80")]
    [InlineData("59 # 80-12")]
    [InlineData("hola mundo")]
    [InlineData("#-")]
    public void Validate_UnparseableInput_ReturnsUnparseableIssueWithZeroConfidence(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().BeNull();
        result.Normalized.Should().BeNull();
        result.Confidence.Should().Be(0.0);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.Unparseable);
    }

    [Theory]
    [InlineData("calle 59 # 80-12 apto 302 frente al parque", "CL 59 80 12 AP 302 FRENTE AL PARQUE")]
    [InlineData("calle 59 # 80-12 al lado de la iglesia", "CL 59 80 12 AL LADO DE LA IGLESIA")]
    public void Validate_TrailingUnrecognizedText_KeepsTextAtTheEndWithUnrecognizedTextIssue(
        string input, string expected)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().Be(expected);
        result.Confidence.Should().Be(0.7);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.UnrecognizedText);
    }

    [Fact]
    public void Validate_TrailingUnrecognizedText_MentionsTextInMessage()
    {
        var result = AddressValidator.Validate("calle 59 # 80-12 frente al parque");

        result.Issues.Single().Message.Should().Contain("\"frente al parque\"");
        result.Issues.Single().Detail.Should().Be("frente al parque");
    }

    [Theory]
    [InlineData("calle 59 # 80-12 apto", "CL 59 80 12 APTO", "\"apto\"")]
    [InlineData("calle 59 # 80-12 torre 2 apto", "CL 59 80 12 TO 2 APTO", "\"apto\"")]
    [InlineData("calle 59 # 80-12 torre azul", "CL 59 80 12 TORRE AZUL", "\"torre azul\"")]
    public void Validate_ComplementWithoutValue_ReturnsIncompleteComplementIssue(
        string input, string expected, string expectedDetail)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().Be(expected);
        result.Confidence.Should().Be(0.7);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.IncompleteComplement);
        result.Issues.Single().Message.Should().Contain(expectedDetail);
    }

    [Fact]
    public void Validate_TrailingCity_ReturnsNoIssues()
    {
        var result = AddressValidator.Validate("Cra 7 # 10-20 apto 501, Bogotá D.C.");

        result.Normalized.Should().Be("CRA 7 10 20 AP 501");
        result.Confidence.Should().Be(1.0);
        result.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Validate_MisspelledRoadType_ReturnsCorrectedTypoIssue()
    {
        var result = AddressValidator.Validate("Carrerra 7 # 10-20");

        result.Normalized.Should().Be("CRA 7 10 20");
        result.Confidence.Should().Be(0.9);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.CorrectedTypo);
        result.Issues.Single().Message.Should().Contain("\"carrerra\"");
        result.Issues.Single().Detail.Should().Be("carrerra");
    }

    [Fact]
    public void Validate_NamedAutopista_ReturnsNamedRoadIssue()
    {
        var result = AddressValidator.Validate("Autopista Sur # 128-50");

        result.Normalized.Should().Be("AU SUR 128 50");
        result.Confidence.Should().Be(0.8);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.NamedRoad);
    }

    [Fact]
    public void Validate_TrailingUnrecognizedText_StoresTextAsRemarks()
    {
        var result = AddressValidator.Validate("calle 59 # 80-12 frente al Párque");

        result.Address!.Remarks.Should().Be("FRENTE AL PARQUE");
    }

    [Fact]
    public void Validate_NoTrailingText_LeavesRemarksEmpty()
    {
        var result = AddressValidator.Validate("calle 59 # 80-12 apto 302");

        result.Address!.Remarks.Should().BeNull();
    }

    [Theory]
    [InlineData("km 5 via la calera vereda el salitre")]
    [InlineData("Vereda El Rosal, Finca La Esperanza")]
    [InlineData("Kilómetro 12 vía a Girardot")]
    [InlineData("Corregimiento Santa Elena, hacienda los alpes")]
    public void Validate_UnparseableRuralAddress_ReturnsRuralAndUnparseableIssues(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().BeNull();
        result.Confidence.Should().Be(0.0);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.RuralAddress, IssueCode.Unparseable);
    }

    [Fact]
    public void Validate_ParseableAddressWithRuralKeyword_FlagsRuralAddress()
    {
        var result = AddressValidator.Validate("calle 5 # 3-20 vereda el salitre");

        result.Normalized.Should().Be("CL 5 3 20 VEREDA EL SALITRE");
        result.Confidence.Should().Be(0.0);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.RuralAddress, IssueCode.UnrecognizedText);
    }

    [Theory]
    [InlineData("calle 0 # 80-12")]
    [InlineData("calle 59 # 0-12")]
    [InlineData("calle 59 # 80-0")]
    [InlineData("calle 59 # 80-00")]
    [InlineData("calle 0 # 0-0")]
    public void Validate_ZeroRoadCrossOrPlate_ReturnsSingleZeroNumberIssue(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().NotBeNull();
        result.Confidence.Should().Be(0.6);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.ZeroNumber);
    }

    [Theory]
    [InlineData("calle 59 # 80-251")]
    [InlineData("calle 59 # 80-850")]
    [InlineData("calle 59 # 80-9999")]
    public void Validate_PlateNumberAbove250_ReturnsPlateNumberOutOfRangeIssue(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().NotBeNull();
        result.Confidence.Should().Be(0.7);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.PlateNumberOutOfRange);
    }

    [Theory]
    [InlineData("calle 59 # 80-1")]
    [InlineData("calle 59 # 80-150")]
    [InlineData("cr 43a # 1 sur - 188")]
    [InlineData("calle 59 # 80-250")]
    [InlineData("calle 200 # 150-99")]
    public void Validate_PlateNumberUpTo250_ReturnsNoIssues(string input)
    {
        AddressValidator.Validate(input).Issues.Should().BeEmpty();
    }

    [Theory]
    [InlineData("mz 4 casa 12", "MZ 4 CA 12")]
    [InlineData("Manzana 4 lote 12", "MZ 4 LT 12")]
    [InlineData("Mz 4 Casa 12 Barrio El Bosque", "MZ 4 CA 12 BR EL BOSQUE")]
    [InlineData("Barrio Las Palmas Casa 12, Cartagena", "BR LAS PALMAS CA 12")]
    public void Validate_OnlyComplements_ReturnsNonStandardAddressWithComplements(string input, string expected)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().BeNull();
        result.Normalized.Should().Be(expected);
        result.Confidence.Should().Be(0.2);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.NonStandardAddress);
    }

    [Fact]
    public void Validate_OnlyComplementsWithTrailingText_KeepsTextAsRemarks()
    {
        var result = AddressValidator.Validate("mz 4 casa 12 frente a la tienda");

        result.Normalized.Should().Be("MZ 4 CA 12 FRENTE A LA TIENDA");
        result.Confidence.Should().Be(0.0);
        result.Issues.Select(issue => issue.Code).Should().Equal(
            IssueCode.NonStandardAddress, IssueCode.UnrecognizedText);
    }

    [Theory]
    [InlineData("frente al parque")]
    [InlineData("apto")]
    [InlineData("casa blanca # 12")]
    public void Validate_NeitherAddressNorComplements_ReturnsUnparseable(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().BeNull();
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.Unparseable);
    }

    [Theory]
    [InlineData("calle 246 # 80-12")]
    [InlineData("diagonal 246 # 80-12")]
    [InlineData("ac 246 # 80-12")]
    [InlineData("calle 246 sur # 80-12")]
    [InlineData("calle 80 # 161-12")]
    [InlineData("carrera 161 # 80-12")]
    [InlineData("transversal 161 # 80-12")]
    [InlineData("ak 161 # 80-12")]
    [InlineData("carrera 161 este # 80-12")]
    [InlineData("carrera 80 # 246-12")]
    [InlineData("calle 500 # 400-12")]
    public void Validate_RoadOrCrossAboveBogotaLimits_ReturnsSingleRoadNumberOutOfRangeIssue(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().NotBeNull();
        result.Confidence.Should().Be(0.7);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.RoadNumberOutOfRange);
    }

    [Theory]
    [InlineData("calle 245 # 160-12")]
    [InlineData("diagonal 245 sur # 160 este-12")]
    [InlineData("carrera 160 # 245-12")]
    [InlineData("transversal 160 # 245-12")]
    [InlineData("av el poblado # 245-12")]
    public void Validate_RoadAndCrossWithinBogotaLimits_ReturnsNoRoadNumberOutOfRangeIssue(string input)
    {
        AddressValidator.Validate(input).Issues.Select(issue => issue.Code)
            .Should().NotContain(IssueCode.RoadNumberOutOfRange);
    }

    [Theory]
    [InlineData("calle 44ae # 52-10")]
    [InlineData("calle 44 ae # 52-10")]
    [InlineData("carrera 50 # 33aa-19")]
    [InlineData("calle 59 ab bis # 80aa-12")]
    public void Validate_RoadOrCrossWithTwoLetters_ReturnsSingleDoubleLetterRoadIssue(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Address.Should().NotBeNull();
        result.Confidence.Should().Be(0.7);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.DoubleLetterRoad);
    }

    [Theory]
    [InlineData("calle 44a # 52b-10")]
    [InlineData("carrera 42f bis a # 80-12")]
    [InlineData("calle 59 a sur # 80 b este-12")]
    public void Validate_RoadWithOneLetter_ReturnsNoIssues(string input)
    {
        AddressValidator.Validate(input).Issues.Should().BeEmpty();
    }

    [Fact]
    public void Validate_SeveralIssues_AddsUpPenalties()
    {
        var result = AddressValidator.Validate("calle 0 # 80-851 frente al parque");

        result.Issues.Select(issue => issue.Code).Should().Equal(
            IssueCode.UnrecognizedText, IssueCode.ZeroNumber, IssueCode.PlateNumberOutOfRange);
        result.Confidence.Should().Be(0.0);
    }

    [Fact]
    public void Validate_AnyIssue_HasMessage()
    {
        var result = AddressValidator.Validate("calle 59 # 80");

        result.Issues.Should().OnlyContain(issue => !string.IsNullOrWhiteSpace(issue.Message));
    }

    [Fact]
    public void Validate_SameInputTwice_ReturnsEqualResults()
    {
        AddressValidator.Validate("calle 59 # 80").Should().Be(AddressValidator.Validate("calle 59 # 80"));
    }

    [Fact]
    public void Validate_UnknownNamedAvenue_ReturnsNamedRoadIssue()
    {
        var result = AddressValidator.Validate("av el poblado # 30-28");

        result.Normalized.Should().Be("AV EL POBLADO 30 28");
        result.Confidence.Should().Be(0.8);
        result.Issues.Select(issue => issue.Code).Should().Equal(IssueCode.NamedRoad);
    }

    [Fact]
    public void Validate_KnownNamedAvenue_ReturnsNoIssues()
    {
        var result = AddressValidator.Validate("Av el dorado # 30 28");

        result.Normalized.Should().Be("AC 26 30 28");
        result.Issues.Should().BeEmpty();
    }

    [Theory]
    [InlineData("CC El Roble Calle 59 # 80-12", "CL 59 80 12 CC EL ROBLE")]
    [InlineData("Direccion: calle 59 # 80-12 apto 302", "CL 59 80 12 AP 302 DIRECCION")]
    [InlineData("1 calle 59 # 80-12 frente al parque", "CL 59 80 12 1 FRENTE AL PARQUE")]
    [InlineData("Plaza Calle Real Carrera 7 # 32-16", "CRA 7 32 16 PLAZA CALLE REAL")]
    [InlineData("CC Avenida Chile Calle 59 # 80-12", "CL 59 80 12 CC AVENIDA CHILE")]
    public void Validate_TextBeforeAddress_KeepsItAsRemarks(string input, string expected)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().Be(expected);
        result.Issues.Select(issue => issue.Code).Should().Contain(IssueCode.TextBeforeAddress);
    }

    [Theory]
    [InlineData("Bogotá, Calle 59 # 80-12", "CL 59 80 12")]
    [InlineData("- Calle 59 # 80-12", "CL 59 80 12")]
    [InlineData("# calle 59 # 80-12", "CL 59 80 12")]
    [InlineData("Apto 302 Calle 59 # 80-12 torre 2", "CL 59 80 12 AP 302 TO 2")]
    [InlineData("Conjunto Calle Real Carrera 7 # 32-16", "CRA 7 32 16 CONJ CALLE REAL")]
    [InlineData("Mz 4 casa 12 Calle 59 # 80-12", "CL 59 80 12 MZ 4 CA 12")]
    public void Validate_KnownTextBeforeAddress_HasNoIssues(string input, string expected)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().Be(expected);
        result.Issues.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Calle 72 con Carrera 7 # 32-16")]
    [InlineData("Edificio Uno Calle 72 Carrera 7 - 64 - 30")]
    [InlineData("Carrera Calle 59 # 80-12")]
    [InlineData("CC El Roble Calle 59")]
    public void Validate_FirstNumberedRoadIncomplete_IsNotReplacedByALaterOne(string input)
    {
        AddressValidator.Validate(input).Address.Should().BeNull();
    }

    [Theory]
    [InlineData("CALE 59C SUR 80B - 05 TORRE 3 APARTAMENTO 101", "CL 59C SUR 80B 05 TO 3 AP 101")]
    [InlineData("CAR 20 #80-12", "CRA 20 80 12")]
    [InlineData("CALLE #59B #80-12, TORRE 2", "CL 59B 80 12 TO 2")]
    [InlineData("Edificio Roble calle # 59 # 80-12", "CL 59 80 12 ED ROBLE")]
    [InlineData("CALLE 59C#-80-12", "CL 59C 80 12")]
    [InlineData("CALLE 6CNO. 80A-12", "CL 6C 80A 12")]
    public void Validate_IncompleteWriting_IsReadWithoutIssues(string input, string normalized)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().Be(normalized);
        result.Issues.Should().BeEmpty();
    }

    [Theory]
    [InlineData("CALLE 59 SUR #8012, ,", "CL 59 SUR 80 12", "8012")]
    [InlineData("calle 59 # 8012 sur apto 3", "CL 59 SUR 80 12 AP 3", "8012")]
    [InlineData("carrera 10 no 20012", "CRA 10 200 12", "20012")]
    public void Validate_CrossAndPlateTogether_AreSplitAndReported(string input, string normalized, string joined)
    {
        var result = AddressValidator.Validate(input);

        result.Normalized.Should().Be(normalized);
        result.Issues.Should().ContainSingle().Which.Should()
            .Match<AddressIssue>(issue => issue.Code == IssueCode.JoinedPlateNumber && issue.Detail == joined);
    }

    [Theory]
    [InlineData("calle 59 # 801")]
    [InlineData("calle 59 8012")]
    [InlineData("calle 59 # 99912")]
    [InlineData("calle # 59 - 80")]
    public void Validate_NumberThatMayNotHoldAPlate_IsUnparseable(string input)
    {
        var result = AddressValidator.Validate(input);

        result.Issues.Should().ContainSingle().Which.Code.Should().Be(IssueCode.Unparseable);
    }
}
