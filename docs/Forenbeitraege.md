# Beiträge für Community-Foren

## Firecore Community Apps

[Firecore lädt Entwickler in dieser Kategorie zum Teilen von Apps ein.](https://community.firecore.com/c/other-gear/community-apps/43) Der [Thread zur kostenlosen Version und zu Dolby/DTS](https://community.firecore.com/t/infuse-free-version-bluray-mkv-mp4-capability/59034) ist geschlossen.

**Title**

CodecFit for Windows · Convert Dolby or DTS tracks to AAC for Infuse Free on Apple TV

**Post**

I developed CodecFit for people who use Infuse Free on Apple TV and have local files with Dolby or DTS soundtracks. If an MKV prompts for Pro, check the audio codec before spending time re-encoding the picture. Converting the affected tracks to AAC can be enough.

CodecFit shows the input video profile and every audio track before export. For example, it can convert a German AC-3 5.1 track to AAC 5.1, copy an existing English AAC track, and keep the original 4K picture. The tracks stay selectable, and the original file stays in place. There’s also a 30-second test export to check playback on your own Apple TV.

CodecFit runs on Windows and uses FFmpeg and FFprobe locally. I used OpenAI Codex to help write and test the app and ImageGen for the illustration in the interface. There are screenshots, a short setup guide and the free download on [GitHub Pages](https://andreasboehlerstudio.github.io/codecfit-downloads/).

I’d appreciate reports with the Apple TV model, Infuse version and input codecs, particularly for files with multiple languages.

## Reddit · r/infusevideoplayer

[The E-AC-3 thread includes a direct answer from Firecore.](https://www.reddit.com/r/infusevideoplayer/comments/1vzn08y/comment/p686op7/) The original question is about iOS, so the reply explicitly identifies Apple TV as the intended setup.

**Reply**

For people finding this thread because an Apple TV local file asks for Pro too, check whether it has E-AC-3 or DTS. If the picture is already compatible, you can often copy it and convert the audio to AAC. That gives you a playable copy to test. Atmos object metadata is lost on the converted track.

I built a free Windows GUI for this called CodecFit. It shows each soundtrack and lets you see which ones will convert before you start. In a file with multiple languages, it can convert the Dolby track, keep the already compatible AAC track, and leave the picture alone. It uses FFmpeg locally. [Screenshots and download](https://andreasboehlerstudio.github.io/codecfit-downloads/)
