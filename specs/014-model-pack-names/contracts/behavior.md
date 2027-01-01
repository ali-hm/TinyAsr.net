# Contract

Use AliHm.TinyAsr.Models.EnRuUk, FrDe and EnEsItPt for the multilingual
packs. The corresponding legacy suffixes En, De and It bring in these
packages as dependencies. ResolvePath returns a verified installed model.
Unsupported codes fail with UnsupportedLanguage. A missing pair or
damaged installation produces a model error unless a valid candidate exists.

Use ModelRoot or ModelRoots for local assets. TinyLID and speaker factories
accept a root or a list. A caller may opt in to downloads. Only an unavailable
source triggers the GitHub fallback. Reject failed integrity checks.
The SDK, Lid and Speakers packages contain no model files.
