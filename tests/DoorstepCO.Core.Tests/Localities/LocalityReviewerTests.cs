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
    [InlineData(null, "SUBA", Locality.Suba, LocalityAlerts.IncompleteAddress)]
    [InlineData("", "SUBA", Locality.Suba, LocalityAlerts.IncompleteAddress)]
    [InlineData("frente al parque", "SUBA", Locality.Suba, LocalityAlerts.IncompleteAddress)]
    [InlineData("Carrera 200 # 399", "SUBA", Locality.Suba, LocalityAlerts.IncompleteAddress)]
    [InlineData("Carrera 200 # 300-10, Soacha", "BOGOTA", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 200 # 300-10", "Soacha", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 200 # 300-10", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 # 300-10 Antonio Nariño", "BOGOTA", null, LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 200 # 300-30", "BOGOTA", Locality.Bosa, LocalityAlerts.LocalityBoundary)]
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
    [InlineData("Carrera 200 # 300-10 cerca avenida Kennedy, Kennedy", "SUBA", null, LocalityAlerts.LocalityMismatch)]
    [InlineData("Soacha, Carrera 200 # 300-10", "BOGOTA", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("Conjunto El Roble Soacha Carrera 200 # 300-10", "BOGOTA", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("Usme, Carrera 200 # 300-10", "BOGOTA", null, LocalityAlerts.LocalityMismatch)]
    [InlineData("Suba, Carrera 200 # 300-10", "BOGOTA", Locality.Suba, null)]
    [InlineData("Centro Comercial Santafé Carrera 200 # 300-10", "BOGOTA", Locality.Suba, null)]
    [InlineData("CC Santafé Carrera 200 # 300-10", "BOGOTA", Locality.Suba, null)]
    [InlineData("Carrera 200 # 300-10", "BOGOTA", Locality.Suba, null)]
    [InlineData("Carrera 200 # 300-10", "", Locality.Suba, null)]
    [InlineData("Carrera 200 # 300-10", "KENNEDY", Locality.Suba, LocalityAlerts.DifferentLocality)]
    [InlineData("Carrera 200 # 300-40", "BOGOTA", Locality.Usme, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 # 300-40", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 # 300-18", "BOGOTA", Locality.Usaquen, LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-18", "USAQUEN", null, LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-50", "BOGOTA", Locality.Bosa, LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 # 300-90 Este", "BOSA", Locality.Bosa, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10", "SUBA", Locality.Suba, LocalityAlerts.AddressNotFound)]
    [InlineData("Avenida Inventada # 300-10", "SUBA", Locality.Suba, LocalityAlerts.AddressNotFound)]
    public void Review_EachRule_ReturnsCorrectionAndAlert(
        string? address, string written, Locality? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 200 # 300-16 Sur", Locality.Usme, LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 Este # 300-50 Sur", Locality.SanCristobal, null)]
    [InlineData("Carrera 200 Este # 300-16", Locality.SanCristobal, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 Este # 300-40", Locality.SanCristobal, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 Este # 300-50", Locality.SanCristobal, LocalityAlerts.CheckQuadrant)]
    public void Review_WrittenQuadrant_IsNeverDropped(string address, Locality? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 200 # 301-10, Kennedy", "BOGOTA", Locality.Kennedy, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy", "KENNEDY", Locality.Kennedy, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy", "SUBA", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy, Bosa", "BOGOTA", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Kennedy, Carrera 200 # 301-10", "BOGOTA", Locality.Kennedy, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10 conjunto Los Robles, Kennedy", "", Locality.Kennedy, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10, Kennedy", "Soacha", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("300 Calle 200 Sur 301F, Puente Aranda", "BOGOTA", Locality.PuenteAranda, LocalityAlerts.IncompleteAddress)]
    [InlineData("Calle 200, Puente Aranda", "SUBA", null, LocalityAlerts.IncompleteAddress)]
    [InlineData("Calle 200, Soacha", "SUBA", null, LocalityAlerts.IncompleteAddress)]
    [InlineData("frente al parque", "BOGOTA", null, LocalityAlerts.IncompleteAddress)]
    public void Review_AddressNotLocated_UsesTheOnlyWrittenLocality(
        string address, string written, Locality? correction, string alert)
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

        result.Should().Be(new LocalityAssignment(null, LocalityAlerts.AddressNotFound));
    }

    [Theory]
    [InlineData("Carrera 204 # 300-12", "BOGOTA", Locality.Usme, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 204 # 300-12", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 204 # 300-23", "BOGOTA", Locality.Tunjuelito, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 204 # 300-12", "SUBA", Locality.Suba, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 204 Este # 300-12", "BOGOTA", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 205 # 300-12", "BOGOTA", null, LocalityAlerts.AddressNotFound)]
    public void Review_BlockOnlyExistsWithAQuadrant_AssumesItWasForgotten(
        string address, string written, Locality? correction, string alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Avenida 201 # 300-10", Locality.Fontibon, null)]
    [InlineData("Avenida 202 # 300-12", Locality.Engativa, null)]
    [InlineData("Avenida 202 # 300-14", null, LocalityAlerts.AddressNotFound)]
    public void Review_PlainAvenida_UsesTheOnlyRoadThatExists(string address, Locality? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("KENNEDY", Locality.Bosa)]
    [InlineData("BOGOTA", Locality.Bosa)]
    [InlineData("BOSA", null)]
    public void Review_VerifiedAddress_WinsOverPlatesWithoutAlert(string written, Locality? correction)
    {
        var verified = new VerifiedAddresses([new("KR 200 300 10", Locality.Bosa)]);

        var result = new LocalityReviewer(FindPlates, FindBlocks, verified).Review("Carrera 200 # 300-10 apto 5", written);

        result.Should().Be(new LocalityAssignment(correction, null));
    }

    [Theory]
    [InlineData("Carrera 200 # 303-10", "BOGOTA", Locality.Suba)]
    [InlineData("Carrera 200 # 303-10", "SUBA", Locality.Suba)]
    [InlineData("Carrera 200 # 303-10", "BOSA", Locality.Bosa)]
    [InlineData("Carrera 200 # 306C-10", "BOGOTA", Locality.Usaquen)]
    [InlineData("Carrera 200 # 303-10 Sur", "BOGOTA", Locality.Usme)]
    [InlineData("Carrera 200 # 318-10", "BOGOTA", null)]
    [InlineData("Carrera 200 Este # 303-10", "BOGOTA", null)]
    [InlineData("Carrera 203 # 300-10", "BOGOTA", Locality.Fontibon)]
    [InlineData("Calle 303 # 200-10", "BOGOTA", Locality.Suba)]
    [InlineData("Carrera 900 # 900-10", "BOGOTA", null)]
    [InlineData("Avenida 303 # 200-10", "BOGOTA", Locality.Suba)]
    public void Review_UnknownBlock_EstimatesFromTheClosestOneAndKeepsAlert(
        string address, string written, Locality? correction)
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
    [InlineData("Carrera 206 con calle 300", "BOGOTA", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Calle 300 con carrera 206", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 206 con 300", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Cra 206 y cll 300", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Cra. 206 / Cll. 300", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 206 # 300", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Esquina carrera 206 con calle 300 apto 5", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 206 esquina con calle 300, Bogotá", "", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Avenida Caracas con calle 300", "", Locality.Chapinero, LocalityAlerts.MissingPlate)]
    [InlineData("Calle 300 con avenida Caracas, Chapinero", "", Locality.Chapinero, LocalityAlerts.MissingPlate)]
    [InlineData("Transversal 208 con calle 300", "", Locality.Bosa, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 206 con calle 300", "SUBA", null, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 206 con calle 300", "BOSA", Locality.Suba, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 206 con calle 300, Kennedy", "", null, LocalityAlerts.LocalityMismatch)]
    [InlineData("Carrera 206 con calle 300, Soacha", "", null, LocalityAlerts.OtherMunicipality)]
    [InlineData("Carrera 207 con calle 300", "", Locality.Usaquen, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 207 con calle 300, Suba", "", Locality.Suba, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 207 con calle 300", "SUBA", null, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 207 con calle 300", "BOSA", null, LocalityAlerts.LocalityBoundary)]
    [InlineData("Carrera 200 con calle 300", "USME", null, LocalityAlerts.CheckQuadrant)]
    [InlineData("Carrera 200 con calle 300 sur", "", Locality.Usme, LocalityAlerts.MissingPlate)]
    [InlineData("Carrera 204 con calle 300", "", Locality.Usme, LocalityAlerts.CheckQuadrant)]
    public void Review_CrossingWithoutPlate_UsesItsPlates(
        string address, string written, Locality? correction, string alert)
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

        result.Should().Be(new LocalityAssignment(null, LocalityAlerts.IncompleteAddress));
    }

    [Fact]
    public void LocalityAlerts_Texts_AreTheNineAgreedOnes()
    {
        var texts = typeof(LocalityAlerts)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()!);

        texts.Should().BeEquivalentTo(
            "Dirección incompleta", "Otro municipio", "Revisar Sur o Este", "Localidad no coincide",
            "Límite de localidad", "Otra localidad", "Placa no encontrada", "Dirección no encontrada",
            "Falta la placa");
    }

    private static IReadOnlyList<Plate> FindPlates(string road, string cross) =>
        _plates.GetValueOrDefault((road, cross), []);

    private static IReadOnlyList<Block> FindBlocks(string road) => [];
}
