using Microsoft.IdentityModel.Tokens;

namespace BrigadaDePoda.Api.Authentication;

internal sealed class JwksSigningKeyResolver
{
    private readonly string _jwksUrl;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly object _lock = new();
    private IEnumerable<SecurityKey>? _cache;
    private DateTime _cacheExpiresAt = DateTime.MinValue;

    public JwksSigningKeyResolver(string jwksUrl, IHttpClientFactory httpClientFactory)
    {
        _jwksUrl = jwksUrl;
        _httpClientFactory = httpClientFactory;
    }

    public IEnumerable<SecurityKey> GetSigningKeys()
    {
        if (_cache is not null && DateTime.UtcNow < _cacheExpiresAt)
            return _cache;

        lock (_lock)
        {
            if (_cache is not null && DateTime.UtcNow < _cacheExpiresAt)
                return _cache;

            using var client = _httpClientFactory.CreateClient();
            var json = client.GetStringAsync(_jwksUrl).GetAwaiter().GetResult();
            _cache = new JsonWebKeySet(json).GetSigningKeys();
            _cacheExpiresAt = DateTime.UtcNow.AddHours(1);
            return _cache;
        }
    }
}
