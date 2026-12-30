using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Klyroo.Charts;

/// <summary>Registration of Klyroo.Charts.</summary>
public static class KlyrooChartsServiceCollectionExtensions
{
    private static readonly Func<IServiceProvider, object> ExtensionFactory = sp => sp.GetRequiredService<KlyrooOptions>().Extension<KlyrooChartsOptions>();

    /// <summary>Registers what <see cref="KlyPlot"/> needs: the <see cref="KlyrooChartsOptions"/>, and Klyroo.UI through <c>AddKlyrooUi()</c>, so a second call to <c>AddKlyrooUi()</c> is not needed.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Changes the options. They are stored with the Klyroo.UI options, so a second call changes the same instance.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">A <see cref="KlyrooChartsOptions"/> was registered in <paramref name="services"/> by hand: configure the options here instead.</exception>
    public static IServiceCollection AddKlyrooCharts(this IServiceCollection services, Action<KlyrooChartsOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        // The component reads the options from those of Klyroo.UI. An instance registered by hand would never reach it, so it is refused instead of silently ignored.
        if (services.Any(d => d.ServiceType == typeof(KlyrooChartsOptions) && !ReferenceEquals(d.ImplementationFactory, ExtensionFactory)))
        {
            throw new InvalidOperationException($"{nameof(KlyrooChartsOptions)} is already registered in the service collection. Remove that registration and configure the options with {nameof(AddKlyrooCharts)}(options => ...): they are stored with the Klyroo.UI options, and a second instance would not reach the component.");
        }
        services.AddKlyrooUi(ui => configure?.Invoke(ui.Extension<KlyrooChartsOptions>()));
        services.TryAddSingleton(typeof(KlyrooChartsOptions), ExtensionFactory);
        return services;
    }
}
