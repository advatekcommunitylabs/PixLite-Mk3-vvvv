# VL.Advatek for vvvv gamma

Use a PixLite Mk3 to loop a stored SHOWTime scene while a gallery is empty. When a visitor arrives, switch back to a live pixel stream from vvvv. VL.Advatek controls playback. Supply the live stream separately, for example with VL.IO.ArtNet.

## What each node does

| Node | Purpose |
| --- | --- |
| **Discover** | Finds PixLite Mk3 controllers on the selected network and lists their IP addresses. |
| **Status** | Shows whether the controller is online, its mode, current scene, health and fuse states where available. |
| **PlayScene** | Loops a SHOWTime scene stored on the controller’s microSD card. |
| **Live** | Stops scene playback and switches the controller back to its live input. |

Connect the **Controller** output of **Status** to both **PlayScene** and **Live**.

## Install the preview

Use vvvv gamma 8.0 on Windows and the .NET 10 SDK. From the repository root, run:

    dotnet pack src -c Release -o artifacts

Add the resulting **artifacts** folder as a local NuGet source in gamma. Enable prerelease packages and install **VL.Advatek 0.1.0-preview.1**.

This preview uses HTTP and PixLite API v1.9. Use it on a trusted network with a controller already configured for password-free Operator access. Leave existing access controls in place.

## Try the gallery example

Open [Gallery.vl](help/Gallery.vl). Polling and triggers start off. Use an idle controller, as playback changes affect its outputs.

1. **Discover**. Enter the computer’s local IPv4 address and trigger **Scan**. Copy a controller address from **Addresses**, or skip this step if you know it.
2. **Status**. Enter the PixLite IPv4 address and turn on **Enabled**. Check **Online**, **Mode** and **Health**. The patch shares the **Controller** output with both playback nodes.
3. **PlayScene**. Replace **Idle.scn** with the exact filename of a scene on the controller’s microSD card. Trigger **Recall** once. Check **Mode** and **Scene** to confirm playback.
4. **Live**. Start the live source, then trigger **Go live**. Confirm **Mode** returns to live.

Release each trigger before using it again. Disabling polling leaves the controller in its current mode.

[Report an issue or suggest a change](https://github.com/advatekcommunitylabs/PixLite-Mk3-vvvv/issues).
