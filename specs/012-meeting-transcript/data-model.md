# Data model

A meeting has zero or more chronological turns. Each turn has a required
speaker label and display name, original start and end, audio source, TinyLID
decision, optional selected language, nullable text and timed words.
The speaker count is optional, from 1 to 16. Names are optional and
recording-local. A turn lasts at most 30 seconds. Word times stay within it.
