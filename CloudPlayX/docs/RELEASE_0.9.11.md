# CLOUDPLAY X 0.9.11

Fixes exact-byte cache limits: rclone interprets an unsuffixed number as KiB. Non-round disk-safety budgets now include an explicit B suffix, so a roughly 13 GiB cache cap cannot become roughly 13 TiB. Zero and round binary-unit values are unchanged.

A native WinFsp/rclone integration test queries vfs/stats to verify an odd-sized budget is respected within rclone’s binary-unit rounding, instead of being multiplied by 1024. Existing GTA writes remain paused and preserved. GTA install/resume and Ghost cloud-only launch are not certified ready.

Also fixes an early stop/release race: if the request interrupts initialization before adoption, the agent adopts saved native workers before stopping or handing them over. This prevents an orphaned drive after the bridge exits. A real-process regression test stops an agent immediately after launch and verifies the detached native worker exits.
