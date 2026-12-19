# CLOUDPLAY X 0.9.15 preview

This candidate addresses failures found during the 2026-10-21 release audit. It is not certified for all Steam games or for stall-free cold cloud gameplay.

- Upload staging reserves remaining bytes across concurrent requests. A second request cannot count space already promised to an incomplete first request. One local write and its accounting update are serialized; cloud uploads remain concurrent.
- Native sparse-cache metadata is written to a flushed transaction file and then replaced atomically, preserving the previous valid ranges if encoding or writing fails.
- Small, fully cached Steam app manifests and depot state patch files receive local SHA256 checkpoints before native handle closure. Four distinct versions per path are kept, capped at 4 MiB of source data each. They are support recovery copies, not an automatic rollback of Steam state.
- Native open-file telemetry blocks planned unmount/repair/update while application files are open. The background agent rejects unsafe stop requests; the desktop stays open if shutdown is refused. This cannot prevent a forced OS shutdown or a native process crash.
- Smart Cache includes checkpoint storage in its recovery footprint.
- Bundled driver: v1.75.2-cloudplayx.4. Native binary SHA256: ade63793a56dfda1afdec4705e835608cfdd7ab6e3eec12d6cc9bef443bfa348.

Validation and remaining release blockers: LAUNCH_READINESS_2026-10-21.md.

- Native drive statistics publish open-file counts atomically, avoiding per-file locks during slow I/O.
- Planned unmount allows up to ten seconds for Windows cached file handles to close, then still refuses if any remain open.
- Explorer uses the drive display name directly, reducing label wrapping that hides capacity text. Visual confirmation on the live drive remains pending a safe remount.
- A slow or timed-out object now cools down independently. It no longer returns 503 for unrelated cloud files; metadata and verified local reads stay available. This does not increase the provider’s transfer rate.
