using System.Collections.Concurrent;

namespace sigao.api.Services
{
    /// <summary>
    /// Reads that every /daos request repeats, kept while nothing was written (perf round 5): the summary rows of a
    /// viewer's scope (GET projects/summary, its facets, each page, sort and filter change, the bottleneck report)
    /// were read from the database on every call (~100 ms each for an Admin of 5,000 dossiers).
    ///
    /// Valid for one generation of <see cref="AlertCache"/>: any write to the API (a dossier, an access row, a
    /// document) starts a new one, so nobody reads rows from before their change. Entries also expire after
    /// <c>ReadCache:Seconds</c> (default 300; 0 turns the cache off). Concurrent reads of one entry share one load; a
    /// failure is never kept. Callers must not change what they get: it is shared.
    /// </summary>
    public sealed class ReadCache(IConfiguration configuration, AlertCache writes, TimeProvider? clock = null)
    {
        private sealed record Entry(long Generation, DateTime ExpiresAt, Lazy<Task<object>> Value);

        private readonly ConcurrentDictionary<string, Entry> _entries = new();
        private readonly TimeSpan _lifetime = TimeSpan.FromSeconds(Math.Max(0, configuration.GetValue("ReadCache:Seconds", 300)));
        private readonly TimeProvider _clock = clock ?? TimeProvider.System;

        public bool Enabled => _lifetime > TimeSpan.Zero;

        public async Task<T> GetOrLoadAsync<T>(string key, Func<Task<T>> load) where T : class
        {
            if (!Enabled) return await load();

            var now = _clock.GetUtcNow().UtcDateTime;
            var generation = writes.Generation; // read before loading: a write meanwhile makes the result stale
            if (_entries.TryGetValue(key, out var cached) && cached.Generation == generation && cached.ExpiresAt > now)
                return (T)await cached.Value.Value;

            var created = new Entry(generation, now + _lifetime, new Lazy<Task<object>>(async () => await load()));
            var entry = _entries.AddOrUpdate(key, created,
                (_, existing) => existing.Generation == generation && existing.ExpiresAt > now ? existing : created);
            if (entry == created && _entries.Count > 2_000) RemoveStale(now);
            try
            {
                return (T)await entry.Value.Value;
            }
            catch
            {
                _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
                throw;
            }
        }

        private void RemoveStale(DateTime now)
        {
            var generation = writes.Generation;
            foreach (var (key, entry) in _entries)
            {
                if (entry.ExpiresAt <= now || entry.Generation != generation)
                    _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
            }
        }
    }
}
