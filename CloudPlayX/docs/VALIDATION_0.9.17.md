# 0.9.17 recovery validation — 2026-10-22

- 142 .NET unit tests passed, including recovery mapping after a lost cloud move reply.
- Native Go suites passed: `vfs`, `vfs/vfscache`, `vfs/vfscache/writeback`, `vfs/vfscache/downloaders`.
- Three real WinFsp integration tests passed with native `v1.75.2-cloudplayx.5`: preserve unique dirty ranges during Steam cleanup; retain open download handles during planned unmount; keep upload capacity available during slow cold recovery.
- The new deletion integration test first failed with the installed `.4` native driver because no local recovery snapshot survived. The same test passed with `.5` and verified the saved patch bytes, each recorded range hash, and the original cloud archive.
- All 221 paths from the latest interrupted GTA cleanup were restored or already present, as recorded in `D:/cpx-dev/recovery/gta-archive-restore-20261022.json`. Moves were checked for size and entry type; file content hashes were not checked by this server-side restore.
- A read-only inventory compared 293 cached depot manifest records against the recovered cloud folder: 228 ordinary files matched size, 42 chunk sets matched total size (chunk metadata and contents unverified), 3 directories existed, and 20 files were missing. Missing expected files total 64,593,648 bytes. The inventory does not verify game ownership or gameplay.
- Steam remains stopped to prevent another cleanup of the recovered staging. A previously observed valid-license failure remains unresolved; no entitlement checks were bypassed and no installed state was forged.

Evidence: `.work/test-results/unit-recovery-20261022.trx`, `delete-before-5.trx`, and `delete-after-5.trx`. Recovery inventory: `D:/cpx-dev/recovery/gta-cloud-inventory-20261022.json`.

Not yet validated: complete GTA install and gameplay; Ghost black screen resolution; a fresh PC and second TeraBox account. No actual shutdown or restart action was armed during tests.

Installed preview validation: setup exited 0, all eight checked installed DLL/native hashes matched the staged build, and the 0.9.17 UI reopened with T: mounted. Exactly one native mount process runs from the 0.9.17 program folder. All 311 recorded ranges in the six emergency dirty-file backups (992,284,672 bytes) were independently rehashed successfully.

Older archived copies were checked as possible sources for the 20 missing files. No copy was accepted: 19 downloaded archive payloads hashed as all-zero data, and one provider read failed. These old preallocation copies cannot substitute for the expected game DLLs. They were retained separately and were not applied to the live cache/cloud folder.
