using System.Net;

namespace VNyan.WebSocketApi.Tests;

/// <summary>What the plugin remembers, and where it listens with it.</summary>
[TestClass]
public sealed class PluginSettingsTests
{
    [TestMethod]
    public void Read_NothingSaved_ListensOnThisComputerWithATokenOfItsOwn()
    {
        PluginSettings settings = Read();

        Assert.AreEqual(IPAddress.Loopback, settings.Address);
        Assert.AreEqual(19072, settings.Port);
        Assert.HasCount(64, settings.Token);
        Assert.AreNotEqual(settings.Token, Read().Token);
    }

    [TestMethod]
    public void Read_OtherComputersAllowed_ListensOnEveryAddressAndKeepsTheToken()
    {
        PluginSettings settings = Read() with { AllowsOtherComputers = true, Port = 20_000 };

        var again = PluginSettings.Read(settings.Write());

        Assert.AreEqual(settings, again);
        Assert.AreEqual(IPAddress.Any, again.Address);
    }

    [TestMethod]
    [DataRow("80", "yes")]
    [DataRow("70000", "")]
    [DataRow("x", "1")]
    public void Read_UnusableValues_StaysOnThisComputerAndTheUsualPort(string port, string allows)
    {
        PluginSettings settings = Read(("Port", port), ("AllowsOtherComputers", allows));

        Assert.AreEqual(IPAddress.Loopback, settings.Address);
        Assert.AreEqual(19072, settings.Port);
    }

    private static PluginSettings Read(params (string Name, string Value)[] saved) =>
        PluginSettings.Read(
            saved.ToDictionary(static s => s.Name, static s => s.Value, StringComparer.Ordinal)
        );
}
