# Distribution contract

Only the SDK, Lid and Speakers may appear in the new release record.
Managed resources are limited to the two JSON catalogs. No models or
model-copy targets may enter a package. The SDK and companion APIs accept
external roots. Downloads require explicit SDK opt-in. The distributed CLI
uses the existing automatic cache and offline switch.

The default root is the current working directory's models folder. Explicit
roots and model files take precedence. The first configured root receives
missing files from the pinned source or the project's GitHub mirror.
