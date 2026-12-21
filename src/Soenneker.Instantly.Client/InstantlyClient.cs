using System;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Instantly.Client.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Extensions.Configuration;

namespace Soenneker.Instantly.Client;

/// <inheritdoc cref="IInstantlyClient" />
public sealed class InstantlyClient : IInstantlyClient
{
    private static readonly Uri _prodBaseAddress = new("https://api.instantly.ai/api/v2/");

    private readonly IHttpClientCache _httpClientCache;
    private readonly string _authHeaderValue;
    private static readonly string _prefix = nameof(InstantlyClient) + ":" + System.Security.Cryptography.RandomNumberGenerator.GetHexString(16, lowercase: true);
    private static long _nextId;
    private readonly string _clientId = string.Create(_prefix.Length + 16, Interlocked.Increment(ref _nextId), static (buffer, id) =>
    {
        _prefix.AsSpan().CopyTo(buffer);
        id.TryFormat(buffer[_prefix.Length..], out _, "x16");
    });

    public InstantlyClient(IHttpClientCache httpClientCache, IConfiguration configuration)
    {
        _httpClientCache = httpClientCache;

        // Fail fast; do not retain IConfiguration.
        var apiKey = configuration.GetStringStrict("Instantly:ApiKey");
        _authHeaderValue = "Bearer " + apiKey;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        // No closure: state passed explicitly + static lambda
        return _httpClientCache.Get(_clientId, _authHeaderValue, static authHeaderValue => new HttpClientOptions
        {
            BaseAddress = _prodBaseAddress,
            DefaultRequestHeaders = new Dictionary<string, string>(1)
            {
                { "Authorization", authHeaderValue }
            }
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_clientId);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_clientId);
    }
}
