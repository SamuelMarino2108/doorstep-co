namespace DoorstepCO.Core.Tests;

public sealed class AddressParserTests
{
    [Theory]
    [InlineData("calle 59 # 80-12", RoadType.Calle, 59, 80, 12)]
    [InlineData("Cra. 7 No. 32-16", RoadType.Carrera, 7, 32, 16)]
    [InlineData("kr 7 n 32 16", RoadType.Carrera, 7, 32, 16)]
    [InlineData("Diagonal 40 nro 20-10", RoadType.Diagonal, 40, 20, 10)]
    [InlineData("TRANSVERSAL 5 #10 - 20", RoadType.Transversal, 5, 10, 20)]
    [InlineData("av 68 # 13-45", RoadType.Avenida, 68, 13, 45)]
    [InlineData("ak 15 # 100-20", RoadType.AvenidaCarrera, 15, 100, 20)]
    [InlineData("cl 26 32 10", RoadType.Calle, 26, 32, 10)]
    public void TryParse_ValidAddress_ReturnsComponents(
        string input, RoadType roadType, int roadNumber, int crossNumber, int plateNumber)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        address.Should().Be(
            new Address(roadType, new RoadNumber(roadNumber), new RoadNumber(crossNumber), plateNumber));
    }

    [Fact]
    public void TryParse_TwoLetters_ReturnsLetterAndSecondLetter()
    {
        var parsed = AddressParser.TryParse("calle 44ae # 33aa-19", out var address);

        parsed.Should().BeTrue();
        address.Should().Be(new Address(
            RoadType.Calle,
            new RoadNumber(44, 'A') { SecondLetter = 'E' },
            new RoadNumber(33, 'A') { SecondLetter = 'A' },
            19));
    }

    [Fact]
    public void TryParse_LettersOnRoadAndCross_ReturnsLetters()
    {
        var parsed = AddressParser.TryParse("calle 59a # 80 b - 12", out var address);

        parsed.Should().BeTrue();
        address.Should().Be(new Address(RoadType.Calle, new RoadNumber(59, 'A'), new RoadNumber(80, 'B'), 12));
    }

    [Theory]
    [InlineData("calle 59 # 80-12", "CL 59 80 12")]
    [InlineData("Calle 59 #80-12", "CL 59 80 12")]
    [InlineData("CLL 59 # 80 - 12", "CL 59 80 12")]
    [InlineData("cl. 59 no. 80-12", "CL 59 80 12")]
    [InlineData("Clle 59 N° 80 12", "CL 59 80 12")]
    [InlineData("Cálle 59 Nº 80-12", "CL 59 80 12")]
    [InlineData("  calle   59   #   80  -  12  ", "CL 59 80 12")]
    [InlineData("calle59#80-12", "CL 59 80 12")]
    [InlineData("Cra. 7 No. 32-16", "CRA 7 32 16")]
    [InlineData("Carrera 7 numero 32-16", "CRA 7 32 16")]
    [InlineData("KRA 7 Nro. 32-16", "CRA 7 32 16")]
    [InlineData("kr 7 n 32 16", "CRA 7 32 16")]
    [InlineData("cr 7 num 32-16", "CRA 7 32 16")]
    [InlineData("carr. 7 # 32-16", "CRA 7 32 16")]
    [InlineData("Diagonal 40 nro 20-10", "DG 40 20 10")]
    [InlineData("diag. 40 # 20-10", "DG 40 20 10")]
    [InlineData("DG 40 # 20-10", "DG 40 20 10")]
    [InlineData("dgn 40 # 20-10", "DG 40 20 10")]
    [InlineData("TRANSVERSAL 5 #10 - 20", "TV 5 10 20")]
    [InlineData("transv 5 # 10-20", "TV 5 10 20")]
    [InlineData("tr. 5 # 10-20", "TV 5 10 20")]
    [InlineData("Avenida 68 # 13-45", "AV 68 13 45")]
    [InlineData("Avda. 68 # 13-45", "AV 68 13 45")]
    [InlineData("Ave 68 # 13-45", "AV 68 13 45")]
    [InlineData("AC 26 # 50-01", "AC 26 50 01")]
    [InlineData("ak 15 # 100-20", "AK 15 100 20")]
    [InlineData("K 7 # 10-20", "CRA 7 10 20")]
    [InlineData("Circular 1 # 70-50", "CQ 1 70 50")]
    [InlineData("circ. 3 # 66b-20", "CQ 3 66B 20")]
    [InlineData("Autopista 45 # 128-50", "AU 45 128 50")]
    [InlineData("Circunvalar 5 # 20-30", "CV 5 20 30")]
    [InlineData("TRANSV 200A#300-14 APT 305", "TV 200A 300 14 AP 305")]
    [InlineData("Transv. 200A # 300-22", "TV 200A 300 22")]
    [InlineData("TRANSV200A#300-22", "TV 200A 300 22")]
    [InlineData("Trv. 200A # 300-22", "TV 200A 300 22")]
    public void TryParse_KeywordAndSeparatorVariants_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("calle 59a # 80-12", "CL 59A 80 12")]
    [InlineData("Calle 59 A # 80-12", "CL 59A 80 12")]
    [InlineData("calle 59A #80B-12", "CL 59A 80B 12")]
    [InlineData("kr 7 # 32 c - 16", "CRA 7 32C 16")]
    [InlineData("cl 26 b 32 10", "CL 26B 32 10")]
    [InlineData("kr 7 n 32 16", "CRA 7 32 16")]
    [InlineData("Carrera 50AA # 10-20", "CRA 50AA 10 20")]
    [InlineData("Carrera 78N # 38-10 sur", "CRA 78N 38 10 SUR")]
    [InlineData("Carrera 78 N No. 38 - 10", "CRA 78N 38 10")]
    [InlineData("Calle 38 sur # 78N-10", "CL 38 SUR 78N 10")]
    [InlineData("Calle 38 # 78N bis - 10", "CL 38 78N BIS 10")]
    [InlineData("Calle 38 # 78N sur - 10", "CL 38 SUR 78N 10")]
    [InlineData("Calle 44AE # 52-10", "CL 44AE 52 10")]
    [InlineData("calle 44 ae # 52-10", "CL 44AE 52 10")]
    [InlineData("Diagonal 74B # 33AA - 19", "DG 74B 33AA 19")]
    [InlineData("calle 59 ab bis # 80-12", "CL 59AB BIS 80 12")]
    [InlineData("Calle 59-a # 80-12", "CL 59A 80 12")]
    [InlineData("calle 59 - b bis # 80-12", "CL 59B BIS 80 12")]
    [InlineData("Carrera 50-aa # 10-20", "CRA 50AA 10 20")]
    public void TryParse_LetterVariants_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Fact]
    public void TryParse_BisOnRoadAndCross_ReturnsBisAndLetters()
    {
        var parsed = AddressParser.TryParse("calle 59 a bis b # 80 bis - 12", out var address);

        parsed.Should().BeTrue();
        address.Should().Be(new Address(
            RoadType.Calle,
            new RoadNumber(59, 'A', IsBis: true, BisLetter: 'B'),
            new RoadNumber(80, IsBis: true),
            12));
    }

    [Theory]
    [InlineData("Calle 1ra # 2-3", "CL 1 2 03")]
    [InlineData("calle 1 ra # 2-3", "CL 1 2 03")]
    [InlineData("Calle 1era # 2-3", "CL 1 2 03")]
    [InlineData("Calle 2da # 10-20", "CL 2 10 20")]
    [InlineData("Carrera 3er # 10-20", "CRA 3 10 20")]
    [InlineData("Carrera 4ta a # 10-20", "CRA 4A 10 20")]
    [InlineData("Calle 1a # 2-3", "CL 1A 2 03")]
    [InlineData("Calle Primera # 2-3", "CL 1 2 03")]
    [InlineData("Carrera quinta bis # 10-20", "CRA 5 BIS 10 20")]
    [InlineData("Calle 10 # 1ra - 20", "CL 10 1 20")]
    public void TryParse_OrdinalRoadNumber_ReadsNumber(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Calle 13 norte # 5-20", "CL 13 5 20")]
    [InlineData("Calle 100 # 15-20 Norte", "CL 100 15 20")]
    [InlineData("Cra 15 # 100 norte - 20 apto 3", "CRA 15 100 20 AP 3")]
    [InlineData("Av Boyacá Norte # 10-20", "AK 72 10 20")]
    [InlineData("Calle 13 n 5-20", "CL 13 5 20")]
    public void TryParse_Norte_DropsImplicitQuadrant(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Carrerra 7 # 10-20", "CRA 7 10 20", "carrerra")]
    [InlineData("calel 59 # 80-12", "CL 59 80 12", "calel")]
    [InlineData("Avenda Carrera 68 # 22-10", "AK 68 22 10", "avenda")]
    [InlineData("Avenida Carerra 68 # 22-10", "AK 68 22 10", "carerra")]
    public void Parse_MisspelledRoadType_CorrectsAndReportsWord(string input, string expected, string misspelled)
    {
        var outcome = AddressParser.Parse(input);

        AddressFormatter.Format(outcome!.Address).Should().Be(expected);
        outcome.MisspelledRoadType.Should().Be(misspelled);
    }

    [Fact]
    public void Parse_CorrectlySpelledRoadType_ReportsNoMisspelling()
    {
        AddressParser.Parse("carrera 7 # 10-20")!.MisspelledRoadType.Should().BeNull();
    }

    [Theory]
    [InlineData("calle 59 80-a-12")]
    [InlineData("calle 59 - 80 - 12 - 5")]
    public void TryParse_DashOutsideMainRoadLetter_ReturnsFalse(string input)
    {
        AddressParser.TryParse(input, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("calle calle 59 # 80-12", "CL 59 80 12")]
    [InlineData("Calle Cll. 59 # 80-12", "CL 59 80 12")]
    [InlineData("carrera carrera 7 # 32-16", "CRA 7 32 16")]
    [InlineData("Cra cra cra 7 # 32-16", "CRA 7 32 16")]
    [InlineData("Avenida Calle Calle 26 # 68-35", "AC 26 68 35")]
    [InlineData("avenida avenida 26 # 68-35", "AV 26 68 35")]
    [InlineData("Av av carrera 15 # 100-20", "AK 15 100 20")]
    [InlineData("AK Carrera 15 # 100-20", "AK 15 100 20")]
    [InlineData("Diagonal dg 40 # 20-10", "DG 40 20 10")]
    public void TryParse_RepeatedRoadType_ReadsItOnce(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("calle carrera 7 # 32-16")]
    [InlineData("carrera calle 59 # 80-12")]
    public void TryParse_ContradictoryRoadTypes_ReturnsFalse(string input)
    {
        AddressParser.TryParse(input, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("calle 59-80-12", "CL 59 80 12")]
    [InlineData("Carrera 10A - 25B - 40", "CRA 10A 25B 40")]
    [InlineData("Carrera 10 sur - 15 - 70", "CRA 10 15 70 SUR")]
    public void TryParse_DashAsPlateSeparator_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Carrera 10A # 20418, 305")]
    [InlineData("Calle 59 # 80 , 12")]
    public void TryParse_CommaBetweenCrossAndNumber_ReturnsFalse(string input)
    {
        AddressParser.TryParse(input, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("Calle 59, 80-12", "CL 59 80 12")]
    [InlineData("Calle 59 # 80-12, apto 302", "CL 59 80 12 AP 302")]
    public void TryParse_CommaElsewhere_IsIgnored(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Calle 59SUR # 80-12", "CL 59 SUR 80 12")]
    [InlineData("Carrera 7 # 61SUR-27", "CRA 7 61 27 SUR")]
    [InlineData("Carrera 7 # 61 SUR 27", "CRA 7 61 27 SUR")]
    public void TryParse_SurJoinedOrInTheMiddle_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Dig 40 # 20-10", "DG 40 20 10")]
    [InlineData("calle 59 # 80-12 apart 302", "CL 59 80 12 AP 302")]
    [InlineData("Autopista Norte # 128-50", "AK 45 128 50")]
    [InlineData("Autop. Norte No. 128-50", "AK 45 128 50")]
    [InlineData("Avenida Ciudad de Cali # 15-20", "AK 86 15 20")]
    public void TryParse_LocalKeywords_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("calle 10 # primera - 20")]
    [InlineData("calle 10 # 5 - quinta")]
    public void TryParse_OrdinalWordOutsideMainRoad_ReturnsFalse(string input)
    {
        AddressParser.TryParse(input, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("calle 59 bis # 80-12", "CL 59 BIS 80 12")]
    [InlineData("calle 59bis # 80-12", "CL 59 BIS 80 12")]
    [InlineData("Calle 59 A Bis # 80-12", "CL 59A BIS 80 12")]
    [InlineData("calle 59 bis c # 80-12", "CL 59 BIS C 80 12")]
    [InlineData("CL 59A BIS B # 80-12", "CL 59A BIS B 80 12")]
    [InlineData("kr 7 # 32 bis - 16", "CRA 7 32 BIS 16")]
    [InlineData("calle 59ABIS # 80-12", "CL 59A BIS 80 12")]
    [InlineData("calle 59BISC # 80-12", "CL 59 BIS C 80 12")]
    [InlineData("calle 59ABISC sur # 80BBIS-12", "CL 59A BIS C SUR 80B BIS 12")]
    [InlineData("kr 7 # 32 a bis a - 16", "CRA 7 32A BIS A 16")]
    public void TryParse_BisVariants_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Fact]
    public void TryParse_TrailingSurOnCarrera_AssignsSurToCross()
    {
        var parsed = AddressParser.TryParse("carrera 7 # 10-20 sur", out var address);

        parsed.Should().BeTrue();
        address.Should().Be(new Address(
            RoadType.Carrera,
            new RoadNumber(7),
            new RoadNumber(10, Quadrant: Quadrant.Sur),
            20));
    }

    [Theory]
    [InlineData("calle 26 sur # 50-10", "CL 26 SUR 50 10")]
    [InlineData("Calle 26 Sur # 50-10", "CL 26 SUR 50 10")]
    [InlineData("cl 26 s # 50-10", "CL 26 SUR 50 10")]
    [InlineData("calle 26 # 50-10 sur", "CL 26 SUR 50 10")]
    [InlineData("calle 59 a bis b sur # 80-12", "CL 59A BIS B SUR 80 12")]
    [InlineData("dg 40 s # 20-10", "DG 40 SUR 20 10")]
    [InlineData("ac 26 s # 50-10", "AC 26 SUR 50 10")]
    [InlineData("carrera 7 # 10-20 sur", "CRA 7 10 20 SUR")]
    [InlineData("kr 7 # 10 sur - 20", "CRA 7 10 20 SUR")]
    [InlineData("kr 7 sur # 10-20", "CRA 7 10 20 SUR")]
    [InlineData("tv 5 # 10-20 sur", "TV 5 10 20 SUR")]
    [InlineData("carrera 5 este # 10-20", "CRA 5 ESTE 10 20")]
    [InlineData("kr 5 # 10-20 este", "CRA 5 ESTE 10 20")]
    [InlineData("ak 15 # 100-20 este", "AK 15 ESTE 100 20")]
    [InlineData("calle 10 # 5-20 este", "CL 10 5 20 ESTE")]
    [InlineData("calle 10 este # 5-20", "CL 10 5 20 ESTE")]
    [InlineData("calle 10 sur # 5-20 este", "CL 10 SUR 5 20 ESTE")]
    [InlineData("kr 5 e # 10-20 s", "CRA 5 ESTE 10 20 SUR")]
    [InlineData("av 68 sur # 13-45", "AV 68 SUR 13 45")]
    [InlineData("av 68 # 13-45 sur", "AV 68 13 45 SUR")]
    [InlineData("calle 26 sur # 50-10 sur", "CL 26 SUR 50 10")]
    [InlineData("calle 26 sur sur # 50-10", "CL 26 SUR 50 10")]
    [InlineData("calle 26 # 50 sur - 10 sur", "CL 26 SUR 50 10")]
    [InlineData("kr 7 sur # 10-20 sur", "CRA 7 10 20 SUR")]
    [InlineData("kr 5 este # 10 sur - 20 este sur", "CRA 5 ESTE 10 20 SUR")]
    public void TryParse_QuadrantVariants_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Avenida Calle 26 # 68-35", "AC 26 68 35")]
    [InlineData("av. calle 26 # 68-35", "AC 26 68 35")]
    [InlineData("Av Cll 26 # 68-35", "AC 26 68 35")]
    [InlineData("avda cl 26 sur # 68-35", "AC 26 SUR 68 35")]
    [InlineData("Avenida Carrera 15 # 100-20", "AK 15 100 20")]
    [InlineData("av cra 15 # 100-20", "AK 15 100 20")]
    [InlineData("ave calle 26 # 68-35", "AC 26 68 35")]
    [InlineData("Av. Kr 68 # 13-45", "AK 68 13 45")]
    [InlineData("av carrera 30 # 1-30 sur", "AK 30 1 30 SUR")]
    public void TryParse_CompoundAvenueVariants_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Fact]
    public void TryParse_AddressWithoutComplements_ReturnsEmptyComplements()
    {
        var parsed = AddressParser.TryParse("calle 59 # 80-12", out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().BeEmpty();
    }

    [Fact]
    public void TryParse_TowerAndApartment_ReturnsComplementsInOrder()
    {
        var parsed = AddressParser.TryParse("calle 59 a bis sur # 80-12 torre 2 apto 302", out var address);

        parsed.Should().BeTrue();
        address.Should().Be(new Address(
            RoadType.Calle,
            new RoadNumber(59, 'A', IsBis: true, Quadrant: Quadrant.Sur),
            new RoadNumber(80),
            12)
        {
            Complements = [new(ComplementType.Torre, "2"), new(ComplementType.Apartamento, "302")],
        });
    }

    [Theory]
    [InlineData("calle 59 # 80-12 apartamento 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apto 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 Apto. 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apt 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 ap 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apto302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apto 302 b", ComplementType.Apartamento, "302B")]
    [InlineData("calle 59 # 80-12 apto 302b", ComplementType.Apartamento, "302B")]
    [InlineData("calle 59 # 80-12 torre a", ComplementType.Torre, "A")]
    [InlineData("calle 59 # 80-12 to 3", ComplementType.Torre, "3")]
    [InlineData("calle 59 # 80-12 t 3", ComplementType.Torre, "3")]
    [InlineData("calle 59 # 80-12 t3", ComplementType.Torre, "3")]
    [InlineData("calle 59 # 80-12 interior 4", ComplementType.Interior, "4")]
    [InlineData("calle 59 # 80-12 int. 4", ComplementType.Interior, "4")]
    [InlineData("calle 59 # 80-12 in 4", ComplementType.Interior, "4")]
    [InlineData("calle 59 # 80-12 bloque c", ComplementType.Bloque, "C")]
    [InlineData("calle 59 # 80-12 blq 5", ComplementType.Bloque, "5")]
    [InlineData("calle 59 # 80-12 bl 5", ComplementType.Bloque, "5")]
    [InlineData("calle 59 # 80-12 bloque e", ComplementType.Bloque, "E")]
    [InlineData("calle 59 # 80-12 casa 15", ComplementType.Casa, "15")]
    [InlineData("calle 59 # 80-12 manzana 3", ComplementType.Manzana, "3")]
    [InlineData("calle 59 # 80-12 mz 3", ComplementType.Manzana, "3")]
    [InlineData("calle 59 # 80-12 mz. b", ComplementType.Manzana, "B")]
    [InlineData("calle 59 # 80-12 lote 7", ComplementType.Lote, "7")]
    [InlineData("calle 59 # 80-12 lt 7", ComplementType.Lote, "7")]
    [InlineData("carrera 7 # 10-20 sur apto 101", ComplementType.Apartamento, "101")]
    [InlineData("calle 59 # 80-12 apto 007", ComplementType.Apartamento, "007")]
    [InlineData("calle 59 # 80-12 oficina 301", ComplementType.Oficina, "301")]
    [InlineData("calle 59 # 80-12 of. 301", ComplementType.Oficina, "301")]
    [InlineData("calle 59 # 80-12 local 5", ComplementType.Local, "5")]
    [InlineData("calle 59 # 80-12 lc 5a", ComplementType.Local, "5A")]
    [InlineData("calle 59 # 80-12 piso 3", ComplementType.Piso, "3")]
    [InlineData("calle 59 # 80-12 bodega 4", ComplementType.Bodega, "4")]
    [InlineData("calle 59 # 80-12 consultorio 201", ComplementType.Consultorio, "201")]
    [InlineData("calle 59 # 80-12 etapa 2", ComplementType.Etapa, "2")]
    [InlineData("calle 59 # 80-12 sector 3", ComplementType.Sector, "3")]
    [InlineData("calle 59 # 80-12 apto #302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apto # 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apto no 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 apto No. 302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 Ap-302", ComplementType.Apartamento, "302")]
    [InlineData("calle 59 # 80-12 casa - b", ComplementType.Casa, "B")]
    [InlineData("calle 59 # 80-12 torre n", ComplementType.Torre, "N")]
    public void TryParse_SingleComplement_ReturnsTypeAndValue(string input, ComplementType type, string value)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(new Complement(type, value));
    }

    [Fact]
    public void TryParse_SeveralComplements_ReturnsAllInOrder()
    {
        var parsed = AddressParser.TryParse("kr 7 # 32-16 mz 3 lt 4 casa 2", out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(
            new Complement(ComplementType.Manzana, "3"),
            new Complement(ComplementType.Lote, "4"),
            new Complement(ComplementType.Casa, "2"));
    }

    [Theory]
    [InlineData("calle 59 # 80-12 conjunto los pinos", ComplementType.Conjunto, "LOS PINOS")]
    [InlineData("calle 59 # 80-12 conj. Los Pinos", ComplementType.Conjunto, "LOS PINOS")]
    [InlineData("calle 59 # 80-12 cj villa del río 2", ComplementType.Conjunto, "VILLA DEL RIO 2")]
    [InlineData("calle 59 # 80-12 conjunto residencial los pinos", ComplementType.ConjuntoResidencial, "LOS PINOS")]
    [InlineData("calle 59 # 80-12 conj. res. los pinos", ComplementType.ConjuntoResidencial, "LOS PINOS")]
    [InlineData("calle 59 # 80-12 edificio el roble", ComplementType.Edificio, "EL ROBLE")]
    [InlineData("calle 59 # 80-12 edif. Central", ComplementType.Edificio, "CENTRAL")]
    [InlineData("calle 59 # 80-12 barrio chapinero", ComplementType.Barrio, "CHAPINERO")]
    [InlineData("calle 59 # 80-12 urbanización los pinos", ComplementType.Urbanizacion, "LOS PINOS")]
    public void TryParse_NamedComplement_ReturnsNameAsValue(string input, ComplementType type, string value)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(new Complement(type, value));
    }

    [Fact]
    public void TryParse_ConjuntoFollowedByComplements_EndsNameAtNextKeyword()
    {
        var parsed = AddressParser.TryParse("kr 7 # 32-16 conjunto los pinos torre 2 apto 302", out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(
            new Complement(ComplementType.Conjunto, "LOS PINOS"),
            new Complement(ComplementType.Torre, "2"),
            new Complement(ComplementType.Apartamento, "302"));
    }

    [Fact]
    public void TryParse_ApartmentThenBuilding_EndsBuildingNameAtNextKeyword()
    {
        var parsed = AddressParser.TryParse("cra 7 # 10-20 apto 501 edificio central of 3", out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(
            new Complement(ComplementType.Apartamento, "501"),
            new Complement(ComplementType.Edificio, "CENTRAL"),
            new Complement(ComplementType.Oficina, "3"));
    }

    [Theory]
    [InlineData("cra 7 # 10-20 Bogotá", "CRA 7 10 20")]
    [InlineData("cra 7 # 10-20, Bogotá D.C.", "CRA 7 10 20")]
    [InlineData("cra 7 # 10-20 apto 501 Medellín, Antioquia", "CRA 7 10 20 AP 501")]
    [InlineData("calle 59 # 80-12 Santa Marta Magdalena Colombia", "CL 59 80 12")]
    [InlineData("calle 59 # 80-12 barrio chapinero bogota", "CL 59 80 12 BR CHAPINERO")]
    [InlineData("calle 59 # 80-12 barrio colombia", "CL 59 80 12 BR COLOMBIA")]
    public void TryParse_TrailingCityOrDepartment_IgnoresLocation(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Fact]
    public void Parse_CityBeforeOtherText_KeepsCityInUnrecognizedText()
    {
        var outcome = AddressParser.Parse("cra 7 # 10-20 bogota frente al parque");

        outcome!.UnrecognizedText.Should().Be("bogota frente al parque");
    }

    [Fact]
    public void Parse_TextThenCity_DropsOnlyCity()
    {
        var outcome = AddressParser.Parse("cra 7 # 10-20 frente al parque cali");

        outcome!.UnrecognizedText.Should().Be("frente al parque");
    }

    [Fact]
    public void TryParse_DashBetweenComplements_ReadsBothComplements()
    {
        var parsed = AddressParser.TryParse("cra 7 #10-20 apt 302 - torre 4", out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(
            new Complement(ComplementType.Apartamento, "302"),
            new Complement(ComplementType.Torre, "4"));
    }

    [Fact]
    public void Parse_TrailingDash_KeepsDashAsUnrecognized()
    {
        var outcome = AddressParser.Parse("cra 7 # 10-20 apto 302 -");

        outcome!.UnrecognizedText.Should().Be("-");
    }

    [Fact]
    public void TryParse_KeywordLetterAfterValue_StartsNewComplement()
    {
        var parsed = AddressParser.TryParse("calle 59 # 80-12 apto 302 t 2", out var address);

        parsed.Should().BeTrue();
        address!.Complements.Should().Equal(
            new Complement(ComplementType.Apartamento, "302"),
            new Complement(ComplementType.Torre, "2"));
    }

    [Theory]
    [InlineData("cll 59 a bis sur # 80-12 apto 302", "CL 59A BIS SUR 80 12 AP 302")]
    [InlineData("Calle 59 # 80-12 Torre 2 Apto. 302", "CL 59 80 12 TO 2 AP 302")]
    [InlineData("kr 7 # 32-16 t3 ap302b", "CRA 7 32 16 TO 3 AP 302B")]
    [InlineData("carrera 7 # 10-20 sur int 4", "CRA 7 10 20 SUR IN 4")]
    [InlineData("dg 40 # 20-10 mz b lt 12 casa 3", "DG 40 20 10 MZ B LT 12 CA 3")]
    [InlineData("cl 26 # 50-10 bloque 5 apto 201", "CL 26 50 10 BL 5 AP 201")]
    [InlineData("kr 7 # 32-16 Conjunto Residencial Los Pinos torre a apto 101", "CRA 7 32 16 CON LOS PINOS TO A AP 101")]
    [InlineData("kr 7 # 32-16 conj el bosque", "CRA 7 32 16 CONJ EL BOSQUE")]
    public void TryParse_ComplementVariants_FormatsToStandardForm(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("59 # 80-12")]
    [InlineData("calle # 80-12")]
    [InlineData("calle 59 # 80")]
    [InlineData("calle 59 # 80-")]
    [InlineData("calle 59 # # 80-12")]
    [InlineData("calle 59 # 80-12-5")]
    [InlineData("calle abc # 80-12")]
    [InlineData("calle 99999999999 # 80-12")]
    [InlineData("calle 59 a b # 80-12")]
    [InlineData("calle 59 # 80-12 a")]
    [InlineData("calle a # 80-12")]
    [InlineData("calle bis # 80-12")]
    [InlineData("calle 59 bis bis # 80-12")]
    [InlineData("calle 59 bis a b # 80-12")]
    [InlineData("calle 59 # 80-12 bis")]
    [InlineData("calle sur # 50-10")]
    [InlineData("av 68 sur este # 13-45")]
    [InlineData("calle carrera 26 # 68-35")]
    [InlineData("av diagonal 40 # 20-10")]
    [InlineData("av calle carrera 26 # 68-35")]
    [InlineData("calle 59 # 80-12 apto")]
    [InlineData("calle 59 # 80-12 apto torre 2")]
    [InlineData("calle 59 # 80-12 apto 302 b c")]
    [InlineData("calle 59 # 80-12 apto 302 302")]
    [InlineData("calle 59 # 80-12 apto ab")]
    [InlineData("calle 59 # 80-12 apto 302 sur")]
    [InlineData("calle 59 # 80-12 apto 302 # 5")]
    [InlineData("calle 59 # 80-12 ca 15")]
    [InlineData("calle 59 # 80-12 cs 15")]
    [InlineData("calle 59 # 80-12 conjunto")]
    [InlineData("calle 59 # 80-12 conjunto residencial")]
    [InlineData("calle 59 # 80-12 conjunto apto 302")]
    [InlineData("calle 59 # 80-12 conjunto los-pinos")]
    [InlineData("mz 3 lt 4")]
    public void TryParse_InvalidAddress_ReturnsFalse(string input)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeFalse();
        address.Should().BeNull();
    }

    [Theory]
    [InlineData("calle 59 # 80-12")]
    [InlineData("calle 59 # 80-12 apto 302")]
    [InlineData("calle 59 # 80-12 conjunto los pinos torre 2")]
    public void Parse_FullyRecognizedAddress_ReturnsEmptyUnrecognizedText(string input)
    {
        var outcome = AddressParser.Parse(input);

        outcome.Should().NotBeNull();
        outcome!.UnrecognizedText.Should().BeEmpty();
    }

    [Theory]
    [InlineData("calle 59 # 80-12 apto 302 frente al parque", "CL 59 80 12 AP 302", "frente al parque")]
    [InlineData("calle 59 # 80-12 frente al parque", "CL 59 80 12", "frente al parque")]
    [InlineData("calle 59 # 80-12 apto", "CL 59 80 12", "apto")]
    [InlineData("calle 59 # 80-12 torre 2 apto", "CL 59 80 12 TO 2", "apto")]
    [InlineData("calle 59 # 80-12 apto 302 b c", "CL 59 80 12 AP 302B", "c")]
    [InlineData("calle 59 # 80-12 bis", "CL 59 80 12", "bis")]
    [InlineData("calle 59 # 80-12 apto 302 # 5", "CL 59 80 12 AP 302", "# 5")]
    [InlineData("kr 7 este # 32-16 Puerta Azul", "CRA 7 ESTE 32 16", "puerta azul")]
    public void Parse_TrailingText_ReturnsRecognizedPartAndText(
        string input, string expected, string expectedUnrecognized)
    {
        var outcome = AddressParser.Parse(input);

        AddressFormatter.Format(outcome!.Address).Should().Be(expected);
        outcome.UnrecognizedText.Should().Be(expectedUnrecognized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("calle 59 # 80 frente al parque")]
    [InlineData("calle 59 frente # 80-12")]
    [InlineData("av 68 sur este # 13-45")]
    public void Parse_IncompleteAddress_ReturnsFalse(string input)
    {
        AddressParser.Parse(input).Should().BeNull();
    }

    [Theory]
    [InlineData("Av el dorado # 30 28", "AC 26 30 28")]
    [InlineData("Avenida El Dorado No. 68B-31", "AC 26 68B 31")]
    [InlineData("av. jorge eliécer gaitán # 30-28 apto 302", "AC 26 30 28 AP 302")]
    [InlineData("Av. Caracas # 45-20", "AK 14 45 20")]
    [InlineData("av boyaca # 30-20 sur", "AK 72 30 20 SUR")]
    [InlineData("Av. NQS # 10-15", "AK 30 10 15")]
    [InlineData("Av. Primero de Mayo # 10-20", "AC 22 SUR 10 20")]
    [InlineData("avenida chile 15 20", "AC 72 15 20")]
    public void TryParse_KnownNamedAvenue_FormatsWithStandardNumber(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("av el poblado # 30-28", "EL POBLADO", 30, 28)]
    [InlineData("Avenida Las Américas No. 68-20", "LAS AMERICAS", 68, 20)]
    [InlineData("av suba 115 50", "SUBA", 115, 50)]
    public void TryParse_UnknownNamedAvenue_KeepsName(string input, string name, int crossNumber, int plateNumber)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        address.Should().Be(new Address(
            RoadType.Avenida, new RoadNumber(0, Name: name), new RoadNumber(crossNumber), plateNumber));
    }

    [Theory]
    [InlineData("av el poblado sur # 30-28 apto 302", "AV EL POBLADO SUR 30 28 AP 302")]
    [InlineData("Av. Américas # 68-20", "AV AMERICAS 68 20")]
    [InlineData("autopista sur # 50-10", "AU SUR 50 10")]
    [InlineData("Autopista Medellín # 10-20", "AU MEDELLIN 10 20")]
    [InlineData("Avenida Circunvalar # 20-30", "AV CIRCUNVALAR 20 30")]
    [InlineData("Circunvalar El Poblado # 20-30", "CV EL POBLADO 20 30")]
    public void TryParse_UnknownNamedAvenue_FormatsWithName(string input, string expected)
    {
        var parsed = AddressParser.TryParse(input, out var address);

        parsed.Should().BeTrue();
        AddressFormatter.Format(address!).Should().Be(expected);
    }

    [Theory]
    [InlineData("av # 30-28")]
    [InlineData("av el poblado")]
    [InlineData("av el poblado # 30")]
    [InlineData("calle real # 30-28")]
    [InlineData("circular real # 30-28")]
    [InlineData("autopista # 30-28")]
    [InlineData("av calle real # 30-28")]
    public void TryParse_InvalidNamedRoad_ReturnsFalse(string input)
    {
        AddressParser.TryParse(input, out _).Should().BeFalse();
    }
}
