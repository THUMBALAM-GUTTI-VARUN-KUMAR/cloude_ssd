# TeraBox integration

> **Part 2 update (2026-10-19): unofficial website connection added — read section 0 first.**

## 0. Part 2: website session connection (unofficial)

**Decision reversed, and why.** 0.8.0 used only the official Open Platform and called cookie-based methods unacceptable
because TeraBox's terms forbid non-public interfaces (section 1). The account owner has no developer credentials,
TeraBox still offers them only on application (re-checked 2026-10-19: "Contact us" only), and the owner explicitly
accepted the risk that TeraBox may restrict their account. CLOUDPLAY X therefore adds a second transport, clearly
labelled unofficial. The official transport stays the preferred one.

| | Official (`TeraBoxApi`) | Website session (`TeraBoxWebApi`) |
|---|---|---|
| Sign-in | Device code (QR in the TeraBox app) | The user signs in on terabox.com inside CLOUDPLAY X (WebView2, private profile). The session cookie and page token are captured, checked against TeraBox, stored with DPAPI, and the browser data is cleared |
| Folder | `/From: Other Applications/<App>` | `/CLOUDPLAY X` (`Settings.TeraBox.WebRoot`) |
| Source of the API description | TeraBox integration document | Reviewed source of rclone-extra's TeraBox backend (derrundetisch/rclone-extra `backend/terabox`, MIT; from x1arch's rclone PR #8508), 2026-10-19. No endpoint was invented |
| Download | `/openapi/api/download` dlink + access_tokens | `/api/filemetas?dlink=1`; fallback `/api/home/info` sign + `/api/download`. Redirects are followed by the client: Range is kept, and the cookie is sent only to the same site |
| Upload | precreate → superfile2 (4 MB shards) → create | locateupload host → precreate (placeholder MD5s, as the site does) → superfile2 (4 MiB free / 4–128 MiB Premium shards, each MD5-confirmed) → create; the scrambled file MD5 the site returns is decoded and compared |
| Page token | — | `jsToken` from the `/main` page; refreshed automatically on errno 4000023 / 450016 |
| Session end | refresh token (30 days) | errno -6 / redirect → "sign in again"; `Url-Domain-Prefix` host switch handled |
| Refusals before transfer | plan limit (31208, assumed) | empty files (not supported by the site), plan limit (errno 58; 4 GB Free / 128 GB Premium from the pricing page) |

Neither transport solves captchas or gets around TeraBox's rate or plan limits. `rclone` stays the official,
checksum-verified build; third-party rclone forks are not shipped.

**Bridge hardening (both transports).** Every upstream answer to a range request is checked against the request
before any byte is passed on: status, Content-Range start/end/total, Content-Length, and the scheme of the response.
- A wrong offset or a missing Content-Range is answered with 502, never with data.
- A changed total size means the object changed in the cloud: the cached listing and link are dropped and the read fails.
- A body that ends early is resumed from the exact offset reached (up to 4 attempts).
- 429 and 5xx responses back off and retry.
- A server that ignores Range is handled explicitly: leading bytes are discarded and the event is counted.
- New `/.cloudplayx/status` counters: `rangeMismatches`, `resumes`, `linkRenewals`, `throttledReads`, `objectChanged`.

**Gate A: provider capability probe.** `cpx terabox-probe [--pagination] [--reads N]` runs against the connected
account in a `.cpx-probe-<time>` folder with synthetic files and deletes only that folder. It records:
- account and plan, quota, and the per-file limit the client applies;
- upload and download hashes, and what the listing's MD5 field contains;
- five validated ranged reads, including one across a shard boundary and the last byte;
- a range beyond the end of the file;
- link reuse;
- random 64 KiB read latency (p50/p95/p99 at concurrency 1/2/4);
- what happens when the file is overwritten during a read;
- overwrite, rename/move/copy/delete, missing object, empty file, Unicode names, and (optionally) pagination over 105 entries.

