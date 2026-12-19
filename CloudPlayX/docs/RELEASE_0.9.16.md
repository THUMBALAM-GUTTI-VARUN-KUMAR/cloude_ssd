# CLOUDPLAY X 0.9.16 Preview

Adds a one-time **After completion** choice: Do nothing (default), Launch game, Shut down PC, or Restart PC.

- Imports and local downloads have a selector before starting. Fully cache has a selector in Game Library.
- The main window's After completion button can watch an installation started in Steam on a mounted cloud drive, and lists scheduled actions with Cancel.
- Steam actions require a final installed manifest, populated installed depots, a real build ID, complete staging/download counters, and no pending full validation. Download complete while still verifying does not qualify.
- Shutdown/restart waits for app transfers, running games, open cloud files and pending cloud writes. Missing drive status blocks the action.
- A 60-second app countdown can be cancelled from the main window. New activity resets it. The background agent brings back the desktop UI before starting a power countdown.
- Actions survive app restarts, restart their countdown after recovery, and are consumed before executing so they cannot replay after a crash. Windows power requests do not force-close other programs. Windows may block them for unsaved work.
- Setup repoints an existing startup entry to the upgraded agent, preserving custom profile arguments and the user's disabled/enabled choice. It does not enable startup for new installations.
- Steam-game detection can use a complete, stable cached manifest, avoiding filesystem stalls while large cloud files are being read. Partial sparse files and changing snapshots are rejected.
- Mounting while the same drive is stopping is rejected; the Mount button is hidden during that transition so two workers cannot take ownership of the same cache.

Import transfers still resume by rerunning the import (completed files are skipped); they are not automatically reconstructed after an application crash. An import action is armed only after the verified import and library registration succeed. Full-cache/local transfer action intent is stored before the transfer starts and follows its existing recovery flow.

## Validation and release status

141 unit tests passed, including completion cancellation, interrupted countdown recovery, one-shot execution, default no-op, pending writes, rejection of incomplete Steam manifests, and rejection of partial cached manifest ranges. No real shutdown or restart was triggered by tests. Two startup registry tests passed using private temporary registry keys. Two real WinFsp integration cases passed for planned unmount/open handles, mounting during shutdown, and upload capacity during slow cold recovery.

This remains a preview, not a verified public launch release. GTA V Enhanced's 99,890,851,584 downloaded bytes are preserved, but Steam installation/verification is still incomplete. Live TeraBox reads have been extremely slow and can return 503; this update does not promise to remove provider-side throughput limits. GTA gameplay, Ghost of Tsushima's black screen, independent clean-PC installation, and another TeraBox account still need validation.

Never describe this build as zero-bug or guarantee stutter-free play of every uncached game. Do not clear the native cache: it contains pending writes and the only local copy of some ranges.
