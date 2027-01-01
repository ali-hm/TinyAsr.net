# CLI contract

The release defaults to on-demand downloads. The source build defaults to
offline and accepts --download-missing. Use --offline to prohibit downloads.
The two switches conflict. A model file selected with --model is local.
--root overrides the per-user cache. Listing is read-only. Explicit install
commands remain available. JSON goes to stdout and errors go to stderr.
Exit status 0 indicates success, 1 operational failure and 2 invalid usage.
