# VL.Advatek_PixLite_Mk3 0.1.0-preview.4 | Test checklist

Record gamma, Windows, controller firmware, package checksum and any error text. Use an idle controller with permission to operate it. Record mode, intensity, saved state and configuration before the test. Isolate outputs for scene tests.

1. If using a preview kit with SHA256SUMS.txt, verify its checksums. Install into a fresh package cache. Open the HowTo example. Confirm the four nodes resolve, network fields are blank and polling is off. Check Help Browser discovery and F1 on each node.
2. Enable polling with an empty address. Expect a clear error and no readings. Disable polling and confirm the error clears.
3. Trigger Scan on the wired adapter. Check the results against the target. Connect by address and compare the displayed status with the controller.
4. With one Status node, switch between powered and unpowered Mk3 devices and back. Expect readings to clear immediately. Compare current in mA and fuse states on powered hardware. Expect Unsupported and empty lists on signal-only devices. Confirm a failed read gives Unknown and an error. Do not induce physical faults.
5. Recall an existing scene. Verify the filename, mode and a single acknowledgement per trigger. Check a missing filename on an isolated test setup. Confirm the actual mode after errors.
6. Start a mapped external source before triggering Go live. Verify live mode, cleared scene and resumed frame rate. Record any visible interruption separately from controller telemetry.
7. Interrupt only the client connection. Check stale values clear and recovery does not repeat a command. Restore the original mode, levels and routing, then disable polling and confirm all clients stop.
8. Open a copy of a previous gallery after replacing only the package reference. Confirm all four nodes and existing links resolve. Do not load both packages together.
