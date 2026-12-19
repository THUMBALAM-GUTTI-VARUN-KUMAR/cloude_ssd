# CLOUDPLAY X native writeback patch

This is a modified rclone v1.75.2 build, identified as `v1.75.2-cloudplayx.5`.
Upstream: https://github.com/rclone/rclone/tree/v1.75.2 (MIT license).

Steam modifies files that may be only partly cached. Upstream `Item._actualClose`
downloads every missing range before returning a dirty file close. Slow or failed
cloud reads can occupy WinFsp dispatch threads and stall Steam or Explorer. Cache
reload uses the same close path, so an interrupted write can also delay mounting.

The patch moves missing-range hydration into rclone's existing bounded writeback
queue. Close saves sparse-range metadata and closes the local handle promptly.
Writeback opens an internal handle, fills missing ranges, verifies every range is
present, and only then uploads. A reopen cancels hydration before reusing the
handle. Failed hydration keeps the file dirty and retryable. Synchronous
writeback retains the upstream behavior. At most half of the upload workers (`--transfers`) may wait on hydration; the
rest stay free for files that are already complete (cloudplayx.3). This does not bypass game ownership or
make uncached reads independent of the cloud provider.

## Rebuild

Use Go 1.26 or newer; this build used the checksum-verified official Go 1.27.3
Windows AMD64 archive. Download and extract:

https://codeload.github.com/rclone/rclone/tar.gz/refs/tags/v1.75.2

Archive SHA256: `68afd7f68c84bd978966feae2116339aa7bf454b39c573910c462e87c3774d5a`.
Verify this hash before extracting. From the extracted source directory:

1. Apply `deferred-hydration.patch` with `git apply`.
2. Copy `cloudplayx_test.go`, `cloudplayx_stats_test.go` `cloudplayx_progress.go`, `cloudplayx_delete.go` and `cloudplayx_delete_test.go` into `vfs/vfscache/`.
3. Run `go test ./vfs ./vfs/vfscache ./vfs/vfscache/writeback ./vfs/vfscache/downloaders -count=1 -timeout=180s`.
4. Set `CGO_ENABLED=0` and run `go build -tags cmount -trimpath -ldflags "-s -w -X github.com/rclone/rclone/fs.Version=v1.75.2-cloudplayx.5" -o rclone.exe .`.
5. Run the application integration suite with `CPX_TEST_RCLONE` pointing at this
   binary before packaging it. Retain upstream `COPYING` alongside the binary.
6. Put the tested binary into `tools/rclone/rclone.exe`. Record its SHA256 as
   `<hash>  rclone.exe` in `tools/rclone/SHA256SUMS.cloudplayx.5`.

The native regression verifies prompt close, cancellation on reopen, exact
patched and original bytes, and sparse-write recovery after worker restart.
The original unpatched driver fails the close regression, as expected.

This patch is released under the same MIT license as rclone.

The cloudplayx.3 build adds durable atomic sparse-metadata replacement, local hashed Steam progress checkpoints (four distinct versions per file, up to 4 MiB per source), and open-file telemetry used to refuse planned drive removal while applications have files open. Checkpoints are recovery evidence and are never automatically applied over Steam.

The cloudplayx.4 build publishes the external open-handle count atomically. Drive statistics no longer take each cached file’s mutex, which could stall the status endpoint and other cache requests during slow file I/O. The regression holds a file mutex while checking that statistics return promptly and continue reporting an open handle accurately.

The cloudplayx.5 build preserves locally modified Steam staging files before the upstream delete path removes their cache. Closed, idle dirty files are copied sparsely with their exact valid-range map and SHA256 per range to `steam-data-recovery` under the configured native cache directory. Missing ranges remain missing. The payload and recovery record are flushed before deletion proceeds. In-use files, insufficient disk space (including the configured reserve, with a minimum 256 MiB), and failed snapshots refuse deletion. Clean files do not create snapshots. Recovery copies are retained as evidence; they use physical local disk space and are never automatically applied over Steam or automatically deleted.

The new WinFsp regression patches a partly cached file, deletes it before upload, and verifies both the local patch snapshot and the original cloud archive. It fails with cloudplayx.4 (the unique patch was discarded) and passes with cloudplayx.5. These changes prevent this data-loss case; provider read speed, entitlement and complete-game integrity remain separate requirements.
