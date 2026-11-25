using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Rafenely.UI.Foundation;
using Rafenely.UI.Foundation.Abstractions;
using Rafenely.UI.Foundation.Configuration;
using Rafenely.UI.Foundation.Pages;

namespace RafeNote.Tests.Foundation;

public sealed class SettingsPageTests : BunitContext
{
    [Fact]
    public void SettingsPage_ShouldPersistThemeChangesViaPreferencesStore()
    {
        var preferences = Substitute.For<IPreferencesStore>();
        preferences
            .Get(RafenelyUIOptions.ThemePreferenceKey, RafenelyUIOptions.DarkTheme)
            .Returns(RafenelyUIOptions.DarkTheme);

        Services.AddSingleton(preferences);
        Services.AddRafenelyUI();

        var cut = Render<SettingsPage>();

        var darkButton = cut.Find("[data-theme-option='dark']");
        var lightButton = cut.Find("[data-theme-option='light']");

        Assert.Equal("true", darkButton.GetAttribute("aria-pressed"));
        Assert.Equal("false", lightButton.GetAttribute("aria-pressed"));

        lightButton.Click();

        preferences.Received(1).Set(RafenelyUIOptions.ThemePreferenceKey, RafenelyUIOptions.LightTheme);
        Assert.Equal("true", cut.Find("[data-theme-option='light']").GetAttribute("aria-pressed"));
        Assert.Equal("false", cut.Find("[data-theme-option='dark']").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void SettingsPage_ShouldRenderRegisteredSettingSectionsInOrder()
    {
        Services.AddRafenelyUI(options => options
            .AddSettingsSection<SecondSettingSection>()
            .AddSettingsSection<FirstSettingSection>());

        var cut = Render<SettingsPage>();

        var sectionElements = cut.FindAll("[data-setting-section]");
        Assert.Equal(2, sectionElements.Count);
        Assert.Equal("First Section", sectionElements[0].GetAttribute("data-setting-section"));
        Assert.Equal("Second Section", sectionElements[1].GetAttribute("data-setting-section"));

        Assert.Contains("First dynamic component rendered", sectionElements[0].TextContent);
        Assert.Contains("First description", sectionElements[0].TextContent);
        Assert.Contains("Second dynamic component rendered", sectionElements[1].TextContent);
    }

    private sealed class FirstSettingSection : ISettingSection
    {
        public string Title => "First Section";
        public string? Description => "First description";
        public int Order => 10;
        public Type ComponentType => typeof(FirstSectionComponent);
    }

    private sealed class SecondSettingSection : ISettingSection
    {
        public string Title => "Second Section";
        public string? Description => null;
        public int Order => 20;
        public Type ComponentType => typeof(SecondSectionComponent);
    }

    private sealed class FirstSectionComponent : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "First dynamic component rendered");
            builder.CloseElement();
        }
    }

    private sealed class SecondSectionComponent : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "Second dynamic component rendered");
            builder.CloseElement();
        }
    }
}
