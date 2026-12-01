"""Shared summary statistics: median, p95, spread. Nearest-rank percentiles (no interpolation) so
small samples report values that were actually observed."""
import math


def pct(values, p):
    v = sorted(values)
    if not v:
        return None
    return v[max(0, math.ceil(p / 100 * len(v)) - 1)]


def summary(values):
    v = [x for x in values if x is not None]
    if not v:
        return {"n": 0}
    med = pct(v, 50)
    q1, q3 = pct(v, 25), pct(v, 75)
    return {"n": len(v), "median": med, "p95": pct(v, 95), "min": min(v), "max": max(v),
            "iqr": q3 - q1, "spread_pct": round(100 * (q3 - q1) / med, 1) if med else None}


def fmt(s, unit="ms"):
    if not s or s.get("n", 0) == 0:
        return "–"
    return f"{s['median']:,} / {s['p95']:,} {unit} (min {s['min']:,}, max {s['max']:,}, IQR {s['iqr']:,})"
