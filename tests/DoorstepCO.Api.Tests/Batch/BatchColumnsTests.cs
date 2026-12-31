using DoorstepCO.Api.Batch;

namespace DoorstepCO.Api.Tests.Batch;

public sealed class BatchColumnsTests
{
    [Theory]
    [InlineData("Dirección destinatario")]
    [InlineData("DIRECCION_ENTREGA")]
    [InlineData("DireccionDestinatario")]
    [InlineData("Dir. cliente")]
    [InlineData("DOMICILIO")]
    [InlineData("Delivery Address")]
    public void FindInput_SimilarAddressHeader_ReturnsItsPosition(string header)
    {
        BatchColumns.FindInput(["ID", header], BatchColumns.AddressHeader).Should().Be(1);
    }

    [Theory]
    [InlineData("Dirección remitente")]
    [InlineData("Dirección de correo")]
    [InlineData("DireccionOrigen")]
    [InlineData("Director")]
    [InlineData("Ciudad")]
    public void FindInput_HeaderAboutSomethingElse_ReturnsMinusOne(string header)
    {
        BatchColumns.FindInput([header], BatchColumns.AddressHeader).Should().Be(-1);
    }

    [Fact]
    public void FindInput_ExactAndSimilarHeaders_PrefersTheExactOne()
    {
        BatchColumns.FindInput(["Dirección 1", "Dirección", "Dirección 2"], BatchColumns.AddressHeader).Should().Be(1);
    }

    [Fact]
    public void FindInput_SenderAndRecipient_ReturnsTheRecipient()
    {
        BatchColumns.FindInput(["Dirección remitente", "Dirección destinatario"], BatchColumns.AddressHeader)
            .Should().Be(1);
    }

    [Theory]
    [InlineData("Localidad destino", 0)]
    [InlineData("Ciudad", -1)]
    public void FindInput_LocalityHeader_ReturnsItsPosition(string header, int expected)
    {
        BatchColumns.FindInput([header], BatchColumns.LocalityHeader).Should().Be(expected);
    }

    [Fact]
    public void FindInput_SeveralLocalityHeaders_UsesNone()
    {
        BatchColumns.FindInput(["Localidad 1", "Localidad 2"], BatchColumns.LocalityHeader).Should().Be(-1);
    }

    [Fact]
    public void FindAll_NoAddressHeader_ReportsTheColumnsOfTheFile()
    {
        var act = () => BatchColumns.FindAll([" ID ", "", "Destino"], [BatchColumns.AddressHeader]);

        act.Should().Throw<BatchFileException>().Which.Columns.Should().Equal("ID", "Destino");
    }
}
