using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rafenely.UI.Foundation.Abstractions;
using Rafenely.UI.Foundation.Configuration;
using Rafenely.UI.Foundation.Services;

namespace Rafenely.UI.Foundation;

/// <summary>
/// Dependency injection registration extensions for Rafenely UI Foundation.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Rafenely UI Foundation services, including <see cref="NavigationRegistry"/>,
    /// <see cref="IAppFeedbackService"/>, a default in-memory <see cref="IPreferencesStore"/> fallback,
    /// and any configured <see cref="ISettingSection"/> implementations.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configure">Optional fluent configuration callback for <see cref="RafenelyUIOptions"/>.</param>
    /// <returns>The configured <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddRafenelyUI(
        this IServiceCollection services,
        Action<RafenelyUIOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new RafenelyUIOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddSingleton(new NavigationRegistry(options.NavItems));
        services.AddScoped<IAppFeedbackService, AppFeedbackService>();
        services.TryAddSingleton<IPreferencesStore, InMemoryPreferencesStore>();

        foreach (var sectionType in options.SettingSectionTypes)
        {
            services.AddTransient(typeof(ISettingSection), sectionType);
        }

        return services;
    }
}
