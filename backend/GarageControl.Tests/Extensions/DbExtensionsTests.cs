using GarageControl.Extensions;
using Xunit;

namespace GarageControl.Tests.Extensions;

public class DbExtensionsTests
{
    [Fact]
    public void NormalizeConnectionString_StripsUriSchemeFromHostValue()
    {
        const string raw = "Host=tcp://dpg-d7rjs4v7f7vs73d1hut0-a:5432;Port=5432;Database=garagecontrol;Username=admin;Password=secret;Ssl Mode=Require;Trust Server Certificate=true";

        var normalized = DbExtensions.NormalizeConnectionString(raw);

        Assert.Contains("Host=dpg-d7rjs4v7f7vs73d1hut0-a", normalized);
        Assert.DoesNotContain("Host=tcp://", normalized);
        Assert.Contains("Port=5432", normalized);
        Assert.Contains("Database=garagecontrol", normalized);
    }

    [Fact]
    public void NormalizeConnectionString_StripsUriSchemeFromServerValue()
    {
        const string raw = "Server=tcp://dpg-d7rjs4v7f7vs73d1hut0-a:5432;Port=5432;Database=garagecontrol;Username=admin;Password=secret;Ssl Mode=Require;Trust Server Certificate=true";

        var normalized = DbExtensions.NormalizeConnectionString(raw);

        Assert.Contains("Host=dpg-d7rjs4v7f7vs73d1hut0-a", normalized);
        Assert.DoesNotContain("Server=tcp://", normalized);
        Assert.Contains("Port=5432", normalized);
        Assert.Contains("Database=garagecontrol", normalized);
    }

    [Fact]
    public void NormalizeConnectionString_StripsUriSchemeFromQuotedHostValue()
    {
        const string raw = "Host=\"tcp://dpg-d7rjs4v7f7vs73d1hut0-a:5432\";Port=5432;Database=garagecontrol;Username=admin;Password=secret;Ssl Mode=Require;Trust Server Certificate=true";

        var normalized = DbExtensions.NormalizeConnectionString(raw);

        Assert.Contains("Host=dpg-d7rjs4v7f7vs73d1hut0-a", normalized);
        Assert.DoesNotContain("Host=tcp://", normalized);
    }
}
