using Xunit;

namespace WuberHelper.Tests;

public sealed class StartupRegistrationTests
{
    private sealed class FakeMsixStartup : IStartupRegistry
    {
        public bool IsEnabled() => false;
        public void SetEnabled(bool enabled) { }
    }

    private sealed class FakeRegistryStartup : IStartupRegistry
    {
        public bool IsEnabled() => false;
        public void SetEnabled(bool enabled) { }
    }

    // The two Helpers write the same data file, so the original's lock must keep the exact name it uses.
    [Fact]
    public void Locks_AreOurOwnAndTheOriginalHelpers()
    {
        Assert.Equal(@"Local\SoulcabHelper_SingleInstance", Program.OwnLock);
        Assert.Equal(@"Local\WuberHelper_SingleInstance", Program.OriginalHelperLock);
    }

    [Theory]
    [InlineData("soulcab.ico")]
    [InlineData("logo-96.png")]
    [InlineData("wheel-256.png")]
    [InlineData("crystal-160.png")]
    public void Artwork_IsInTheApp(string name)
    {
        using Stream? s = typeof(Program).Assembly.GetManifestResourceStream("WuberHelper.Resources." + name);
        Assert.NotNull(s);
        Assert.Equal("SoulcabHelper", typeof(Program).Assembly.GetName().Name);
    }

    [Fact]
    public void Create_WhenPackaged_ReturnsMsixStartup()
    {
        IStartupRegistry created = StartupRegistration.Create(
            isPackaged: () => true,
            createMsix: () => new FakeMsixStartup(),
            createRegistry: () => new FakeRegistryStartup());

        Assert.IsType<FakeMsixStartup>(created);
    }

    [Fact]
    public void Create_WhenUnpackaged_ReturnsRegistryStartup()
    {
        IStartupRegistry created = StartupRegistration.Create(
            isPackaged: () => false,
            createMsix: () => new FakeMsixStartup(),
            createRegistry: () => new FakeRegistryStartup());

        Assert.IsType<FakeRegistryStartup>(created);
    }
}
