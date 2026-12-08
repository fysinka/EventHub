using Microsoft.Extensions.Caching.Memory;

namespace EventHub.Web.Infrastructure.Email;

public sealed class EmailSubmissionLimit : IDisposable
{
    private readonly MemoryCache recent = new(new MemoryCacheOptions { SizeLimit = 4096 });
    private readonly object gate = new();

    public bool TryAcquire(string recipient, IdentityEmailKind kind)
    {
        var key = (recipient.ToUpperInvariant(), kind);
        lock (gate)
        {
            if (recent.TryGetValue(key, out _))
            {
                return false;
            }

            recent.Set(key, true, new MemoryCacheEntryOptions
            {
                Size = 1,
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
            });

            return recent.TryGetValue(key, out _);
        }
    }

    public void Dispose() => recent.Dispose();
}
