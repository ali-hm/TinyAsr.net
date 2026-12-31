# Persian digit recording

`persian-digits.wav` joins ten human recordings from the
[PASR corpus](https://github.com/samadvalipour/PASR/tree/818cdfe367e9dfb5fb83661690e9126448b4ba88/dataset/all)
by Samad Valipour. See [the source license](PASR-LICENSE.txt).
The [source label extractor](https://github.com/samadvalipour/PASR/blob/818cdfe367e9dfb5fb83661690e9126448b4ba88/asr.py)
reads the first number in each filename.

The source files follow `<digit>_Ali.Z_0.wav` in order 1 through 9, then 0.
The expected spoken words are **یک دو سه چهار پنج شش هفت هشت نه صفر**.
Each original is two seconds of stereo 8 kHz float PCM. Each was converted
with `ffmpeg -i input.wav -ac 1 -ar 16000 -c:a pcm_s16le output.wav`.
The converted frames were concatenated in label order without added silence.
The resulting mono PCM16 WAV contains 320,000 samples across 20 seconds.

SHA-256 `24721f6c5e8ceda9ce7ca4f6ed5d33482333a423b7ae9f72a8f538b953538680`.
This is a digit recognition smoke test. Broader Persian accuracy is covered by spec 006.
