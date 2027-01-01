# Data model

- **Decision** Status, language, confidence, analyzed speech duration and verified model path.
- **Interval** Source time range, decision, recognized text and absolute word times.
- **Detector** Immutable native handle, verified VAD, bounded requests and reusable recognizers.


- **Window policy** Fixed duration or adaptive growth, with a bounded source buffer and a cursor into the next input block.
