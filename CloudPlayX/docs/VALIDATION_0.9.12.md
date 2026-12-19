# Validation on 2026-10-21

Installed CLOUDPLAY X 0.9.12 on this PC. Installer completed without a Windows restart. The installed modified native driver SHA256 matches 7a3a7eb8d19d8806d2ff2625e7b81112cb216ae243d0832e0867ff99a39807bf.

- Application unit tests: 123 passed.
- Real WinFsp TeraBox chunked-drive tests: 4 passed.
- Application/agent persistence and crash-recovery tests: 7 passed.
- Native cache, writeback and downloader suites: all passed.
- The original upstream driver failed the new slow-close regression as expected; the patched driver passed.
- The real T: mount became available in approximately 9 seconds while 311 saved writes were queued. Recovered writes subsequently completed successfully; the queue fell below 203, with four active uploads and no errored files reported at that check.
- T: root and Steam directory enumeration remained at approximately 0–2 ms during the observed checks. These are measurements on this PC, not a performance guarantee.
- Steam PID 16932 remained running across the update. GTA V Enhanced resumed through the same client at approximately 74 Mbps, advancing to 33.1 GB of 92.8 GB. The subsequent pause was confirmed by Steam's UI in approximately 3.5 seconds.

GTA was left paused while recovered uploads continue. Its complete installation and successful gameplay are still unverified. Ghost of Tsushima's previously reported black screen has not been retested successfully. This build is not certified as a finished subscriber release, and no zero-error guarantee is made. Existing paused write archives and recovery copies were retained.

Installer: dist/CloudPlayX-0.9.12-setup.exe
Installer SHA256: b04f706533e98c92b066d7e26a4cbc94d672502cfffd1d6a8f214d3d3ee35612
