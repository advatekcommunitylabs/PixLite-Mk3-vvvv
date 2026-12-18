# VL.Advatek 0.1.0-preview.2 | Test sheet

Record Windows, gamma and firmware versions, controller model, the package checksum and any error text. Use a dedicated idle test controller with known output levels. Do not change account settings. No device credentials or site-specific media are included.

1. Extract the ZIP into a new folder. Verify the files against SHA256SUMS.txt. Open help/Gallery.vl with the local package source as described in README.md. All four nodes should resolve, polling should be off and the network fields should be empty.
2. With no device connected, try an invalid IPv4 address. Expect an error and empty status fields. Disable polling.
3. Choose the wired adapter and scan. Confirm the target is listed. Connect by its known address as a separate check. Confirm healthy status and compare fuse reporting with the controller. Do not induce a fault.
4. With outputs safely isolated, recall a stored scene. Hold the trigger through several updates. Check a single acknowledgement, then verify playback and the exact filename against the controller.
5. Release Recall. Select Go live. Check one acknowledgement and verify live mode with an empty Scene field.
6. Try a missing filename on an idle bench. Expect an error. Confirm the actual mode. For network loss, isolate only the test client, verify old status is cleared and reconnect. No scene command should repeat.
7. Restore the initial operating mode, output levels and any temporary test routing. Disable polling and confirm Online is false and the fields are clear.

Record any unexpected behaviour with the step number. A controller status check does not establish optical output, fault handling on other models or live stream continuity.
