using System.Collections.Concurrent;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    /// <summary>
    /// Short-lived cache of the alert centre (GET /api/alerts without projectId), perf/round-4.
    ///
    /// Computing it reads the viewer's whole dashboard dataset and runs the rules on every dossier: ~0.7 s for Admin on
    /// 5,000 dossiers. The header button asks for it every 2 minutes and on focus, in every open tab, while the web store
    /// already treats an answer under 30 s old as fresh. Entries live `Alerts:CacheSeconds` (default 30; 0 turns the
    /// cache off) and are dropped by any write to the API:
    /// <see cref="Invalidate"/> is called when a write request starts and again just before its response starts, so a
    /// user who changed a dossier never reads alerts computed before their change, and an answer computed while a write
    /// was running is never reused. Concurrent requests for the same entry share one computation.
    ///
    /// The cache is per API instance: with several instances, another instance's write is seen at the latest after the
    /// expiry, which the web store's 30 s freshness already allows.
    /// </summary>
    public sealed class AlertCache
    {
        private sealed record Entry(long Generation, DateTime ExpiresAt, Lazy<Task<AlertsResponse>> Value);

        private readonly ConcurrentDictionary<string, Entry> _entries = new();
        private readonly TimeSpan _lifetime;
        private readonly TimeProvider _clock;
        private long _generation;

        public AlertCache(IConfiguration configuration, TimeProvider? clock = null)
        {
            _lifetime = TimeSpan.FromSeconds(Math.Max(0, configuration.GetValue("Alerts:CacheSeconds", 30)));
            _clock = clock ?? TimeProvider.System;
        }

        public bool Enabled => _lifetime > TimeSpan.Zero;

        /// <summary>Something may have changed a dossier, a document, a reading or an account: every entry is stale.</summary>
        public void Invalidate() => Interlocked.Increment(ref _generation);

        /// <summary>Changes with every write: FollowUpCache's entries are valid for one generation too.</summary>
        public long Generation => Interlocked.Read(ref _generation);

        public async Task<AlertsResponse> GetOrComputeAsync(string key, Func<Task<AlertsResponse>> compute)
        {
            if (!Enabled) return await compute();

            var now = _clock.GetUtcNow().UtcDateTime;
            // read before computing: if a write starts meanwhile, this entry is already outdated when it is stored
            var generation = Interlocked.Read(ref _generation);
            if (_entries.TryGetValue(key, out var cached) && cached.Generation == generation && cached.ExpiresAt > now)
                return await cached.Value.Value;

            var created = new Entry(generation, now + _lifetime, new Lazy<Task<AlertsResponse>>(compute));
            var entry = _entries.AddOrUpdate(key, created,
                (_, existing) => existing.Generation == generation && existing.ExpiresAt > now ? existing : created);
            if (entry == created && _entries.Count > 2_000) RemoveExpired(now);
            try
            {
                return await entry.Value.Value;
            }
            catch
            {
                // a failure is never served from the cache
                _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
                throw;
            }
        }

        private void RemoveExpired(DateTime now)
        {
            var generation = Interlocked.Read(ref _generation);
            foreach (var (key, entry) in _entries)
            {
                if (entry.ExpiresAt <= now || entry.Generation != generation)
                    _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
            }
        }
    }
}
