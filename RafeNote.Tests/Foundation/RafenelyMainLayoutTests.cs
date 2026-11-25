using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Rafenely.UI.Foundation;
using Rafenely.UI.Foundation.Abstractions;
using Rafenely.UI.Foundation.Configuration;
using Rafenely.UI.Foundation.Layout;
using Rafenely.UI.Foundation.Pages;

namespace RafeNote.Tests.Foundation;

public sealed class RafenelyMainLayoutTests : BunitContext
{
    [Fact]
    public void RafenelyMainLayout_ShouldRenderOrderedNavItemsBrandAndBodyWithDefaultDarkTheme()
    {
        Services.AddRafenelyUI(options => options
            .WithAppTitle("RafeNote")
            .AddNavItem("Settings", "/settings", "⚙", order: 30)
            .AddNavItem("Capture", "/", "⚡", order: 10)
            .AddNavItem("Review", "/review", "📥", order: 20));

        var cut = Render<RafenelyMainLayout>(parameters => parameters
            .Add(p => p.Body, (RenderFragment)(builder =>
            {
                builder.OpenElement(0, "p");
                builder.AddAttribute(1, "class", "test-body");
                builder.AddContent(2, "Main content");
                builder.CloseElement();
            })));

        var shell = cut.Find(".rf-shell");
        Assert.Equal("dark", shell.GetAttribute("data-theme"));
        Assert.Equal("RafeNote", cut.Find(".rf-nav-brand").TextContent.Trim());
        Assert.Equal("Main content", cut.Find(".test-body").TextContent.Trim());

        var navLinks = cut.FindAll(".rf-nav-link");
        Assert.Equal(3, navLinks.Count);

        var renderedLabels = cut.FindAll(".rf-nav-label").Select(el => el.TextContent.Trim()).ToArray();
        var renderedHrefs = navLinks.Select(el => el.GetAttribute("href") ?? string.Empty).ToArray();

        Assert.Equal(["Capture", "Review", "Settings"], renderedLabels);
        Assert.Equal(["/", "/review", "/settings"], renderedHrefs);
    }

    [Fact]
    public void RafenelyMainLayout_ShouldApplyPersistedThemeFromPreferencesStore()
    {
        Services.AddRafenelyUI();
        var preferences = Services.GetRequiredService<IPreferencesStore>();
        preferences.Set(RafenelyUIOptions.ThemePreferenceKey, RafenelyUIOptions.LightTheme);

        var cut = Render<RafenelyMainLayout>();

        Assert.Equal("light", cut.Find(".rf-shell").GetAttribute("data-theme"));
    }

    [Fact]
    public void RafenelyMainLayout_ShouldRenderAndDismissToastsPublishedToFeedbackService()
    {
        Services.AddRafenelyUI();
        var feedback = Services.GetRequiredService<IAppFeedbackService>();

        var cut = Render<RafenelyMainLayout>();
        Assert.Empty(cut.FindAll(".rf-toast"));

        feedback.ShowSuccess("Spark saved!", TimeSpan.Zero);
        feedback.ShowError("Sync failed", TimeSpan.Zero);

        cut.WaitForAssertion(() =>
        {
            var toasts = cut.FindAll(".rf-toast");
            Assert.Equal(2, toasts.Count);

            Assert.Equal("success", toasts[0].GetAttribute("data-toast-level"));
            Assert.Equal("status", toasts[0].GetAttribute("role"));
            Assert.Contains("Spark saved!", toasts[0].TextContent);

            Assert.Equal("error", toasts[1].GetAttribute("data-toast-level"));
            Assert.Equal("alert", toasts[1].GetAttribute("role"));
            Assert.Contains("Sync failed", toasts[1].TextContent);
        });

        cut.FindAll(".rf-toast-dismiss")[0].Click();

        cut.WaitForAssertion(() =>
        {
            var remaining = cut.FindAll(".rf-toast");
            Assert.Single(remaining);
            Assert.Contains("Sync failed", remaining[0].TextContent);
        });
    }

    [Fact]
    public void RafenelyMainLayout_ShouldUpdateThemeLive_WhenChangedInsideSettingsPage()
    {
        Services.AddRafenelyUI();
        var preferences = Services.GetRequiredService<IPreferencesStore>();

        var cut = Render<RafenelyMainLayout>(parameters => parameters
            .Add(p => p.Body, (RenderFragment)(builder =>
            {
                builder.OpenComponent<SettingsPage>(0);
                builder.CloseComponent();
            })));

        Assert.Equal("dark", cut.Find(".rf-shell").GetAttribute("data-theme"));

        cut.Find("[data-theme-option='light']").Click();

        Assert.Equal("light", cut.Find(".rf-shell").GetAttribute("data-theme"));
        Assert.Equal("light", preferences.Get(RafenelyUIOptions.ThemePreferenceKey, "dark"));
    }
}
