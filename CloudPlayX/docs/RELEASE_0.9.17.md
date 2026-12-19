# CLOUDPLAY X 0.9.17 Preview

Steam cleanup could remove a newer, locally modified game file from the native cache before the bridge archived its older cloud copy. This preview preserves the known local ranges in a sparse recovery snapshot before allowing that deletion. A failed snapshot or an in-use file refuses deletion. Missing sparse ranges are never presented as valid zero bytes.

Protected cloud cleanup now also records the original and archive paths locally before requesting the server move. A move that succeeds on the server but loses its reply retains a recovery mapping.

Recovery snapshots are retained in `steam-data-recovery` inside the configured native cache directory. Their valid ranges and SHA256 hashes are in `recovery.json`; unlisted holes are missing data. Snapshots use local disk space and are not automatically restored or deleted. Existing cloud data, credentials and GTA progress backups are retained.

The completion options added in 0.9.16 remain available: do nothing, launch the game, shut down, or restart, with a cancellable countdown and write-drain checks. No power action is enabled by default.

This is a preview, not a verified public launch. Slow uncached provider reads, GTA entitlement failures and full-game verification remain unresolved. The current recovery inventory is a size check, not proof of game integrity or successful gameplay. Ghost of Tsushima's black screen and installation on another PC/account also remain unverified.
