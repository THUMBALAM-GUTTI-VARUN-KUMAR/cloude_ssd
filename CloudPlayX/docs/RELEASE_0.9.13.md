# CLOUDPLAY X 0.9.13

- Adds Set up in Steam: verifies file creation, flush, rename and readback, checks Steam library registration, and guides first-time registration through Steam Storage settings without editing Steam configuration.
- Limits simultaneous cloud upload staging to four requests, protects the configured free-space reserve while staging, and returns retryable errors without deleting native pending writes.
- Smart Cache now counts preserved interrupted Steam writes in local disk usage.
- First-run disk detection and validation run with bounded background checks, validate finite values and require a local NTFS cache that supports sparse files.
- Setup bundles the genuine Microsoft WebView2 bootstrapper for first-time TeraBox website sign-in. Downloads are required only if the runtime is missing. The installer remains self-contained for .NET and includes WinFsp.
- Makes the API throttling regression deterministic instead of relying on random failures.

The virtual drive still needs local SSD space for active and pending writes. The native cache size is a cleanup target, not a hard quota for dirty/open files. Cloud provider speed and Steam/Rockstar ownership requirements still apply.

On this PC, a hash-verified sparse rewrite of the preserved recovery backup reclaimed 20.819 GiB without deleting its contents. This maintenance is separate from active cache cleanup.
