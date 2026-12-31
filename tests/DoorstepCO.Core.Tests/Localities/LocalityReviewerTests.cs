using System.Reflection;
using DoorstepCO.Core.Localities;

namespace DoorstepCO.Core.Tests.Localities;

public sealed class LocalityReviewerTests
{
    private static readonly Dictionary<(string Road, string Cross), IReadOnlyList<Plate>> _plates = new()
    {
        [("KR200", "300")] =
        [
            new(10, false, false, Locality.Suba),
            new(10, true, false, Locality.Usme),
            new(16, false, false, Locality.Usaquen),
            new(17, false, false, Locality.Kennedy),
            new(30, false, false, Locality.Bosa, IsAmbiguous: true),
            new(40, true, false, Locality.Usme),
            new(50, true, false, Locality.Usme),
            new(50, true, true, Locality.SanCristobal),
        ],
        [("CL201", "300")] = [new(10, false, false, Locality.Fontibon)],
        [("CL202", "300")] = [new(10, false, false, Locality.Fontibon)],
        [("KR202", "300")] = [new(12, false, false, Locality.Engativa)],
        [("KR204", "300")] = [new(10, true, false, Locality.Usme), new(21, true, false, Locality.Tunjuelito)],
        [("KR206", "300")] = [new(10, false, false, Locality.Suba), new(12, false, false, Locality.Suba)],
        [("CL300", "206")] = [new(8, false, false, Locality.Suba)],
        [("KR207", "300")] = [new(10, false, false, Locality.Suba)],
        [("CL300", "207")] = [new(8, false, false, Locality.Usaquen), new(9, false, false, Locality.Usaquen)],
        [("KR14", "300")] = [new(10, false, false, Locality.Chapinero)],
        [("TV208", "300")] = [new(10, false, false, Locality.Bosa)],
        [("CL300", "208")] = [new(10, false, false, Locality.Suba)],
        [("KR205", "300")] = [new(10, true, false, Locality.Usme), new(10, false, true, Locality.Chapinero)],
    };