The report is redacted JSON + Markdown in `%LOCALAPPDATA%\CloudPlayX\diagnostics`. Offsets beyond 4 GiB need a > 4 GiB object, which a free plan cannot store natively; the chunked-storage milestone covers that.

| Status | |
|---|---|
| Website transport, bridge, drive (rclone + WinFsp) against the website-surface mock | Verified (mock): `TeraBoxWebTests`, `TeraBoxProbeTests`, `TeraBoxWebDriveTests` |
| WebView2 sign-in on the real site | **Verified (real account, 2026-10-19)**: session captured, account and quota read, drive T: mounted with the real 1 TB quota |
| Gate A capability probe on the real account | **Passed (2026-10-19 21:25, run 3)**: 0 failures. Runs 1 and 2 found three real bugs, fixed below |

### Measured on the real account (free plan, website connection, 2026-10-19)

Raw redacted reports are kept locally (`D:\cpx-dev\probe`). The account ID and quota are left out of this public document.

| Property | Result |
|---|---|
| Byte ranges | **Honoured**: 206 with exact Content-Range for the first byte, across a 4 MiB shard boundary, a middle 1 MiB, the last byte and the last 64 KiB. All bytes matched |
| Range beyond end of file | HTTP **400** (not 416); the bridge answers 416 itself from the known size |
| Download links | API host `dm-d.terabox.com`, redirected to a regional data host (`kul-ddata.terabox.com`); the same link worked again 5 s later; `Accept-Ranges: bytes` |
| Sequential download, 1 stream | **0.94 MB/s (7.5 Mbps)** for a 9 MiB file |
| Random 64 KiB reads | p50 573 / p95 783 ms (1 stream); p50 540 / p95 744 ms (2); p50 491 / p95 654 ms (4). Throughput 0.11 → 0.24 → 0.48 MB/s: it **scales with parallel requests** |
| Upload | 4.79 MB/s (9 MiB, 3 shards of 4 MiB, each shard MD5 confirmed) |
| Listing `md5` field | Not the file's MD5 (and not the scrambled form) for a multi-shard file; not used for verification |
| Overwrite during a read | The open download kept serving the **old version, complete**; the overwritten file got a **new fs_id**, and a new link served the new bytes. No mixed versions |
| Rename, move, copy (async task), delete, Unicode/spaces, missing object | Pass |
| Empty file | Refused by the client before upload (the website interface does not accept 0-byte files) |
| Throttling | None in 133 API calls |
| Parallel large reads (`--throughput`, 32 MiB file, 4 MiB ranges, 22:03–22:06) | 1 stream 0.75 MB/s; 1 x ranges 0.73; **4 parallel 0.99**; 8 parallel 0.92 (one connection forcibly reset by TeraBox); 16 parallel 1.06 MB/s. Every reassembled copy hash-exact. **The free plan caps the account at about 1 MB/s; parallelism does not raise it** |
| Earlier 64 MiB attempts | one whole-file connection broken after 20 s; another single connection slowed to ~14 KB/s for minutes. The bridge now replaces stalled (20 s) or crawling (< 32 KB/s over 15 s) connections and resumes at the exact offset (fault-injection test) |
| Upload | 6.1–7.0 MB/s for 32–64 MiB files |
| Not yet measured | Pagination over 100 entries (`--pagination`), offsets beyond 4 GiB on the real account (chunked storage), session expiry, 429 behaviour under load |

**Bugs found by the real probe and fixed:**
1. **Responses with an invalid charset.** Upload replies are labelled with a charset .NET rejects, so every upload failed ("The character set provided in ContentType is invalid"). TeraBox replies are now always decoded as UTF-8.
2. **0 bytes in the create reply.** For a correctly stored multi-shard file, `create` replied with size 0. The upload is now checked against the stored entry, after a short wait for assembly, instead of the create reply.
3. **Download links answered 403.** The connector withheld the session cookie from download hosts on a different site from the sign-in page. The cookie now goes with the first request to a link TeraBox issued (as in the reviewed source), and on redirects only to TeraBox's own domains.

