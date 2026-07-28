# Stride `GraphicsProfile.Level_11_2` repro

Minimal reproduction for a long-standing Stride bug: selecting **Default Graphics Profile =
Level 11.2** crashes at startup on the Direct3D backends.

> Upstream issue: **[stride3d/stride#3301](https://github.com/stride3d/stride/issues/3301)** ·
> Fix PR: **[stride3d/stride#3302](https://github.com/stride3d/stride/pull/3302)**
> (branch `fix/graphicsprofile-level-11-2-mapping`)

## Symptom

A project whose Game Settings request **Level 11.2** throws at startup on Direct3D11:

```
System.InvalidOperationException: None of the graphics profiles [Level_11_2] are supported by the
Graphics Device. The highest available profile is [Level_11_1].
   at Stride.Games.GraphicsDeviceManager.FindBestDevice(Boolean anySuitableDevice)
   at Stride.Games.GraphicsDeviceManager.ChangeOrCreateDevice(Boolean forceCreate)
   at Stride.Games.GameBase.InitializeBeforeRun()
```

Direct3D12 also fails (later, at device creation). Vulkan runs.

## Root cause

`GraphicsProfile.Level_11_2 = 0xB200` has **no corresponding native Direct3D feature level**. Real
D3D feature levels jump from `11_1 (0xB100)` straight to `12_0 (0xC000)` — "Direct3D 11.2" was an API
revision that runs on FL 11_1 hardware, not a new feature level. Stride's `GraphicsProfileHelper`
raw-casts the profile to `(D3DFeatureLevel) 0xB200`, a value the API never returns, so device
creation can never match it.

| Backend | Behavior with Level 11.2 |
|---|---|
| **Direct3D11** | `GraphicsAdapter.IsProfileSupported` requests `CreateDevice` at `0xB200` and requires an exact match; it never matches, so the profile is reported unsupported and `GraphicsDeviceManager` throws. |
| **Direct3D12** | `IsProfileSupported` returns `true` unconditionally → the availability check passes → `CreateDevice(0xB200)` then fails (the existing guard only clamps the *lower* bound). |
| **Vulkan** | Ignores the profile and runs. |

This has been present since the initial open-source commit (2018). The June-2025 "Documentation pass
for GraphicsDevice" (`beb66ce9b`) added the `[Display("Level 11.2 ~ like Direct3D 11.2 / Vulkan
1.1")]` label, which makes an unusable option look legitimate in the settings dropdown.

## Reproduction 1 — minimal Stride game (`StrideProject/`)

A **code-only** Stride game (Stride Community Toolkit — no editor or assets) that requests **Level
11.2**, the same tier a project's Game Settings "Default Graphics Profile = Level 11.2" would request:

```
cd StrideProject
dotnet run -c Release
```

Observed output (Stride 4.3.0.2507, Direct3D11):

```
Unhandled exception. System.InvalidOperationException: Graphics profiles [Level_11_2] are not supported by the device. The highest available profile is [Level_11_1].
   at Stride.Games.GraphicsDeviceManager.FindBestDevice(Boolean anySuitableDevice)
```

Same crash as the editor path (`Game Settings → Rendering → Default Graphics Profile = Level 11.2 →
Run`): device creation fails before anything renders. Reproduces on any GPU (and on WARP, per
Reproduction 2). The exact message text varies slightly by Stride version; the crash site
(`FindBestDevice` rejecting `Level_11_2`) is identical.

## Reproduction 2 — WARP software-renderer proof (hardware-independent clincher)

`warp-proof/` is a standalone console app that mirrors Stride's exact `D3D11CreateDevice` call, but
against the **WARP software rasterizer** (`D3D_DRIVER_TYPE_WARP`). WARP advertises feature levels up
to 12.x, so if it *also* rejects `0xB200`, the failure cannot be a hardware/driver capability gap.

```
cd warp-proof
dotnet run -c Release
```

Observed output:

```
WARP software rasterizer -- Stride GraphicsProfile.Level_11_2 (0xB200) proof
==========================================================================
WARP max feature level : 0xC100   [0x00000000]                    <- WARP supports FL 12_1

Request 0xB200 (11_2)  : FAILED   [0x80070057]  matched=0x0000    <- E_INVALIDARG
Request 0xB100 (11_1)  : SUCCEEDED   [0x00000000]  matched=0xB100

WARP advertises a high feature level, yet the non-existent 0xB200 fails while
0xB100 succeeds -> the failure is the invalid requested VALUE, not the hardware.
```

`0x80070057` is `E_INVALIDARG`. WARP reports feature level **12_1** yet rejects `0xB200` and accepts
`0xB100`, proving the fault is the invalid requested value in Stride's mapping — not the GPU/driver.

## The fix

Map `Level_11_2` to its real capability tier (FL 11_1) in the Direct3D profile→feature-level mapping,
so all backends accept it and run at 11_1 (matching Vulkan). Profiles a device genuinely cannot
provide (e.g. `Level_11_x` on FL10-only hardware) still fail correctly — only the invalid-value
failure is removed. See PR **[stride3d/stride#3302](https://github.com/stride3d/stride/pull/3302)**.

## Environment

- Reproduces on Stride `master` and on released versions (the code-only repro uses the published
  Stride 4.3.0.2507 via Stride Community Toolkit 1.0.0-preview.62). The mapping has been wrong since
  the 2018 open-source commit.
- OS: Windows. The WARP proof uses `Silk.NET.Direct3D11` 2.23.0 (the version Stride references).
