# VL.Advatek for vvvv gamma

**0.1.0-preview.2** provides four nodes for PixLite Mk3 controllers. Use the [gallery patch](help/Gallery.vl) to recall a stored SHOWTime scene, switch to a live source and check which mode the controller reports. Send pixel data separately with VL.IO.ArtNet or another live source.

## What each node does

| Node | Purpose |
| --- | --- |
| **Discover** | Finds PixLite Mk3 controllers on the selected network and lists their IP addresses. |
| **Status** | Shows whether the controller is online, its mode, current scene, health and fuse states where available. |
| **PlayScene** | Loops a SHOWTime scene stored on the controller’s microSD card. |
| **Live** | Stops scene playback and switches the controller back to its live input. |

Connect the **Controller** output of **Status** to both **PlayScene** and **Live**.

## Install the preview

Use vvvv gamma 8.0 on Windows with the .NET 10 SDK. The preview uses HTTP and PixLite API v1.9 on a trusted test network. It requires a controller already configured for password-free Operator access. Keep existing access controls in place.

1. Extract the preview ZIP. Keep the package and the help folder together. If working from source, build the package using the commands below.
2. Add the folder containing `VL.Advatek.0.1.0-preview.2.nupkg` as a local package source. Enable prerelease packages and select that exact version. The first restore may also need access to NuGet for vvvv dependencies.
3. Open `help/Gallery.vl`. All triggers and polling start off. The patch contains no controller address or scene media. Check that all four nodes resolve before connecting hardware.

## Try a handover

Use an idle bench controller with an existing scene. Playback and Live commands can change physical outputs. Note the original mode and prepare the live source before switching.

| Node | Action | Expected result |
| --- | --- | --- |
| Discover | Enter the computer's wired IPv4 address and trigger Scan. | Inspect Addresses for the controller IPv4 address. Each scan lasts 500 ms. Skip this step if you already know the address. |
| Status | Enter the controller IPv4 address and turn on Enabled. | Online becomes true. Check Mode, Scene and Health. Fuses follows physical port order. An empty list means unavailable. |
| PlayScene | Replace Idle.scn with an existing filename, then trigger Recall. | Mode changes to playback and Scene shows the filename. The scene loops without a fade. |
| Live | Trigger Go live. | Mode returns to live and Scene clears. |

Status shares its Controller output with both action nodes. Each action starts on a rising edge. Return the trigger to false before repeating. Busy means a request is pending. Accepted pulses for one update after acknowledgement. Use the next Status read to confirm the actual state, particularly after a timeout.

Restore the original operating mode before disabling polling. Disabling clears the displayed state and leaves the controller in its current mode.

## Troubleshooting

- **No discovery results**. Check the local adapter address and multicast connectivity. A known controller address works without discovery.
- **Offline**. Check the address, API support and Operator access. Status retries automatically. A failed read clears stale values. Playback commands are never replayed on reconnect.
- **Scene rejected**. Use the exact ASCII filename including the lowercase .scn extension, up to 63 characters without a path. Use the Error output and confirm the file exists on the controller.
- **No live effect**. Check the external sender and controller input mapping. This package has no streaming, configuration, upload or automatic fallback functions.

## Build from source

Run from the repository root with the .NET 10 SDK. The tests use simulated replies and need no controller. Only the package, documentation, licence and example belong in a distribution.

```powershell
dotnet run --project tests -c Release
dotnet pack src -c Release -o artifacts
```

Select the generated package from the artifacts directory and open the example in the repository's help folder.
