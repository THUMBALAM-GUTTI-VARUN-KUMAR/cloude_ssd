# Validation: 0.9.15 preview

2026-10-21, Windows x64 / WinFsp 2.1.25156.

- 129/129 unit tests passed.
- Three native Go package suites passed, including metadata failure preservation and Steam checkpoint retention.
- 13/13 real-mount integration tests passed: six TeraBoxChunkedDrive cases and seven Persistence cases. The driver was named rclone.exe and had SHA256 744bc6bb45c1efbcf60898cdf8b2db31f6db11f1bc736f9c74371ebc0327b17e.
- Desktop, CLI and Agent published self-contained for win-x64; desktop build passed without warnings.
- Setup built at dist/CloudPlayX-0.9.15-setup.exe, SHA256 0820ad496f325de75c367afcd2be77861966d657e067e42fbe290cbb2d2c4ff1.
- Before any drive update, all seven live GTA Steam progress files were copied, flushed and SHA256-verified at G:/CloudPlayX-recovery/gta-before-0915-2026-10-21T10-39-37-931Z. Steam manifest recorded BytesDownloaded 73969705648 and BytesStaged 75690646565 (UI: 64 percent).
- To protect that active partial installation, the existing native mount is being retained until GTA completes. Setup was installed successfully alongside the previous folder at C:/Users/MSI/AppData/Local/Programs/CloudPlayX-0.9.15 (installer exit 0; no Windows restart). The old UI handed T: to the agent and the new UI adopted it. Steam PID 24368 and native drive PID 20832 remained running; T: was not remounted. GTA resumed from BytesDownloaded 73969705648 and advanced to UI 67 percent (71.9 GiB of 93 GiB), then paused normally for disk pressure.
- At 16:26 IST the new app recovered the cloud worker using its bridge watchdog after a bridge-only shutdown. The mount process remained 20832. The installed native .3 binary is staged but the active mount remains .2 until a safe engine switch.
- Live acceptance remains incomplete: TeraBox cold reads are returning at only a few KiB/s on several partial files, preventing fast writeback. GTA completion/gameplay are not yet verified. A temporary Steam 16000 Kbps download limit was enabled during the monitored resume test (previous setting: no limit).

## Cache relocation and Windows restart acceptance (17:31 IST)

- A second seven-file GTA checkpoint was verified before relocation at `G:/CloudPlayX-recovery/gta-before-cache-move-2026-10-21T11-08-23-367Z`: downloaded 79,435,944,000 bytes, staged 81,239,391,269 bytes.
- Steam exited normally. The stopped D: cache was copied with sparse allocation preserved to `G:/CloudPlayX/cache`; all 155 files were checked across two verification runs. The first run stopped on local disk exhaustion; verification continued from the first unchecked file after freeing generated build output. Evidence: `G:/CloudPlayX-recovery/cache-migration-0915-verified.json`.
- After T: remounted with native .3, Steam resumed at exactly 79,435,944,000 downloaded bytes. Only then was the verified old D: cache removed. The older freeze-recovery archive remains on D:.
- The temporary Steam download throttle was removed. Cache settings are G:, 50 GiB target, 8 GiB minimum free reserve. Dirty/open files may exceed the eviction target.
- User performed a normal Windows restart. T: returned automatically. Steam logged restart recovery at 17:31:04 with 86,065,469,344/99,890,851,584 downloaded bytes and 88,100,982,309 staged bytes, then continued at about 75 Mbps. This validates this PC/account and orderly reboot only.
- Startup unexpectedly ran the older install folder and native .2; current Run registration points to the new .15 folder. The latest native fixes were therefore not active after this reboot. Final installed engine/startup verification remains required.
- Native .4 adds nonblocking atomic open-file telemetry. Its busy-item regression failed before the fix and passed afterward; all three Go package suites passed. Real WinFsp integration is being rerun before packaging.

## Native .4 integration follow-up

- The .4 real-mount run passed 12 of 13 tests. The remaining case correctly refused unmount while a Windows cached handle had not yet closed, including immediately after the application disposed its handle.
- Added a bounded ten-second preflight wait; the focused real-mount open-handle regression then passed. The guard continues to refuse removal while the test actively holds its handle and verifies exact bytes remain readable.
- Test evidence: release-0915-native4.trx (12 passed, one failed before the wait) and release-0915-open-guard.trx (one passed after the wait).
- On 2026-10-22 Steam records all 99,890,851,584 download bytes and 103,219,693,669 staged bytes, but remains in Verifying Staged. Cloud-only directory listing confirms GTA executable and archives under /CLOUDPLAY X/SteamLibrary/steamapps/downloading/3240220. GTA installation/gameplay remain unverified.

## Isolated read cooldown regression

The existing persistent-trickle test was extended with a different healthy cloud file. It reproduced the bug before the fix: expected HTTP 200 but received 503 during another file’s cooldown. The bridge now keys cooldown admission by relative file path; its provider-slow status remains an overall diagnostic. Byte/range validation, finite read deadlines and same-file cooldown remain enabled.

Final candidate checks: all 129 unit tests passed before the isolated-cooldown change; all 26 bridge tests passed after that change. The updated persistent-trickle regression includes byte-exact reading of an unrelated healthy cloud object during the failing object’s cooldown. Two real WinFsp tests passed after the change: safe open-file refusal followed by successful close/unmount, and slow cold recovery preserving capacity for ready uploads (`release-0915-read-fix.trx`).

Immediately before final packaging, all seven completed-download GTA progress files were double-read, flushed to a new recovery folder, and SHA256-verified. Manifest still records 99,890,851,584 downloaded bytes. Recovery folder: `G:/CloudPlayX-recovery/gta-complete-before-final-0915-2026-10-21T19-02-12-640Z`.

Final setup rebuilt with native .4 and isolated cooldown changes: `dist/CloudPlayX-0.9.15-setup.exe`, SHA256 `c06155074cfe340fe1a1eb52e31a7da25476f789b701a2a4c214bc852119d541`. Silent installation into the .15 folder completed successfully. Updated UI adopted the existing T: mount without interruption; updated bridge worker started from the .15 folder. The current Run entry points to the .15 agent. Native-engine activation is being performed through the UI controlled unmount path; it remains separate from installer success.

## Live engine activation (2026-10-22 00:39 IST)

- The UI controlled unmount completed; Steam then exited normally. No game/cache files were removed. A separate backup of all 235 native metadata records was double-read, JSON-parsed and SHA256-verified before the switch: `G:/CloudPlayX-recovery/native-metadata-before-final-0915-2026-10-21T19-07-43-279Z`.
- T: remounted from the installed .15 folder using native .4, SHA256 `ade63793a56dfda1afdec4705e835608cfdd7ab6e3eec12d6cc9bef443bfa348`. Live stats now include openFiles and respond during file activity.
- After reopening Steam, its log at 00:39:56 resumed exactly 99,890,851,584/99,890,851,584 downloaded bytes and 103,219,693,669 staged bytes. Verification restarted; installation and gameplay are still unverified.
- Windows reports volume label `TeraBox Cloud SSD`, total 1,099,511,627,776 bytes and available 774,200,508,416 bytes. The shortened label is active. Visual Explorer capacity-text confirmation was not completed because the user was using/minimizing the window.
- Future startup is registered to the .15 agent. A second reboot with this exact final engine has not been tested.
