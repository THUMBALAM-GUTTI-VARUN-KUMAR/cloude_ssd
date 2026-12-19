# 0.9.16 validation — 2026-10-22

- 141/141 unit tests passed.
- 2/2 startup registry tests passed using temporary keys.
- 2/2 real WinFsp integration tests passed (open-handle guard, mount-during-stop guard, cold recovery upload capacity).
- Self-contained Desktop, CLI, Agent publishes succeeded.
- Setup installed successfully without a Windows restart; final installed components match the packaged staging build.
- Native v1.75.2-cloudplayx.4 is mounted on T: using the existing G: cache.
- UI checked: after-completion panel opens, readable names, four Steam games detected including GTA Enhanced, default Do nothing, no actions armed.
- GTA manifest still records 99,890,851,584 of 99,890,851,584 bytes downloaded and 103,219,693,669 of 103,219,693,669 staged. StateFlags 1026 means installation remains incomplete.
- No real power action was executed during tests.

Setup SHA256: afbf9e4add6f8fd5e901113a29d741092d1c5bad6883a91ac7b0cab10f3e7668

Installed component SHA256 values:

```json
[
  {
    "file": "CloudPlayX.dll",
    "sha256": "01b5d0a15ce0163dbdfec23fead3ae6182f6fabdf0f5cf5ce26b3c464c7ad865"
  },
  {
    "file": "CloudPlayX.App.dll",
    "sha256": "ccbd764ea7ef420be63cedf4dc7ed01902cc7c381e5b5a21c6769eb1a79473bd"
  },
  {
    "file": "CloudPlayX.Games.dll",
    "sha256": "9ca171e0717a6d69c31f52a8638a51884d4a854a3dc5b3ab3345f9dea4f3034f"
  },
  {
    "file": "CloudPlayX.Mount.dll",
    "sha256": "a547df70f9b008216f48122fa636a82989a5527ed49fa49af7a0cbc5504d5c26"
  },
  {
    "file": "cpx.dll",
    "sha256": "74fdbff1d94daa407fbb15d9c5dd15560a262e1484184c6c039b221148243676"
  },
  {
    "file": "CloudPlayX.Agent.dll",
    "sha256": "345351ef4df65eed72371a1455c3bf1601c4765a10c981c03c71421c5f632632"
  },
  {
    "file": "tools/rclone/rclone.exe",
    "sha256": "ade63793a56dfda1afdec4705e835608cfdd7ab6e3eec12d6cc9bef443bfa348"
  }
]
```

Open release blockers: GTA verification and gameplay; slow/failing TeraBox reads with pending write hydration; Ghost black screen; independent clean-PC and second-account tests. This is a preview.
