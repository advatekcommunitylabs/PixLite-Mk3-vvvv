# VL.Advatek_PixLite_Mk3

Control a PixLite Mk3 from vvvv gamma. Loop a stored SHOWTime scene, then switch back to live input. Use VL.IO.ArtNet or another sender for pixel data.

## What each node does

| Node | Purpose |
| --- | --- |
| **Discover** | Scans the selected network once and lists controller IP addresses. |
| **Status** | Shows connection, mode, scene, health and pixel power monitoring. Supplies the Controller connection to both actions. |
| **PlayScene** | Loops a named SHOWTime scene on the controller’s microSD card. |
| **Live** | Stops scene playback and returns to the configured live input. |

## Try the example

Use vvvv gamma 8.0 on Windows with the .NET 10 SDK. This preview uses HTTP and PixLite API v1.9. Choose a trusted test network and a controller already set up for password-free Operator access. Keep existing security settings in place.

1. If you downloaded the GitHub source ZIP, extract it first. [Build the package](#build-and-test), then add the artifacts folder as a local NuGet source in gamma. Enable prerelease packages and install **VL.Advatek_PixLite_Mk3 0.1.0-preview.5**. The first restore may need NuGet access for dependencies.
2. Open [HowTo Switch between a PixLite scene and live input](help/HowTo%20Switch%20between%20a%20PixLite%20scene%20and%20live%20input.vl). Both addresses start blank. The four nodes are in the **Advatek** category.
3. Enter the computer’s wired IPv4 address and trigger **Scan**. Enter one of the listed addresses in **Controller IPv4**. Skip the scan if you already know the address.
4. Turn on **Poll status**. Check **Online**, **Mode** and **Health**. Confirm the controller is safe to operate before changing its outputs.
5. Replace Idle.scn with a filename from that controller. Trigger **Recall** and check the reported scene. Start your live source and trigger **Go live**. The mode should return to live and the scene should clear.

Each action starts on a rising edge and uses zero fade. Accepted pulses for one update after acknowledgement. Confirm the result with Status. Switching addresses or disabling polling clears readings and leaves the previous device in its current mode.

## Pixel power monitoring

**Available** means Status received output telemetry. Inspect **Current Milliamps** and **Fuses** in physical output order. Zero current is a valid reading. A fuse fault can also indicate an inactive electronic output.

**Unsupported** means the controller reports no powered pixel outputs. **Unknown** means there is no reliable reading yet. Check Online and Error. A failed power read leaves valid playback status available. These pins do not report remote receiver power.

## Updating an earlier preview

Back up the patch. Replace the previous package reference with VL.Advatek_PixLite_Mk3 0.1.0-preview.5 and reopen it. The DLL name changed in preview.5. If any nodes are unresolved, replace them from the Advatek category and reconnect their pins. Check all links before enabling outputs.

## Build and test

Run from the repository root. The tests use simulated replies and contact no devices.

~~~powershell
dotnet run --project tests -c Release
dotnet pack src -c Release -o artifacts
~~~

Use artifacts as the local package source. Follow the [test checklist](CHECKLIST.md) for editor and hardware checks. [Report an issue](https://github.com/advatekcommunitylabs/VL.Advatek_PixLite_Mk3/issues).
