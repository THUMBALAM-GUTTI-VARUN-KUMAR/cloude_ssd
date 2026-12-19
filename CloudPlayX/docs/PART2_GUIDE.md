# Cloud SSD Part 2: TeraBox drive, permanent drive, AAA game test

A beginner-friendly guide for this PC. Everything below was built and tested on 2026-10-19 except where it says
**not yet done**.

## 1. Connect TeraBox (about 2 minutes)

1. Open CLOUDPLAY X, go to **Cloud Drives** and click **Connect TeraBox**.
2. With TeraBox developer keys: **Load terabox-client.json**, then **Sign in with TeraBox** and scan the QR code. This is
   the official way.
3. Without keys, as on this PC: **Sign in with the TeraBox website (unofficial)**.
   1. Read the warning: TeraBox's terms do not allow this, so TeraBox could limit your account.
   2. Tick the box and click **Continue**.
   3. Sign in on the TeraBox page shown in the window. Your password goes only to TeraBox.
4. Drive **T:** appears with your TeraBox capacity (1 TB). Files go to the **CLOUDPLAY X** folder in your TeraBox.
5. If Explorer shows T: without a capacity bar, press **F5** in *This PC*. The current build fetches the quota at
   start-up, so this should not happen any more.

Optional check: `cpx terabox-probe` measures your account (ranges, speed, errors) in a temporary folder and removes it.

## 2. Keep the drive after closing or restarting

On **Cloud Drives**, tick **Keep Cloud SSD Permanent** under the drive.
- Closing the window keeps the drive. A small background program (CloudPlayX.Agent) looks after it.
- After you sign in to Windows, the drive comes back by itself. It starts at sign-in, not before.
- To stop this, untick it. The drive is unmounted once it is idle. Your cloud files, login and cache are kept.
- If **Task Manager → Startup apps** lists *CloudPlayX Cloud SSD* as disabled, the drive will not come back after a restart.

## 3. Disk space: what is local and what is in the cloud

**Smart Cache** shows:
- the cloud library size;
- what is cached on this PC (physical bytes);
- temporary upload staging;
- local Hybrid copies;
- the **total local footprint** and how much space that saves compared with installing locally.

The drive's 1 TB capacity is cloud space, not SSD space.

## 4. How fast TeraBox is (measured on this account)

| | Speed |
|---|---|
| Download, whole account | **about 1 MB/s (~8 Mbps)**; more parallel downloads do not help |
| Upload | about 5–7 MB/s |

So a game cannot be streamed smoothly *live* from a free TeraBox account. Before playing, download what the game needs:

| Mode | What it does | Local disk use |
|---|---|---|
| **Streaming** | Launch straight from T:; data is fetched when the game asks | small; loading waits are long |
| **Prepare for smooth play** (Optimize & Prepare) | after one profiled launch, downloads the data the game read at start-up and in recorded sessions | the working set (e.g. 5–20 GB) |
| **Fully cached** (Game Library → **Fully cache…**) | downloads the whole game and verifies every byte | the whole game; this is not the storage-saving mode |

At 1 MB/s, 10 GB takes about 3 hours and 140 GB about 39 hours. You can stop and continue later; what is already
downloaded stays.

## 5. Put a game on TeraBox (not yet done for a real game)

Files over 4 GB are stored as 1 GiB parts automatically; the game still sees normal files.
1. **Game Library → Import installed game to cloud** and pick the installed game folder (for example
   `D:\SteamLibrary\steamapps\common\BlackMythWukong`, 140 GB). Your local copy is never changed or deleted.
2. Choose the TeraBox drive. The upload takes about **6–8 hours** for 140 GB at the measured speed and can be resumed if
   interrupted.
3. When it finishes, the game is added to the library.

## 6. Real AAA game test (Gate D, not yet done; needs you at the PC)

Candidate: **Black Myth: Wukong**. Its local copy is on the NVMe drive D:, which gives a real SSD baseline. RDR2's local
copy is on an HDD (F:).

### Baseline from the local SSD
1. Pick one save and route of 20–30 minutes.
2. Fix the graphics settings, frame cap and resolution, and keep them identical for every run.
3. Start the game normally through Steam and play the route once to warm the shader cache.
4. Play the route again while PresentMon records:
   `PresentMon-2.3.1-x64.exe --process_name b1-Win64-Shipping.exe --output_file D:\cpx-dev\gate-d\local.csv`
   (PresentMon is in RivaTuner's `Plugins\Client\PresentMonDataProvider` folder; it may need to run as administrator.)

### From the cloud
1. Import the game (section 5). Add it to the library from T:.
2. Steam and anti-cheat: Wukong is launched through Steam's ownership check. If launching the copy on T: makes Steam
   start the local installation instead, we record that and do not work around it.
3. **Prepare for smooth play.** Launch once to profile, then run Optimize & Prepare. Record how much was prepared and
   how long it took.
4. Play the same route with PresentMon (`cloud-prepared.csv`). Play it again (`cloud-warm.csv`).
5. Reboot Windows (permanent drive on), sign in, and play once more (`cloud-after-reboot.csv`).
6. Disconnect the network for 2 minutes during play. The game must either keep running on cached data or fail cleanly.

Pass criteria, declared before measuring:
- no crashes and no corrupted reads;
- no repeated storage-related stalls above 100 ms on the prepared route;
- 1% low and p99 frame time within about 10% of the local baseline (prepared and warm runs);
- the local footprint (Smart Cache "Total local footprint") clearly below the game's 140 GB.

If only Fully cached passes, the result is reported as "fully cached gameplay works; the partial-cache storage-saving
goal is not met".

## 7. On-camera demo checklist

1. Cloud Drives: TeraBox connected, quota shown, the T: drive in Explorer with 1 TB.
2. Smart Cache: total local footprint vs the game's size.
3. Game Library: the game on T:, Prepare or Fully cache, then **Play**.
4. Sustained gameplay with the PresentMon overlay or a recording.
5. Close CLOUDPLAY X: T: stays (Keep Cloud SSD Permanent).
6. Restart Windows and sign in: T: is back without opening the app.
7. Untick the toggle: the drive is unmounted when idle and does not come back after a restart. The cloud files remain.
