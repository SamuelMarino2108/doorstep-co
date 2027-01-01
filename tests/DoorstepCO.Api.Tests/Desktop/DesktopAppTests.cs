using System.Net;
using System.Net.Sockets;
using DoorstepCO.Api.Desktop;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace DoorstepCO.Api.Tests.Desktop;

public sealed class DesktopAppTests
{
    [Fact]
    public void IsEnabled_WithoutDesktopBuild_IsFalse()
    {
        DesktopApp.IsEnabled.Should().BeFalse();
    }

    [Fact]
    public void FindPort_WhenPortIsFree_ReturnsIt()
    {
        var port = FreePort();

        DesktopApp.FindPort(port).Should().Be(port);
    }

    [Fact]
    public void FindPort_WhenPortIsTaken_ReturnsAnotherOne()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var taken = ((IPEndPoint)listener.LocalEndpoint).Port;

        DesktopApp.FindPort(taken).Should().BePositive().And.NotBe(taken);
    }

    [Fact]
    public void Configure_WhenCalled_ListensOnlyOnThisComputerWithVerifiedAddresses()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["AllowedHosts"] = "*";

        DesktopApp.Configure(builder, DesktopApp.UrlFor(5132));

        builder.Configuration["AllowedHosts"].Should().Be("localhost;127.0.0.1");
        builder.Configuration.GetValue<bool>("VerifiedAddresses:Enabled").Should().BeTrue();
        builder.WebHost.GetSetting(WebHostDefaults.ServerUrlsKey).Should().Be("http://127.0.0.1:5132");
    }

    [Fact]
    public async Task IsRunningAsync_WhenNothingAnswers_ReturnsFalse()
    {
        (await DesktopApp.IsRunningAsync(DesktopApp.UrlFor(FreePort()))).Should().BeFalse();
    }

    [Theory]
    [InlineData("""{"verifiedAddresses":true}""", true)]
    [InlineData("another program", false)]
    public async Task IsRunningAsync_WhenSomethingAnswers_RecognizesDoorstep(string answer, bool expected)
    {
        var url = DesktopApp.UrlFor(FreePort());
        await using var app = WebApplication.Create();
        app.Urls.Add(url);
        app.MapGet("/features", () => Results.Text(answer));
        await app.StartAsync();

        (await DesktopApp.IsRunningAsync(url)).Should().Be(expected);
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
