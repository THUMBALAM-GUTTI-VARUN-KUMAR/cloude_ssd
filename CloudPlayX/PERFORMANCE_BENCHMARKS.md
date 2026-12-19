# Performance benchmarks

All numbers were measured on the development PC (i3-10105F, 16 GB RAM, NVMe SSD, Windows 11, rclone 1.75.2,
WinFsp 2025) with simulated cloud links. **No real TeraBox account and no commercial game were available.** Full
method and raw results: [BENCHMARKS.md](BENCHMARKS.md), `benchmarks/results/`. GPU and frame times were not part of
these storage measurements; no FPS figures are claimed.

## Real stack, DRM-free demo game (54.5 MiB read in 409 reads), 70 Mbps / 80 ms

| | Load time |
|---|---|
| A. Local SSD | 0.09–0.12 s |
| B. Standard rclone mount (defaults), cold | 56.5–65.2 s |
| C. CLOUDPLAY X cold, no profile | 20.3–21.0 s |
| D. CLOUDPLAY X after 2 profiled runs + Optimize & Prepare (~32 s beforehand), unseen level | 7.7–8.2 s |
| D′. CLOUDPLAY X fully cached | 0.15–0.27 s |

## TeraBox path (official-API mock + bridge + rclone + WinFsp, `T:`)

| Measurement | Result |
|---|---|
| Demo game, cold cache, mock limited to 70 Mbps | 18.5–23.0 s load (≈ 148–150 MiB downloaded) |
| Demo game, warm cache | 0.23–0.31 s load (≈ 10–11 MiB of metadata/validation traffic) |
| Import 384 MiB game with full byte verification (local mock, not network bound) | 14–16 s |
| Resume of a finished import | 1.9 s, 5 API calls |
| Uncached read during an outage | fails with an I/O error after ≈ 115–120 s, then recovers with correct data |
| Capacity reporting | Explorer total = TeraBox quota (1 TiB in the test) |

These show that the bridge adds no measurable slowdown compared with the SimCloud runs at the same link speed.
**Real TeraBox speeds are unknown**: community reports, not verified here, mention about 2 MB/s (≈ 16 Mbps) for free
downloads, which would make cold loads several times slower than on a 70 Mbps Google Drive link. The live monitor shows
the real throughput once an account is connected.

## Simulation matrix (trace-driven, 904 MiB working set)

| Link | Standard rclone | CLOUDPLAY X cold | + Optimize & Prepare |
|---|---|---|---|
| 10 Mbps | 4860 s | 960 s | 300 s (891 s prepare) |
| 70 Mbps | 698 s | 237 s | 76 s (184 s prepare) |
| 500 Mbps | 110 s | 130 s | 43 s (81 s prepare) |

Prediction does not create bandwidth: Prepare moves download time out of the loading screen.
