using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VNyan.Client.DependencyInjection;

/// <summary>Registers the VNyan client.</summary>
public static class VNyanServiceCollectionExtensions
{
    /// <summary>Adds one <see cref="VNyanClient"/> for the whole application. It still has to be connected.</summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="configure">Changes the options.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddVNyanClient(
        this IServiceCollection services,
        Action<VNyanClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        OptionsBuilder<VNyanClientOptions> options = services.AddOptions<VNyanClientOptions>();
        if (configure is not null)
        {
            _ = options.Configure(configure);
        }

        services.TryAddSingleton(static provider => new VNyanClient(
            provider.GetRequiredService<IOptions<VNyanClientOptions>>().Value,
            provider.GetService<ILogger<VNyanClient>>()
        ));
        return services;
    }
}
