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
    };

    [Theory]
    [InlineData(null, "SUBA", null, LocalityAlerts.IncompleteAddress)]
    [InlineData("", "SUBA", null, LocalityAlerts.IncompleteAddress)]
    [InlineData("frente al parque", "SUBA", null, LocalityAlerts.IncompleteAddress)]
    [InlineData("Carrera 200 # 300", "SUBA", null, LocalityAlerts.IncompleteAddress)]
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
    [InlineData("Carrera 200 # 300-90 Este", "BOSA", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 # 301-10", "SUBA", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Avenida Inventada # 300-10", "SUBA", null, LocalityAlerts.AddressNotFound)]
    public void Review_EachRule_ReturnsCorrectionAndAlert(
        string? address, string written, Locality? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, written);

        result.Should().Be(new LocalityAssignment(correction, alert));
    }

    [Theory]
    [InlineData("Carrera 200 # 300-16 Sur", Locality.Usme, LocalityAlerts.PlateNotFound)]
    [InlineData("Carrera 200 Este # 300-50 Sur", Locality.SanCristobal, null)]
    [InlineData("Carrera 200 Este # 300-16", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 Este # 300-40", null, LocalityAlerts.AddressNotFound)]
    [InlineData("Carrera 200 Este # 300-50", Locality.SanCristobal, LocalityAlerts.CheckQuadrant)]
    public void Review_WrittenQuadrant_IsNeverDropped(string address, Locality? correction, string? alert)
    {
        var result = new LocalityReviewer(FindPlates, FindBlocks).Review(address, "BOGOTA");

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
    [InlineData("Carrera 200 # 303-10", "SUBA", null)]
    [InlineData("Carrera 200 # 303-10", "BOSA", Locality.Suba)]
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

    [Fact]
    public void LocalityAlerts_Texts_AreTheEightAgreedOnes()
    {
        var texts = typeof(LocalityAlerts)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()!);

        texts.Should().BeEquivalentTo(
            "Dirección incompleta", "Otro municipio", "Revisar Sur o Este", "Localidad no coincide",
            "Límite de localidad", "Otra localidad", "Placa no encontrada", "Dirección no encontrada");
    }

    private static IReadOnlyList<Plate> FindPlates(string road, string cross) =>
        _plates.GetValueOrDefault((road, cross), []);

    private static IReadOnlyList<Block> FindBlocks(string road) => [];
}
