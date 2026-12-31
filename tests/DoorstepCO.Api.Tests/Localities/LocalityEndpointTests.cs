using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DoorstepCO.Api.Tests.Localities;

public sealed class LocalityEndpointTests : IDisposable
{
    private readonly TestPlates _plates = new();
    private readonly WebApplicationFactory<Program> _factory = new();

    [Theory]
    [InlineData("Carrera 200 # 300A-10", null, "SUBA", null)]
    [InlineData("Carrera 200 # 300A-10", "SUBA", null, null)]
    [InlineData("Carrera 200 # 300A-10", "BOSA", "SUBA", "Otra localidad")]
    [InlineData("Carrera 210 con calle 300", null, "BOSA", "Límite de localidad")]
    [InlineData("Carrera 200 # 300A-10, Soacha", "SUBA", "SOACHA", "Otro municipio")]
    [InlineData(null, null, "BOGOTA", "Dirección incompleta")]
    public async Task PostLocalities_Address_ReturnsCorrectionAndAlert(
        string? address, string? locality, string? correction, string? alert)
    {
        var response = await CreateClient().PostAsJsonAsync("/localities", new { address, locality });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("correction").GetString().Should().Be(correction);
        body.GetProperty("alert").GetString().Should().Be(alert);
    }

    [Fact]
    public async Task PostLocalitiesBatch_CsvFile_AppendsCorrectionAndAlert()
    {
        var csv = "ID;DIRECCION;LOCALIDAD\n1;cra 200 # 300a-10;BOGOTA\n2;cra 200 # 300a-12;Suba\n3;;\n;;\n";

        var response = await CreateClient().PostAsync("/localities/batch", Upload("pedidos.csv", csv));

        response.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("pedidos-localidades.csv");
        (await response.Content.ReadAsStringAsync()).TrimStart('\uFEFF').Should().Be(
            "ID;DIRECCION;LOCALIDAD;ARREGLO;ALERTAS;CODIGO POSTAL\r\n1;cra 200 # 300a-10;BOGOTA;SUBA;;111111\r\n"
            + "2;cra 200 # 300a-12;Suba;;Placa no encontrada;111111\r\n3;;;BOGOTA;Dirección incompleta;\r\n;;;;;\r\n");
    }

    [Fact]
    public async Task PostLocalitiesBatch_ExcelFile_KeepsOriginalCells()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Pedidos");
        sheet.Cell(1, 1).InsertData(new object[]
        {
            new object[] { "GUIA", "DIRECCION", "LOCALIDAD", "FECHA" },
            new object[] { 123456789012, "cra 200 # 300a-10", "KENNEDY", new DateTime(2026, 1, 2) },
        });
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var response = await CreateClient().PostAsync(
            "/localities/batch", Upload("pedidos.xlsx", stream.ToArray()));

        using var output = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        var result = output.Worksheet("Pedidos");
        foreach (var cell in sheet.CellsUsed())
        {
            result.Cell(cell.Address).Value.Should().Be(cell.Value);
        }

