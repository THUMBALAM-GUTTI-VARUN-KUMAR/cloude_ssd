# CLOUDPLAY X 0.9.8 — recovery and Steam launch changes

This build improves recovery. It is not a guarantee that every game can play from a cold TeraBox cache.

## User behavior

- Play restores the configured drive and its TeraBox bridge before accessing the game. A degraded drive is reused on
  its existing letter instead of attempting a duplicate mount. A drive still recovering reports that state.
- Games inside an installed Steam library are identified from their matching app manifest and launched using
  `steam.exe -applaunch`. The app waits for the selected game's executable, and does not track Steam as the game.
  Existing Steam sessions stay open. Steam still owns sign-in, ownership, first-run prompts and updates.
- A process starts as **Starting** until a game window appears. Runtime alone no longer marks a title verified.
- CLOUDPLAY downloads have a SQLite journal. Interrupted full-cache and full-local jobs resume automatically when
  their drive is available. Paused jobs remain paused. The game details show progress; Pause/Resume controls operate
  on CLOUDPLAY-managed transfers. Steam downloads continue to use Steam's controls and recovery records.
- The cache stays owned by rclone. Full-cache recovery reads through the mount, reusing present ranges and allowing
  rclone to validate source changes. Full-local rclone copies resume at file boundaries (completed files are reused;
  a partly copied individual file may restart). This is not byte-perfect resumption of every transfer type.
- A separate desktop watcher starts the background supervisor after the desktop process ends, including a crash.
  Permanent drives return at Windows sign-in. Worker and rclone crash recovery retain the same cache and drive letter.
- Settings are flushed to disk before atomic replacement, with a previous-version backup for corrupt-file recovery.

## Protected Steam cleanup

The CLI bridge archives protected deletions and overwritten protected destinations beneath `.cloudplayx-recovery`
in its cloud root. A unique recovery folder retains the original object (or its zero marker); its original and recovery
paths appear in the bridge log. This permits normal cleanup without the former blanket HTTP 403 failure. Protected
ancestor directories are covered too. Unprotected deletes keep their normal semantics. Recovery content consumes cloud
quota until the user reviews and removes it; it is not deleted automatically.

This protects bytes already stored in the provider. Pending writes remain in rclone's dirty cache and need that cache
to survive. Never clear a dirty cache, remove a cloud library, or delete download manifests as a generic repair.

## Local source optimization

See [VERIFIED_LOCAL_SOURCES.md](VERIFIED_LOCAL_SOURCES.md). Verified assets bypass unrelated hash work. Verification
metadata survives bridge restarts; a missing or changed original falls back to the provider. This optimization needs
the original files to remain available and does not make the title cloud-only.

## Validation on 2026-10-21

- 115 unit tests passed, including persisted job intent, explicit pause retention, settings backup recovery, Steam
  manifest matching, byte-exact local sources, corruption rejection and protected cleanup with retained bytes.
- Five persistence integration tests passed with real rclone/WinFsp, including automatic recovery of an interrupted
  cache job and a separate watcher taking over after a simulated desktop crash.
- Four TeraBox integration tests passed: app flow and chunked mounts, including local-source chunk-boundary reads.
- Mock-provider integration results establish filesystem/recovery behavior, not real-account gaming performance.

## Remaining release blockers and limits

The observed real-account GTA download was stuck waiting for cloud I/O and had also been frozen by an external
scheduled guard. That guard and the hourly speed-probe task were disabled, and Steam was resumed without restarting
it. Queued GTA uploads were temporarily deferred while diagnosis proceeded. A recovery cannot manufacture missing
cloud bytes or repair an invalid Steam ownership ticket.

The previous Ghost of Tsushima source folder on G: was absent during this validation session. Its black-screen issue
has not been verified resolved with cloud-only reads. The connected TeraBox account reported slow/timed-out reads.
This build should not be advertised as zero-error or universally plug-and-play until real-account launch, gameplay,
pause/resume, update and power-loss tests pass on the intended subscriber setup.

Windows processes can lose unsaved in-memory game progress during a crash. Game saves already committed to disk,
Steam's own download records, and the surviving rclone cache are the recovery basis. This build does not snapshot a
running game's memory or promise recovery after loss of the cache disk itself.

Official references: [Steam launch options](https://developer.valvesoftware.com/wiki/Command_line_options#Steam),
[Steam library moves](https://help.steampowered.com/en/faqs/view/4BD4-4528-6B2E-8327),
[rclone VFS caching](https://rclone.org/commands/rclone_mount/#vfs-file-caching), and
[upload queue controls](https://rclone.org/rc/#vfs-queue-set-expiry-set-the-expiry-time-for-an-item-queued-for-upload).
