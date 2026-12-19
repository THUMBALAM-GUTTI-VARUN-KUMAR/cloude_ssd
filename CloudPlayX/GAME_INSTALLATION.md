# Game installation on cloud drives

How games get onto a CLOUDPLAY X drive (`G:`/`X:` Google Drive, `T:` TeraBox) and what actually works.

| Mode | What it is | Status |
|---|---|---|
| **A. Direct installation** | A launcher or installer writes straight to the cloud drive | Partially implemented: the drive accepts writes (write-back cache, verified upload). **Steam was tried on the Google Drive drive and failed** (see below) |
| **B. Managed installation** | Installer writes to local staging, CLOUDPLAY X uploads the result | Covered by Mode C: install normally to an SSD folder, then import. A pipelined/chunked installer capture is **not implemented** |
| **C. Import an existing game** | Upload a game already installed on this PC, verify it, add it to the library | **Implemented and verified** |
| **D. Full local** | Download the whole game from the cloud when it cannot run from the drive | Implemented (Install locally…); not in the automated suite |

## Mode C: Import installed game to cloud

**Game Library → Import installed game to cloud**

1. Choose the game folder on your PC and the cloud drive. The default cloud folder is `Games/<folder name>`.
2. **Check** scans the folder, adds up the size, compares it with free cloud space, and blocks files larger than the
   plan allows (TeraBox Free: 4 GB per file). It also warns about Steam games (they may still need Steam to start).
3. **Import**:
   1. computes SHA-256 for every file;
   2. uploads with `rclone copy`. This is **resumable**: a stopped or failed import continues where it stopped (measured:
      re-running a finished 384 MiB import took 1.9 s with 5 API calls);
   3. verifies the cloud copy. Google Drive uses MD5 checksums and sizes. TeraBox compares sizes, or with **Full
      verification** downloads everything again and compares it byte by byte;
   4. writes `.cloudplayx-manifest.json` (every file's size and SHA-256) **last**. A folder without it is an
      incomplete import;
   5. refreshes the drive listing and adds the game to the library with a compatibility report.
4. Your local folder is never changed. After a verified import you may click **Move local copy to Recycle Bin…**,
   which asks again, mentions that saves stored inside the game folder go with it, and only uses the Recycle Bin.

Verified: the DRM-free CPX demo game (384 MiB, 9 files) was imported into TeraBox (mock) with full verification
(14–16 s on the local mock), byte-identical in the cloud, then launched from `T:` by the launcher (exit 0).

Space: importing needs no extra local space (it reads the existing folder). Uploading to TeraBox stages one file at a
time in the cache folder.

## Mode A: launchers writing to the drive

- **Steam on the Google Drive drive (X:)**: tried by the user on this PC. The download stalled at "Stopping
  download". Steam pre-allocates and rewrites large files in place; on a cloud drive every rewrite means re-uploading
  whole files (Google Drive has no partial update). **Not supported.** Install with Steam to a local SSD, then use
  Mode C for games that run without Steam, or keep Steam games local.
- **Epic Games Launcher, GOG Galaxy**: not tested. Expect the same problem with pre-allocation and in-place patching.
- **Standalone installers / portable games**: can write to the drive, but slowly (every file is uploaded after
  write-back). Installing locally and importing is faster and verifiable.
- **TeraBox (T:)**: TeraBox has no partial-update API either (a changed file is uploaded again as a whole), and free
  accounts refuse files over 4 GB, so launcher installs on `T:` are not recommended.

CLOUDPLAY X never alters a Steam or Epic installation and never bypasses ownership checks, DRM or anti-cheat. A game
copied out of a launcher library still needs that launcher if the game checks for it.

## Updates and patches

Patching a game on a cloud drive rewrites files, which means re-uploading them in full. Patch the local
installation and import again: unchanged files are skipped, changed files are uploaded.
