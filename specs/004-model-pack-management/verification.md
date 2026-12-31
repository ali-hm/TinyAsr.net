# Spec 004 verification

Windows 11 x64, .NET 10.0.402, native API 10. The solution built with zero warnings
and errors. See [quickstart](quickstart.md) for the commands.

- **SC-001** The native loader enumerated all [five packs](../../models/manifest.json).
  An arbitrary recognizer filename loaded, a corrupt file reported an error and an
  empty directory returned an empty list.
- **SC-002 and SC-003** An accepted Persian request finished while the manager
  switched to English. A failed German selection retained English. Unload waited
  for an English request, then rejected new requests. Model loads and releases balanced.
- **SC-004 and SC-005** A fresh installation in a temporary root downloaded only
  Persian and its VAD. The offline sample transcribed all ten digits. Repeating
  setup for all five languages with a failing HTTP handler completed without calling
  the handler. English, Russian and Ukrainian resolved to one shared pack.
- **SC-006 and SC-007** Simulated corrupt, interrupted and missing downloads
  preserved both prior hashes. A real replacement in a disposable root activated
  the verified Persian pair and retained the previous files. The read-only check
  reported the pinned revision and upstream HEAD were identical. The PowerShell
  and shell wrappers reused the existing Persian model on Windows.

The [integration suite](../../tests/TinyAsr.IntegrationTests/ModelTests.cs) uses
real native models. The HTTP failure cases are simulated. The English request in
the switch test checks routing and lifetime. English speech accuracy belongs to 006.
