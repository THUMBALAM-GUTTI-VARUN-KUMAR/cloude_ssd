# Large file virtualization

## The question

TeraBox Free refuses files over 4 GB, and AAA games ship larger archives. On this PC, Red Dead Redemption 2 has 8
files over 4 GiB (largest 7.96 GiB) and Black Myth: Wukong has 7 (largest 35.18 GiB). Can CLOUDPLAY X store one logical
file as several smaller cloud objects, so the game still sees one file?

## Decision (Part 2, 2026-10-19): yes, for TeraBox, by the account owner's choice

0.8.0 decided against splitting files to fit TeraBox's per-file plan limit. The account owner has now explicitly asked
for it. The total storage quota is unchanged and still enforced: every part counts against the 1 TB, and CLOUDPLAY X
reports quota use honestly. This reverses the 0.8.0 decision on the owner's instruction. Whether TeraBox considers
this acceptable under its terms is a risk the owner has accepted, as for the website connection (TERABOX_INTEGRATION.md
§0).

## How it works

- **Engine.** rclone's built-in **chunker** overlay, the proven mechanism (no second engine). The app creates a
  `terabox-chunked` remote (`type = chunker`, `remote = terabox:`, `hash_type = md5`, `chunk_size` = setting) on top of
  the bridge remote. TeraBox drives mount `terabox-chunked:`.
- **Storage layout.** A file larger than the part size is stored as `name.rclone_chunk.001 … .NNN` plus a small
  metadata object named like the file. The metadata holds the logical size, the part count and an MD5 of the whole file.
  Windows sees one ordinary file with the original name and size.
- **Small files.** Files smaller than one part are stored unchanged, and files that were already stored natively stay
  readable through the chunked remote. Existing drives are switched automatically at their next mount; no data is
  migrated.
- **Atomicity.** Parts are written under temporary names and renamed when complete (chunker's default "rename"
  transactions). The metadata object is written last, so an interrupted upload never becomes a visible half file.
- **Reads.** A read at offset X goes to part ⌊X / part size⌋ with a ranged request; reads across part boundaries are split
  automatically. The bridge validates every upstream range (Content-Range, length, total size) before passing on bytes.
- **Part size.** Default **1 GiB** (`Settings.TeraBox.ChunkSizeMiB`), always kept below 3.5 GB, under the 4 GB
  (decimal) Free limit.
  - Real-account measurements (TERABOX_INTEGRATION.md) showed that byte ranges are honoured and that throughput is
    capped per account at about 1 MB/s, not per object. Read speed therefore does not depend on part size, and the
    "fetch a whole small chunk" trade-off of a custom chunk store does not apply.
  - Large parts keep the object count low: Wukong's 140 GiB is about 150 objects instead of thousands.
  - The cost of large parts is a re-upload of up to one part after an interrupted import, and up to one part of
    temporary staging space on the cache drive while uploading.
- **Import.** Mode C imports to a chunked TeraBox drive skip the 4 GB blocker; only the native `terabox` remote keeps
  it. Uploads are resumable at file level, and verified parts are not uploaded again.

## Verified

| Test | Result |
|---|---|
| `TeraBoxChunkedDriveTests`: real rclone + WinFsp drive → chunker → bridge → website-transport mock with a **20 MiB per-file plan limit** and 16 MiB parts | 50 MiB file stored as 4 parts, each within the limit, plus a metadata object (< 4 KiB); a 3 MiB file stored unchanged; Windows shows one 50 MiB file; on a **fresh mount with an empty cache**, 26 reads (part boundaries, last bytes, random) and a full SHA-256 match |
| `LargeFileVirtualizationTests` (0.8.0): chunker over a local folder | 50 MiB → 7 parts of 8 MiB; 43 boundary/random reads and SHA-256 exact |
| Real TeraBox account | Chunked storage has **not yet been run on the real account**: the next step is importing a game, see TEST_REPORT.md |

The 0.8.0 test `File_over_plan_limit_is_kept_locally_and_not_split` still passes. It checks the native (unchunked) bridge
remote, which still refuses an oversized file instead of losing it.
