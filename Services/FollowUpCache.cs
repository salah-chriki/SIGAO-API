using System.Collections.Concurrent;
using System.Text.Json;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    /// <summary>
    /// Each dossier's follow-up (who holds it, since when, its level), as DossierHoldService computes it, kept while
    /// nothing was written (perf round 5). The /daos sort by wait (« attente », « arrivée », « âge ») computes it for every
    /// matching dossier on each page change (1.1 s for an Admin of 5,000), and the dashboards, the supervision inbox and
    /// the alert centre compute it again for the same dossiers.
    ///
    /// An entry is valid for the generation of <see cref="AlertCache"/> it was computed in: any write to the API (a
    /// dossier, a document, the work calendar, the thresholds) starts a new one, so nobody reads a follow-up computed
    /// before their change. Entries also expire after <c>FollowUp:CacheSeconds</c> (default 300; 0 turns the cache
    /// off) and with the day (the waits are counted to today). The key is everything the computation takes from its
    /// caller (stage, budget, revisions, markets): two callers that describe a dossier differently never share one.
    /// </summary>
    public sealed class FollowUpCache(IConfiguration configuration, AlertCache writes, TimeProvider? clock = null)
    {
        private sealed record Entry(long Generation, DateTime ExpiresAt, FollowUpDto? Value);

        private readonly ConcurrentDictionary<string, Entry> _entries = new();
        private readonly TimeSpan _lifetime = TimeSpan.FromSeconds(Math.Max(0, configuration.GetValue("FollowUp:CacheSeconds", 300)));
        private readonly TimeProvider _clock = clock ?? TimeProvider.System;

        public bool Enabled => _lifetime > TimeSpan.Zero;

        /// <summary>The generation to compute in: read before computing, so a write meanwhile makes the result stale.</summary>
        public long Generation => writes.Generation;

        public static string Key(HoldSubject subject, DateTime today) =>
            $"{today:yyyyMMdd}|{subject.ProjectId}|{subject.Stage}|{subject.EstimatedBudget}|{subject.HasRevisions}|"
            + JsonSerializer.Serialize(subject.Markets);

        public bool TryGet(string key, long generation, out FollowUpDto? value)
        {
            value = null;
            if (!Enabled || !_entries.TryGetValue(key, out var entry)) return false;
            if (entry.Generation != generation || entry.ExpiresAt <= _clock.GetUtcNow().UtcDateTime) return false;
            value = entry.Value;
            return true;
        }

        public void Set(string key, long generation, FollowUpDto? value)
        {
            if (!Enabled || generation != writes.Generation) return; // a write started meanwhile: not kept
            var now = _clock.GetUtcNow().UtcDateTime;
            _entries[key] = new Entry(generation, now + _lifetime, value);
            if (_entries.Count > 50_000) RemoveStale(now);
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