### Measured 2026-10-20: Steam downloading GTA V Enhanced straight into the drive

| Property | Result |
|---|---|
| Download limit, several files at once (32 MiB files, 08:21–08:30) | 1 file / 1 connection 0.97 MB/s; 1 file / 4 connections 0.96; **4 files at once 1.10**; 4 files × 4 connections 1.00 MB/s. **The cap is per account**: neither more files nor more connections raise it. CLOUDPLAY X does not try to get around it |
| Upload, 4 files in parallel | **7.44 MB/s** (4 × 32 MiB) |
| Steam's space reservation | Steam creates every file at full size, filled with zeros, before downloading (GTA V: 204 files, 98 GB, "preallocated" in 41 s). Uploading those zeros took as long as uploading the game. The bridge now stores a file of only zeros as a ~90-byte marker `<name>.cpxzero-<size>` and serves it back as zeros; real bytes replace it (test: `Space_reservation_is_stored_as_markers_and_filled_parts_replace_them`) |
| Half-written files | Uploading 5 s after a file was closed sent installer files to TeraBox several times while Steam kept filling them. TeraBox drives now wait `TeraBox.MinWriteBackSeconds` (180 s) |
| Parallel renames | TeraBox runs one rename/move/copy/delete task per account and refuses others with **errno 111**. File operations are now sent one at a time and 111 is retried |
| Overnight failure (2026-10-20 03:30) | The cache drive I: (USB NVMe enclosure, Realtek RTL9210) began resetting ~200 times an hour under the sustained load (System log UASPStor 129); uploads stopped and Steam stalled. Not a TeraBox fault. The cache moved to the internal NVMe D: |
| Upload pacing | rclone uploads a file only after Steam closes it; Steam keeps large files open while filling them. Steam's download limit was set to 40 Mbps and a guard closes Steam if the cache disk falls below 15 GB free, restarting it once uploads have caught up |

**What this means for AAA games.** TeraBox Free returns data at about 1 MB/s per account, whatever the client does, so
the game must not wait on TeraBox while it plays. Only data already in the local cache plays at SSD speed:
- First launch of a never-profiled game: `Prepare` now caches all small files plus the first and last 2 MiB of every
  large file (`IndexWarmup`: archive tables of contents; ~1–2 GB for GTA V), and the launch is profiled.
- Later launches: the learned working set is prefetched into the cache (Prepare for smooth play) and kept there.
- Areas never visited before still stream at ~1 MB/s and can stall or show late textures; only a fully cached copy
  avoids that everywhere, and that costs the game's full size on a local disk.
The upload rate (~7 MB/s at best) puts a 100 GB game at about 4 hours of uploading.

Status: **implemented on TeraBox's official Open Platform API; verified end to end against a mock of that API;
not yet verified against TeraBox itself.** Using it with a real account needs TeraBox developer credentials
(see *What is needed to finish verification*).

Researched and built 2026-10-12.

## 1. Research: ways to connect TeraBox

