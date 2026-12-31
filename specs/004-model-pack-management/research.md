# Research

## Discovery

**Decision** Enumerate local TZF files and inspect each through the native loader.
**Rationale** Pack names alone do not describe the internal language list. The
checked-in manifest records trustworthy defaults. Prefer en-ru-uk for English.
**Alternative** Hardcoded filename matching would omit valid local files.

## Activation

**Decision** Stage immutable directories, then publish an atomic pointer. Resolve
the pointer once for each selected pair. Keep the prior installation usable until
the full candidate is verified. **Rationale** Replacing two files independently
can produce mixed versions. A direct directory remains usable for checked-in packs.

## Switching

**Decision** Use a manager with per-generation request leases. **Rationale**
Disposing a live engine cancels requests. A retired engine must serve its accepted
work until all leases drain. **Alternative** Mutating a loaded model risks use-after-free.

## Updating

**Decision** Compare pinned and latest official Git trees for asset changes.
Require explicit selection and a reviewed manifest for installation. **Rationale**
A moving upstream branch cannot serve as a trusted runtime dependency. The engine
rebuild gate is part of 007.
