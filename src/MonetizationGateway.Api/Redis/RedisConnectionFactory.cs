
using StackExchange.Redis;

namespace MonetizationGateway.Infrastructure.Redis;

public static class RedisConnectionFactory
{
    private static Lazy<ConnectionMultiplexer>? _lazyConnection;

    public static void Initialize(string configuration)
    {
        _lazyConnection = new Lazy<ConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(configuration));
    }

    public static ConnectionMultiplexer Connection => _lazyConnection!.Value;
}