| Option | How it authenticates | Status (Oct 2026) | Permitted? | Used |
|---|---|---|---|---|
| [TeraBox Open Platform](https://www.terabox.com/integrations/docs?lang=en) (official) | OAuth: authorization code or **device code (QR scanned in the TeraBox app)**; token requests signed with `md5(client_id_timestamp_client_secret_private_secret)` | Documented; credentials only for approved apps ("Vendors need to apply for a client_id and client_secret, as well as a private_secret") | Yes | **Yes** |
| [rclone PR #8508](https://github.com/rclone/rclone/pull/8508) (x1arch) | Browser session cookie (`ndus`) + scraped `jsToken` | Open since April 2025, not merged; maintainers said in March 2026 it was close to mergeable; test runs fail with `jsToken not found` and captcha under load | No: undocumented web endpoints | No |
| [x1arch/rclone](https://github.com/x1arch/rclone) fork | Same as the PR | No releases published | No | No |
| [mill-master/rclone-terabox](https://github.com/mill-master/rclone-terabox) | QR login that captures the website's session token | 3 commits, no releases, Linux/macOS build only | No: replays the website's private login | No |
| [derrundetisch/rclone-extra](https://github.com/derrundetisch/rclone-extra) | Pasted browser cookie (BDUSS/STOKEN) | Unofficial fork, no releases on the page | No | No |
| [OpenList TeraBox driver](https://doc.oplist.org/guide/drivers/terabox) | Browser cookie; downloads need the mode the docs label "Crack" (unofficial) | The project says it will not maintain it | No | No |

TeraBox's Terms of Service (Acceptable Use Policy) forbid reverse engineering the Services, using non-public parts of
the Services, circumventing security or authentication measures, and circumventing storage space limits. The localized
versions also forbid access "through means other than the interfaces we publicly support". Every cookie-based option
above relies on the private web API, so CLOUDPLAY X uses only the official Open Platform.

## 2. What the official API offers (from the integration document)

| Need | Official API | Notes |
|---|---|---|
| Login | `/oauth/devicecode` → QR; `/oauth/gettoken` (polling); `/oauth/refreshtoken`; `/oauth/tokeninfo` | Access token valid 2 days, refresh token 30 days, **each refresh token works once** |
| Per-user API domains | `/oauth/tokeninfo` → `api_domain`, `upload_domain` | Cached ≤ 1 hour as recommended |
| Account / plan | `/openapi/uinfo` → `vip_type` (0 free, 1 Premium, 2 Super Premium) | |
| Capacity | `/openapi/api/quota` → `total`, `used` | Shown as the drive's capacity in Explorer |
| Listing | `/openapi/api/list` (paged), `/openapi/api/filemetas` | |
| Reading | `/openapi/api/download` → `dlink` (+ `access_tokens`) | The document does not say whether dlinks honour HTTP `Range`; the bridge handles both cases |
| Writing | `precreate` → `superfile2` shards → `create` (`rtype` 3 = overwrite) | Every shard except the last must be > 4 MB; the bridge uses 4 MiB shards and checks each shard's MD5 returned by the server |
| Rename / move / copy / delete | `/openapi/api/filemanager` | |
| Folder scope | All paths are inside `/From: Other Applications/<App name>/` | CLOUDPLAY X only sees its own folder, never your other TeraBox files |

## 3. How it works

```
Explorer / game ──► T: (WinFsp) ──► rclone mount (VFS block cache, telemetry, prefetch engine)
                                        │ WebDAV over 127.0.0.1 (random password)
                                        ▼
                              cpx terabox-bridge (separate process)
                                        │ HTTPS, official Open Platform API
                                        ▼
                                     TeraBox
```

- **`CloudPlayX.TeraBox`**: `TeraBoxAuth` (device code, signed token exchange, refresh), `TeraBoxApi` (all file
  APIs; refreshes before expiry and on auth errors, one refresh at a time; backs off on frequency control),
  `TeraBoxWebDavBridge` (WebDAV ⇄ API translation: PROPFIND with quota properties, ranged GET via dlinks,
  PUT → staged file → 4 MiB shard upload, MKCOL, MOVE/COPY with Overwrite, DELETE).
- **`TeraBoxService`** (app): login, DPAPI-encrypted token and credential storage, the rclone remote
  `terabox` (type webdav, password obscured inside the DPAPI-encrypted rclone config), and the bridge process
  lifecycle. The bridge is its own process so a drive kept mounted after CLOUDPLAY X closes keeps working.
- Everything above the bridge (cache budget, eviction, telemetry, predictors, Optimize & Prepare, launcher) is the
  same code path as Google Drive.

## 4. Verification status

| Behaviour | Status | Evidence |
|---|---|---|
| Device-code login, signed token exchange, refresh (single-use refresh token, persisted first) | Implemented and verified (mock) | `TeraBoxTests`, `TeraBoxAppFlowTests` |
| `T:` mount through rclone + WinFsp | Implemented and verified (mock) | `TeraBoxDriveTests` |
| Writes through `T:` reach TeraBox intact (1 shard, exactly 4 MiB, 3 shards, 20 MiB) | Implemented and verified (mock) | SHA-256 of the stored objects |
| Cold reads, 40 random ranges + full hash of a 48 MiB file | Implemented and verified (mock) | |
| Rename, move, atomic replace, delete, folder delete | Implemented and verified (mock) | |
| Capacity in Explorer = TeraBox quota | Implemented and verified (mock) | `DriveInfo.TotalSize` = quota (1 TiB) |
| Executable and DRM-free demo game launched from `T:` | Implemented and verified (mock) | `hostname.exe`, CPX demo game cold and warm |
| Token expiry during use | Implemented and verified (mock) | transparent refresh |
| dlinks without Range support | Implemented and verified (mock) | bridge discards leading bytes, reports it |
| File larger than the plan limit | Implemented and verified (mock) | upload refused (HTTP 413), file kept locally, **not split** |
| Network outage during an uncached read | Implemented and verified (mock) | read fails with an I/O error (≈ 2 min), then recovers with correct data |
| Bridge as separate process; app restart with the drive kept mounted | Implemented and verified (mock) | adoption test |
| Real TeraBox account | **Blocked by external requirement** | needs credentials from TeraBox |
| Real TeraBox download speed, throttling, dlink Range behaviour, error codes | **Unverified** | see assumptions |

### Assumptions to confirm with real credentials

1. File APIs report expired tokens with 200002/200003 (documented for `/oauth/tokeninfo` only). The client also
   accepts -6 and 111.
2. Folders are created with `create` + `isdir=1` (the response documents `isdir`, the request table does not).
3. Frequency control on file APIs uses errno 31034 (documented 300001 for token exchange); both are retried.
4. Over-limit files return errno 31208 and a full account returns 31112 (mapped to HTTP 413/507). Other codes still
   fail the upload, just with a generic message.
5. dlinks may or may not honour `Range`; both are handled, but without Range random reads are slow.
6. Community reports (not verified here) say free accounts download at about 2 MB/s (≈ 16 Mbps), well below a
   70 Mbps line. The monitor shows the real speed; the scheduler adapts to measured throughput.

## 5. What is needed to finish verification

1. Apply to TeraBox for Open Platform credentials (the integration document says vendors apply for `client_id`,
   `client_secret` and `private_secret`; it lists no self-service portal, so contact TeraBox through
   https://www.terabox.com/integrations). Ask for device-code mode for a Windows desktop app.
2. Put them in `terabox-client.json`:
   ```json
   {"client_id": "...", "client_secret": "...", "private_secret": "...", "app_name": "CLOUDPLAY X"}
   ```
   Either ship it next to `CloudPlayX.exe` (publisher build: `installer/terabox-client.json` is bundled
   automatically and ignored by git) or load it in **Cloud Drives → Connect TeraBox → Load terabox-client.json…**
   (stored DPAPI-encrypted).
3. Connect, scan the QR code with the TeraBox app, then run the checks in section 4 against the real account and
   record the results in TEST_REPORT.md.

## 6. Limits that stay even with credentials

- Free accounts: files up to 4 GB each (TeraBox's own statement). Many AAA games contain larger archives, so they
  cannot be stored on a free account. CLOUDPLAY X **refuses** such imports instead of splitting files.
- Only the app folder `/From: Other Applications/<App>/` is visible, not files uploaded with the TeraBox app.
- Writes are staged locally before upload (a file being uploaded briefly needs space twice on the cache drive).
- Files added through the TeraBox app or website appear on `T:` after **Refresh listing** (or the 30-minute
  directory cache).

## 7. Testing without an account

```bash
cpx terabox-mock --data C:\temp\tb
```

It prints a `terabox-client.json` for the mock. Load it in **Connect TeraBox** to try the whole flow locally. The mock
approves the QR login automatically.
