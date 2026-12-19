# Keep Cloud SSD Permanent

Each drive on the **Cloud Drives** page has a **Keep Cloud SSD Permanent** toggle (added in Part 2).

## Why drives used to disappear (0.8.0)

Measured in the code, not guessed:

| Event | 0.8.0 behaviour |
|---|---|
| Window closed | A dialog asked whether to keep drives; the default answer was **No**, which unmounted them. With **Yes**, rclone kept running but nothing supervised it (no crash restart, no resume handling). |
| Sign-out / restart | Windows ended rclone with the session; nothing started CLOUDPLAY X again, so the drive stayed gone until the user opened the app. |

## How it works now

```
 sign-in ─► HKCU\…\Run "CloudPlayX Cloud SSD" ─► CloudPlayX.Agent.exe (supervisor)
                                                     └─► CloudPlayX.Agent.exe --worker ─► rclone mount (WinFsp) ─► T:
 window closes ─► app detaches (rclone keeps running) ─► starts the agent ─► agent adopts the running drive
 window opens  ─► app asks the agent to "release" (pipe) ─► agent detaches + exits ─► app adopts the running drive
```

- **ON**:
  - The drive's letter is saved and becomes fixed.
  - A per-user sign-in entry (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `CloudPlayX Cloud SSD`) starts `CloudPlayX.Agent.exe --logon`.
  - Closing the window hands the drive to the agent. rclone, and for TeraBox the bridge, never stop during the hand-over, so the drive letter stays visible: the tests measured **0 ms** of missing drive.
- **Background agent**:
  - It waits for a network connection and retries failed mounts with bounded backoff (5 s doubling to 5 min). It retries immediately when the network comes back or Windows resumes from sleep.
  - rclone's own crash restart still applies, and a worker crash is restarted by the supervisor.
  - It runs once per user and data folder (mutex plus data-folder lock), so there are no duplicate workers or mounts.
- **Drive-letter conflict**: if another drive holds the letter, the permanent drive waits and reports *"Drive letter T: is used by another drive"*. It never takes another letter and never displaces the other drive.
- **OFF**:
  - The sign-in entry is removed (once no permanent drive is left).
  - The drive is unmounted when idle. If a game is running from it, uploads are pending, or files were read in the last 30 s, you can choose **Unmount when idle** (the drive shows *Unmount pending*) or keep it mounted for now.
  - Cloud files, saved logins and the cache are never deleted.

## When the drive is available

- **After you sign in to Windows**, not before. CLOUDPLAY X saves logins encrypted for your Windows account (DPAPI) and drive letters belong to your sign-in session. A pre-login service could neither decrypt the login nor show the drive in your session, so this is deliberately **sign-in startup, not a boot-time service**.
- If the cloud is unreachable at sign-in, the drive appears as soon as it can be reached. The cache cannot be served before the first successful connection, because rclone needs the remote to start.
- If you disable *CloudPlayX Cloud SSD* in **Task Manager → Startup apps**, CLOUDPLAY X shows that permanent drives will not return, and does not override your choice.

## Control

- `cpx agent status`: the agent's process, drives, retry reasons and sign-in entry state.
- `cpx agent stop`: unmount all drives gracefully (uploads get up to 60 s) and exit. The uninstaller uses this.
- `cpx agent release`: hand the drives to the desktop app.

The control channel is a named pipe created with `CurrentUserOnly`: only your Windows account can connect, and there is no network port. No secrets are passed on command lines or written to logs.

## Limits and what is not verified yet

- **Administrator processes:** a drive letter mounted in your normal (non-elevated) session is normally not visible to programs running *as administrator*, because Windows keeps separate drive maps for the two tokens. Windows' `EnableLinkedConnections` policy changes this. It is a system setting that CLOUDPLAY X does not change. **Not yet tested on this PC.**
- **Real restart, sign-out and sleep/resume:** not yet executed (they need a coordinated reboot). The automated tests cover the hand-over, worker crash, rclone crash, a busy letter at sign-in, an offline cloud at sign-in, duplicate agents, idle-only unmount and stop.
- **Upload drain on sign-out:** when Windows signs out, rclone ends with the session. Data waiting for upload stays in the cache and is uploaded at the next mount.
