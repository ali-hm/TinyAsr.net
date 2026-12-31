# Contract

Call StartStreamingAsync on the engine. Await ProcessAudioAsync for successive
mono chunks, then StopStreamingAsync once. The result includes final events.
Partial text supersedes earlier provisional output. Commit appends final words.
Replace supersedes the committed sequence. Closing the session releases its slot.
Reject late writes and concurrent operations.