    [Theory]
    [InlineData(null, "SUBA", "SUBA", LocalityAlerts.IncompleteAddress)]
    [InlineData("", "SUBA", "SUBA", LocalityAlerts.IncompleteAddress)]
    [InlineData("frente al parque", "SUBA", "SUBA", LocalityAlerts.IncompleteAddress)]
    [InlineData("Carrera 200 # 399", "SUBA", "SUBA", LocalityAlerts.IncompleteAddress)]
    [InlineData("Carrera 200 # 300-10, Soacha", "BOGOTA", "SOACHA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 200 # 300-10", "Soacha", "SOACHA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 200 # 300-10, Chía", "SUBA", "BOGOTA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 200 # 300-10, Usme", "SUBA", "SUBA", LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 200 # 300-10", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 # 300-10 Antonio Nariño", "BOGOTA", "SUBA", LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 200 # 300-30", "BOGOTA", "BOSA", LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 # 300-30", "BOSA", null, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 # 300-30", "SUBA", null, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 # 300-10", "Suba", null, null)]
    [InlineData("Carrera 200 # 300-10 Suba", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10, Bogotá, Cundinamarca", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10 barrio La Soledad", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10, Santa Fe de Bogotá", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10 Santafé de Bogotá D.C.", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10 cerca avenida Kennedy", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10 frente a la Av. Ciudad de Cali", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10 vía La Calera", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300-10 cerca avenida Kennedy, Kennedy", "SUBA", "SUBA", LocalityAlerts.LocalityMismatch)]
    [InlineData("Soacha, Carrera 200 # 300-10", "BOGOTA", "SOACHA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Conjunto El Roble Soacha Carrera 200 # 300-10", "BOGOTA", "SOACHA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Usme, Carrera 200 # 300-10", "BOGOTA", "SUBA", LocalityAlerts.LocalityMismatch)]
    [InlineData("Suba, Carrera 200 # 300-10", "BOGOTA", "SUBA", null)]
    [InlineData("Centro Comercial Santafé Carrera 200 # 300-10", "BOGOTA", "SUBA", null)]
    [InlineData("CC Santafé Carrera 200 # 300-10", "BOGOTA", "SUBA", null)]
    [InlineData("Carrera 200 # 300-10", "BOGOTA", "SUBA", null)]
    [InlineData("Carrera 200 # 300-10", "", "SUBA", null)]
    [InlineData("Carrera 200 # 300-10", "KENNEDY", "SUBA", LocalityAlerts.DifferentLocality)]
    [InlineData("Carrera 200 # 300-40", "BOGOTA", "USME", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 # 300-40", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 # 300-18", "BOGOTA", "USAQUEN", LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-18", "USAQUEN", null, LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-50", "BOGOTA", "BOSA", LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-90 Este", "BOSA", "BOSA", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10", "SUBA", "SUBA", LocalityAlerts.AddressNotFound)]
    [InlineData("Avenida Inventada # 300-10", "SUBA", "SUBA", LocalityAlerts.AddressNotFound)]
    public void Review_EachRule_ReturnsCorrectionAndAlert(
        string? address, string written, string? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 200 # 300-16 Sur", "USME", LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 Este # 300-50 Sur", "SAN CRISTOBAL", null)]
    [InlineData("Carrera 200 Este # 300-16", "SAN CRISTOBAL", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 Este # 300-40", "SAN CRISTOBAL", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 Este # 300-50", "SAN CRISTOBAL", LocalityAlerts.CheckQuadrant)]
    public void Review_WrittenQuadrant_IsNeverDropped(string address, string? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 200 # 301-10, Kennedy", "BOGOTA", "KENNEDY", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy", "KENNEDY", "KENNEDY", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy", "SUBA", "BOGOTA", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy, Bosa", "BOGOTA", "BOGOTA", LocalityAlerts.AddressNotFound)]
    [InlineData("Kennedy, Carrera 200 # 301-10", "BOGOTA", "KENNEDY", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10 conjunto Los Robles, Kennedy", "", "KENNEDY", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy", "Soacha", "SOACHA", LocalityAlerts.OtherMunicipality)]
    [InlineData("300 Calle 200 Sur 301F, Puente Aranda", "BOGOTA", "PUENTE ARANDA", LocalityAlerts.IncompleteAddress)]
    [InlineData("Calle 200, Puente Aranda", "SUBA", "BOGOTA", LocalityAlerts.IncompleteAddress)]
    [InlineData("Calle 200, Soacha", "SUBA", "SOACHA", LocalityAlerts.IncompleteAddress)]
    [InlineData("frente al parque", "BOGOTA", "BOGOTA", LocalityAlerts.IncompleteAddress)]
    public void Review_AddressNotLocated_UsesTheOnlyWrittenLocality(
        string address, string written, string? correction, string alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 200 # 301-10 cerca avenida Suba")]
    [InlineData("Carrera 200 # 301-10 barrio Kennedy")]
    [InlineData("Carrera 200 # 301-10 edificio Kennedy")]
    [InlineData("Carrera 200 # 301-10, San Cristóbal Norte")]
    [InlineData("Carrera 200 # 301-10, Candelaria la Nueva")]
    [InlineData("Carrera 200 # 301-10, Santa Fe de Bogotá")]
    public void Review_NameThatIsNotALocality_IsNotUsed(string address)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

        result.Should().Be(new LocalityAssignment("BOGOTA", LocalityAlerts.AddressNotFound));
    }

    [Theory]
    [InlineData("Carrera 204 # 300-12", "BOGOTA", "USME", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 204 # 300-12", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 204 # 300-23", "BOGOTA", "TUNJUELITO", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 204 # 300-12", "SUBA", "SUBA", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 204 Este # 300-12", "BOGOTA", "BOGOTA", LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 205 # 300-12", "BOGOTA", "BOGOTA", LocalityAlerts.AddressNotFound)]
    public void Review_BlockOnlyExistsWithAQuadrant_AssumesItWasForgotten(
        string address, string written, string? correction, string alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Avenida 201 # 300-10", "FONTIBON", null)]
    [InlineData("Avenida 202 # 300-12", "ENGATIVA", null)]
    [InlineData("Avenida 202 # 300-14", "BOGOTA", LocalityAlerts.AddressNotFound)]
    public void Review_PlainAvenida_UsesTheOnlyRoadThatExists(string address, string? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("KENNEDY", "BOSA")]
    [InlineData("BOGOTA", "BOSA")]
    [InlineData("BOSA", null)]
    public void Review_VerifiedAddress_WinsOverPlatesWithoutAlert(string written, string? correction)
    {
        var verified = new VerifiedAddresses([new("KR 200 300 10", Locality.Bosa)]);

        var result = new LocalityReviewer(FindPlates, FindBlocks, verified).Review("Carrera 200 # 300-10 apto 5", written);

        result.Should().Be(new LocalityAssignment(correction, null));
    }

    [Theory]
    [InlineData("Carrera 200 # 303-10", "BOGOTA", "SUBA")]
    [InlineData("Carrera 200 # 303-10", "SUBA", "SUBA")]
    [InlineData("Carrera 200 # 303-10", "BOSA", "BOSA")]
    [InlineData("Carrera 200 # 306C-10", "BOGOTA", "USAQUEN")]
    [InlineData("Carrera 200 # 303-10 Sur", "BOGOTA", "USME")]
    [InlineData("Carrera 200 # 318-10", "BOGOTA", "BOGOTA")]
    [InlineData("Carrera 200 Este # 303-10", "BOGOTA", "BOGOTA")]
    [InlineData("Carrera 203 # 300-10", "BOGOTA", "FONTIBON")]
    [InlineData("Calle 303 # 200-10", "BOGOTA", "SUBA")]
    [InlineData("Carrera 900 # 900-10", "BOGOTA", "BOGOTA")]
    [InlineData("Avenida 303 # 200-10", "BOGOTA", "SUBA")]
    public void Review_UnknownBlock_EstimatesFromTheClosestOneAndKeepsAlert(
        string address, string written, string? correction)
    {
        var blocks = new Dictionary<string, IReadOnlyList<Block>>
        {
            ["KR200"] =
            [
                new("302", false, false, Locality.Suba),
                new("307", false, false, Locality.Usaquen),
                new("302", true, false, Locality.Usme),
            ],
            ["CL300"] = [new("201BIS", false, false, Locality.Fontibon)],
        };

        var result = new LocalityReviewer((_, _) => [], road => blocks.GetValueOrDefault(road, []))
            .Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, LocalityAlerts.AddressNotFound));
    }

    [Theory]
    [InlineData("Carrera 206 con calle 300", "BOGOTA", "SUBA", null)]
    [InlineData("Calle 300 con carrera 206", "", "SUBA", null)]
    [InlineData("Carrera 206 con 300", "", "SUBA", null)]
    [InlineData("Cra 206 y cll 300", "", "SUBA", null)]
    [InlineData("Cra. 206 / Cll. 300", "", "SUBA", null)]
    [InlineData("Carrera 206 # 300", "", "SUBA", null)]
    [InlineData("Esquina carrera 206 con calle 300 apto 5", "", "SUBA", null)]
    [InlineData("Carrera 206 esquina con calle 300, Bogotá", "", "SUBA", null)]
    [InlineData("Avenida Caracas con calle 300", "", "CHAPINERO", null)]
    [InlineData("Calle 300 con avenida Caracas, Chapinero", "", "CHAPINERO", null)]
    [InlineData("Transversal 208 con calle 300", "", "BOSA", null)]
    [InlineData("Carrera 206 con calle 300", "SUBA", null, null)]
    [InlineData("Carrera 206 con calle 300", "BOSA", "SUBA", null)]
    [InlineData("Carrera 206 con calle 300, Kennedy", "", "SUBA", LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 206 con calle 300, Soacha", "", "SOACHA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 207 con calle 300", "", "USAQUEN", LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 207 con calle 300, Kennedy", "", "USAQUEN", LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 207 con calle 300, Kennedy", "SUBA", "SUBA", LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 206 con calle 300, Chía", "", "BOGOTA", LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 207 con calle 300, Suba", "", "SUBA", LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 207 con calle 300", "SUBA", null, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 207 con calle 300", "BOSA", "USAQUEN", LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 con calle 300", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 con calle 300 sur", "", "USME", null)]
    [InlineData("Carrera 204 con calle 300", "", "USME", LocalityAlerts.CheckQuadrant)]
    public void Review_CrossingWithoutPlate_UsesItsPlates(
        string address, string written, string? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 206")]
    [InlineData("Carrera 206 300")]
    [InlineData("Carrera 206 con carrera 300")]
    [InlineData("Carrera 206 con calle 399")]
    [InlineData("Carrera 206 # 300, 12")]
    [InlineData("Carrera 206 con calle 300 # 12")]
    [InlineData("Carrera 399 con calle 398 con carrera 206")]
    [InlineData("Avenida Inventada con calle 300")]
    public void Review_NotAKnownCrossing_IsIncomplete(string address)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

        result.Should().Be(new LocalityAssignment("BOGOTA", LocalityAlerts.IncompleteAddress));
    }

    [Fact]
    public void LocalityAlerts_Texts_AreTheAgreedOnes()
    {
        var texts = typeof(LocalityAlerts)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()!);

        texts.Should().BeEquivalentTo(
            "Dirección incompleta", "Otro municipio", "Revisar Sur o Este", "Localidad no coincide",
            "Límite de localidad", "Otra localidad", "Placa no encontrada", "Dirección no encontrada",
            "Revisar código postal");
    }

    [Theory]
    [InlineData("Carrera 200 # 300-10", "BOGOTA", "111111", null)]
    [InlineData("Carrera 200 # 300-10", "SUBA", "111111", null)]
    [InlineData("Carrera 200 # 300-10", "BOSA", "111111", LocalityAlerts.DifferentLocality)]
    [InlineData("Carrera 200 # 300-10, Usme", "", "111111", LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 200 # 300-13", "", "111121", LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-20", "", "110111", LocalityAlerts.CheckPostalCode)]
    [InlineData("Carrera 200 # 300-20", "SUBA", "110111", LocalityAlerts.CheckPostalCode)]
    [InlineData("Carrera 200 # 300-30", "", "111151", LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 # 300-30", "SUBA", null, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 # 300-41", "", null, null)]
    [InlineData("Carrera 200 # 301-10", "SUBA", null, LocalityAlerts.AddressNotFound)]
    [InlineData("frente al parque", "SUBA", null, LocalityAlerts.IncompleteAddress)]
    [InlineData("Carrera 200 # 300-10, Soacha", "", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 201 # 300-10", "", "110511", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 201 # 300-90", "", "110511", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 201 # 300-10", "USME", "110511", LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 201 con calle 300 sur", "", "110511", null)]
    [InlineData("Carrera 202 con calle 300", "", null, null)]
    public void Review_KnownPostalCodes_ReturnsTheOneOfThePlateOrItsBlock(
        string address, string written, string? postalCode, string? alert)
    {
        var result = new LocalityReviewer(FindPostalPlates, FindBlocks).Review(address, written);

        result.PostalCode.Should().Be(postalCode);
        result.Alert.Should().Be(alert);
    }

    [Theory]
    [InlineData(Locality.Suba, "111156", "111156")]
    [InlineData(Locality.Suba, null, "111111")]
    [InlineData(Locality.Usme, null, null)]
    public void Review_VerifiedAddress_UsesItsPostalCodeOrTheOneOfItsPlate(
        Locality locality, string? saved, string? expected)
    {
        var verified = new VerifiedAddresses([new("KR 200 300 10", locality, saved)]);

        var result = new LocalityReviewer(FindPostalPlates, FindBlocks, verified)
            .Review("Carrera 200 # 300-10", "BOGOTA");

        result.Should().Be(new LocalityAssignment(LocalityNames.For(locality), null, expected));
    }

    private static IReadOnlyList<Plate> FindPostalPlates(string road, string cross) => (road, cross) switch
    {
        ("KR200", "300") =>
        [
            new(10, false, false, Locality.Suba, PostalCode: "111111"),
            new(15, false, false, Locality.Suba, PostalCode: "111121"),
            new(20, false, false, Locality.Suba, PostalCode: "110111"),
            new(30, false, false, Locality.AntonioNarino, IsAmbiguous: true, PostalCode: "111151"),
            new(41, false, false, Locality.Suba),
        ],
        ("KR201", "300") => [new(10, true, false, Locality.Usme, PostalCode: "110511")],
        ("KR202", "300") =>
        [
            new(10, false, false, Locality.Suba, PostalCode: "111111"),
            new(12, false, false, Locality.Suba, PostalCode: "111121"),
        ],
        _ => [],
    };

    private static IReadOnlyList<Plate> FindPlates(string road, string cross) =>
        _plates.GetValueOrDefault((road, cross), []);

    private static IReadOnlyList<Block> FindBlocks(string road) => [];
}
