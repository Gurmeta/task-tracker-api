using System.Net;
using TaskTracker.Api.Webhooks;

namespace TaskTracker.Tests;

// The protection against server-side request forgery.
public class PublicNetworkTests
{
    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("10.1.2.3")]
    [InlineData("100.64.0.1")]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.169.254")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("64:ff9b::7f00:1")]
    [InlineData("fc00::1")]
    [InlineData("fe80::1")]
    [InlineData("2002:7f00:1::")]
    public void InternalAddresses_AreNotPublic(string address) =>
        Assert.False(PublicNetwork.IsPublic(IPAddress.Parse(address)));

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("172.32.0.1")]
    [InlineData("2606:4700:4700::1111")]
    public void InternetAddresses_ArePublic(string address) =>
        Assert.True(PublicNetwork.IsPublic(IPAddress.Parse(address)));

    // A name that resolves to the server itself is caught when connecting.
    [Theory]
    [InlineData("http://localhost:1/")]
    [InlineData("http://127.0.0.1:1/")]
    public async Task Handler_RefusesToConnectToTheServerItself(string url)
    {
        using var client = new HttpClient(PublicNetwork.CreateHandler());

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(url));

        Assert.IsType<BlockedAddressException>(error.InnerException);
    }
}
