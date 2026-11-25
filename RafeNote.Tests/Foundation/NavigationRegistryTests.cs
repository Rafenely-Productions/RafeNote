using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Rafenely.UI.Foundation;
using Rafenely.UI.Foundation.Abstractions;
using Rafenely.UI.Foundation.Configuration;
using Rafenely.UI.Foundation.Services;

namespace RafeNote.Tests.Foundation;

public sealed class NavigationRegistryTests
{
    [Fact]
    public void AddRafenelyUI_ShouldRegisterAndOrderNavItemsAscending()
    {
        var services = new ServiceCollection();
        services.AddRafenelyUI(options => options
            .WithAppTitle("RafeNote")
            .AddNavItem("Settings", "/settings", "⚙", order: 100)
            .AddNavItem("Vault", "/vault", "🗂", order: 30)
            .AddNavItem("Capture", "/", "⚡", order: 10)
            .AddNavItem("Review", "/review", "📥", order: 20));

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<NavigationRegistry>();
        var options = provider.GetRequiredService<RafenelyUIOptions>();

        Assert.Equal("RafeNote", options.AppTitle);
        Assert.Equal(RafenelyUIOptions.DarkTheme, options.DefaultTheme);
        Assert.Equal(
            ["Capture", "Review", "Vault", "Settings"],
            registry.Items.Select(i => i.Title).ToArray());
        Assert.Equal(
            ["/", "/review", "/vault", "/settings"],
            registry.Items.Select(i => i.Href).ToArray());
    }

    [Fact]
    public void NavigationRegistry_ShouldPreserveRegistrationOrder_WhenOrdersAreEqual()
    {
        var registry = new NavigationRegistry(
        [
            new NavItem("First", "/first", Order: 10),
            new NavItem("Second", "/second", Order: 10),
            new NavItem("Third", "/third", Order: 10)
        ]);

        Assert.Equal(
            ["First", "Second", "Third"],
            registry.Items.Select(i => i.Title).ToArray());
    }

    [Fact]
    public void AddRafenelyUI_ShouldRegisterSettingsSectionsWithoutDuplicates()
    {
        var services = new ServiceCollection();
        services.AddRafenelyUI(options => options
            .AddSettingsSection<DummySettingsSection>()
            .AddSettingsSection<DummySettingsSection>());

        using var provider = services.BuildServiceProvider();
        var sections = provider.GetServices<ISettingSection>().ToList();

        Assert.Single(sections);
        Assert.IsType<DummySettingsSection>(sections[0]);
    }

    [Fact]
    public void AddRafenelyUI_ShouldNotOverrideHostRegisteredPreferencesStore()
    {
        var hostPreferences = Substitute.For<IPreferencesStore>();
        var services = new ServiceCollection();
        services.AddSingleton(hostPreferences);
        services.AddRafenelyUI();

        using var provider = services.BuildServiceProvider();
        var resolved = provider.GetRequiredService<IPreferencesStore>();

        Assert.Same(hostPreferences, resolved);
    }

    [Fact]
    public void AddRafenelyUI_ShouldProvideInMemoryPreferencesFallback_WhenHostDoesNotRegisterOne()
    {
        var services = new ServiceCollection();
        services.AddRafenelyUI();

        using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IPreferencesStore>();

        Assert.IsType<InMemoryPreferencesStore>(store);
        Assert.Equal("dark", store.Get("missing", "dark"));

        store.Set("theme", "light");
        Assert.True(store.ContainsKey("theme"));
        Assert.Equal("light", store.Get("theme", "dark"));

        store.Remove("theme");
        Assert.False(store.ContainsKey("theme"));
    }

    [Theory]
    [InlineData("", "/valid")]
    [InlineData("   ", "/valid")]
    [InlineData("Valid", "")]
    [InlineData("Valid", "   ")]
    public void AddNavItem_ShouldThrow_WhenTitleOrHrefIsEmpty(string title, string href)
    {
        var options = new RafenelyUIOptions();

        Assert.ThrowsAny<ArgumentException>(() => options.AddNavItem(title, href));
    }

    private sealed class DummySettingsSection : ISettingSection
    {
        public string Title => "Dummy";
        public string? Description => "Dummy section";
        public int Order => 1;
        public Type ComponentType => typeof(DummyComponent);
    }

    private sealed class DummyComponent : ComponentBase
    {
    }
}