        result.Cell(1, 5).GetString().Should().Be("ARREGLO");
        result.Cell(1, 6).GetString().Should().Be("ALERTAS");
        result.Cell(2, 5).GetString().Should().Be("SUBA");
        result.Cell(2, 6).GetString().Should().Be("Otra localidad");
        result.Cell(1, 7).GetString().Should().Be("CODIGO POSTAL");
        result.Cell(2, 7).GetString().Should().Be("111111");
    }

    [Fact]
    public async Task PostLocalitiesBatch_CsvWithoutLocalityColumn_AddsItWithTheLocalityFound()
    {
        var csv = "DIRECCION;ID\ncra 200 # 300a-10;1\ncra 200 # 300a-12;2\ncra 200 # 999-1;3\n;4\n";

        var response = await CreateClient().PostAsync("/localities/batch", Upload("pedidos.csv", csv));

        response.Headers.GetValues("X-Batch-Summary").Single().Should()
            .Contain("\"rows\":4,\"cleanRows\":1").And.Contain("\"count\":1,\"firstRows\":[3]");
        (await response.Content.ReadAsStringAsync()).TrimStart('\uFEFF').Should().Be(
            "DIRECCION;ID;LOCALIDAD;ALERTAS;CODIGO POSTAL\r\ncra 200 # 300a-10;1;SUBA;;111111\r\n"
            + "cra 200 # 300a-12;2;SUBA;Placa no encontrada;111111\r\n"
            + "cra 200 # 999-1;3;BOGOTA;Dirección no encontrada;\r\n;4;BOGOTA;Dirección incompleta;\r\n");
    }

    [Fact]
    public async Task PostLocalitiesBatch_ExcelWithoutLocalityColumn_AddsItWithTheLocalityFound()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Pedidos");
        sheet.Cell(1, 1).Value = "DIRECCION";
        sheet.Cell(2, 1).Value = "cra 200 # 300a-10";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var response = await CreateClient().PostAsync(
            "/localities/batch", Upload("pedidos.xlsx", stream.ToArray()));

        using var output = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        var result = output.Worksheet(1);
        result.Row(1).CellsUsed().Select(cell => cell.GetString())
            .Should().Equal("DIRECCION", "LOCALIDAD", "ALERTAS", "CODIGO POSTAL");
        result.Row(2).CellsUsed().Select(cell => cell.GetString())
            .Should().Equal("cra 200 # 300a-10", "SUBA", "111111");
    }

    [Fact]
    public async Task PostLocalitiesBatch_ExcelRowWithoutAddress_IsBogotaOnlyWhenItHasData()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Pedidos");
        sheet.Cell(1, 1).InsertData(new object[] { new object[] { "DIRECCION", "CLIENTE", "RUTA" } });
        sheet.Cell(2, 2).Value = "Cliente 1";
        sheet.Cell(3, 3).FormulaA1 = "1+1";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var response = await CreateClient().PostAsync(
            "/localities/batch", Upload("pedidos.xlsx", stream.ToArray()));

        using var output = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        var result = output.Worksheet(1);
        result.Cell(2, 4).GetString().Should().Be("BOGOTA");
        result.Cell(2, 5).GetString().Should().Be("Dirección incompleta");
        result.Cell(3, 4).IsEmpty().Should().BeTrue();
        result.Cell(3, 5).IsEmpty().Should().BeTrue();
    }

    [Theory]
    [InlineData("LOCALIDAD\nSUBA\n")]
    [InlineData("ID\n1\n")]
    public async Task PostLocalitiesBatch_NoAddressColumn_ReturnsErrorCode(string csv)
    {
        var response = await CreateClient().PostAsync("/localities/batch", Upload("a.csv", csv));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CodeOf(response)).Should().Be("MissingAddressColumn");
    }

    [Fact]
    public async Task PostVerifiedAddressesBatch_NoLocalityColumn_ReturnsErrorCode()
    {
        var response = await CreateClient(verified: true).PostAsync(
            "/verified-addresses/batch", Upload("a.csv", "DIRECCION\nCL 1 # 2-3\n"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CodeOf(response)).Should().Be("MissingLocalityColumn");
    }

    [Fact]
    public async Task VerifiedAddresses_ByDefault_DoNotExist()
    {
        var client = CreateClient();

        (await client.GetAsync("/verified-addresses")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.PostAsJsonAsync("/verified-addresses", new { })).StatusCode
            .Should().Be(HttpStatusCode.NotFound);
        (await client.GetStringAsync("/features")).Should().Be("{\"verifiedAddresses\":false}");
    }

    [Fact]
    public async Task PostVerifiedAddresses_NotConfirmed_SavesNothing()
    {
        var client = CreateClient(verified: true);

        var response = await client.PostAsJsonAsync(
            "/verified-addresses", new { address = "Cra 200 # 300A-10", locality = "Bosa" });

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("saved").GetBoolean().Should().BeFalse();
        body.GetProperty("added")[0].GetProperty("locality").GetString().Should().Be("BOSA");
        File.Exists(VerifiedPath).Should().BeFalse();
    }

    [Fact]
    public async Task PostVerifiedAddresses_Confirmed_WinOverPlates()
    {
        var client = CreateClient(verified: true);
        await client.PostAsJsonAsync(
            "/verified-addresses?confirm=true", new { address = "Cra 200 # 300A-10", locality = "Bosa", postalCode = "110721" });

        var response = await client.PostAsJsonAsync(
            "/localities", new { address = "KR 200 No 300 A 10 apto 1", locality = "BOGOTA" });

        (await response.Content.ReadAsStringAsync()).Should().Be("{\"correction\":\"BOSA\",\"alert\":null,\"postalCode\":\"110721\"}");
        (await client.GetStringAsync("/verified-addresses?search=300a")).Should().Contain("BOSA");
        (await client.GetStringAsync("/verified-addresses?search=nada")).Should().Be("[]");
    }

    [Fact]
    public async Task PostVerifiedAddressesBatch_SecondImport_KeepsBackupAndReportsSkipped()
    {
        var client = CreateClient(verified: true);
        await client.PostAsync(
            "/verified-addresses/batch?confirm=true", Upload("a.csv", "DIRECCION;LOCALIDAD\nCL 1 # 2-3;USME\n"));
        var original = await File.ReadAllBytesAsync(VerifiedPath);

        var response = await client.PostAsync(
            "/verified-addresses/batch?confirm=true",
            Upload("b.csv", "DIRECCION;LOCALIDAD;ARREGLO;ALERTAS\nCL 1 # 2-3;USME;BOSA;\nCL 4 # 5-6;USME;;Otra localidad\n"));

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("changed")[0].GetProperty("to").GetString().Should().Be("BOSA");
        body.GetProperty("skipped")[0].GetProperty("reason").GetString().Should().Be("PendingAlert");
        var backup = Directory.GetFiles(_plates.Folder, "*.bak.csv").Should().ContainSingle().Which;
        (await File.ReadAllBytesAsync(backup)).Should().Equal(original);
        (await File.ReadAllTextAsync(VerifiedPath)).Should().Contain("CL 1 # 2-3;BOSA").And.NotContain("CL 4");
    }

    [Fact]
    public async Task PostVerifiedAddressesBatch_OldListWithoutPostalCode_AddsTheReviewedOne()
    {
        await File.WriteAllTextAsync(VerifiedPath, "DIRECCION;LOCALIDAD\nCL 1 # 2-3;USME\n");
        var client = CreateClient(verified: true);

        await client.PostAsync(
            "/verified-addresses/batch?confirm=true",
            Upload("b.csv", "DIRECCION;LOCALIDAD;ALERTAS;CODIGO POSTAL\nCL 1 # 2-3;USME;;110511\n"));

        (await File.ReadAllTextAsync(VerifiedPath)).TrimStart('\uFEFF').Should().Be(
            "DIRECCION;LOCALIDAD;CODIGO POSTAL\r\nCL 1 # 2-3;USME;110511\r\n");
    }

    [Fact]
    public async Task PostLocalitiesBatch_VerifiedEnabled_NeverAddsToTheList()
    {
        var client = CreateClient(verified: true);

        await client.PostAsync(
            "/localities/batch", Upload("a.csv", "DIRECCION;LOCALIDAD\ncra 200 # 300a-10;SUBA\n"));

        File.Exists(VerifiedPath).Should().BeFalse();
    }

    [Fact]
    public async Task PostLocalities_DamagedVerifiedFile_ReturnsErrorCodeAndKeepsFile()
    {
        await File.WriteAllTextAsync(VerifiedPath, "DIRECCION;LOCALIDAD\nCL 1 # 2-3;Narnia\n");
        var client = CreateClient(verified: true);

        var response = await client.PostAsJsonAsync(
            "/verified-addresses?confirm=true", new { address = "CL 4 # 5-6", locality = "Bosa" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await CodeOf(response)).Should().Be("VerifiedFileUnavailable");
        (await File.ReadAllTextAsync(VerifiedPath)).Should().Contain("Narnia");
    }

    public void Dispose()
    {
        _factory.Dispose();
        _plates.Dispose();
    }

    private string VerifiedPath => Path.Combine(_plates.Folder, "verified-addresses.csv");

    private HttpClient CreateClient(bool verified = false) => _factory
        .WithWebHostBuilder(host => host
            .UseSetting("Plates:Path", _plates.DatabasePath)
            .UseSetting("VerifiedAddresses:Enabled", verified.ToString())
            .UseSetting("VerifiedAddresses:Path", VerifiedPath))
        .CreateClient();

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static MultipartFormDataContent Upload(string fileName, string text) =>
        Upload(fileName, Encoding.UTF8.GetBytes(text));

    private static MultipartFormDataContent Upload(string fileName, byte[] bytes) =>
        new() { { new ByteArrayContent(bytes), "file", fileName } };
}
