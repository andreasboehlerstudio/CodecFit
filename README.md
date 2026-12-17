# CodecFit v1.2.0

CodecFit prüft unter Windows, welche Spuren deiner Videos für **Infuse Free auf dem Apple TV** angepasst werden sollten. Bei einem 4K-Film mit deutschem Dolby-Ton und englischem AAC-Ton kann CodecFit beispielsweise nur die deutsche Tonspur in AAC umwandeln. Das 4K-Bild und der englische Ton bleiben unverändert. Passt die gesamte Datei voraussichtlich schon, legt die Automatik keine Kopie an.

[Öffentliche Produktseite](https://andreasboehlerstudio.github.io/codecfit-downloads/de/) · [Windows-App herunterladen](https://github.com/andreasboehlerstudio/codecfit-downloads/releases/latest/download/CodecFit.exe) · [HandBrake-Vorlage](presets/CodecFit-HandBrake.json) · [Abspieltest](samples/Abspieltest.mp4) · [Anleitung](docs/Anleitung.txt)

Die Produktseite und die drei Downloads liegen im öffentlichen Repository [codecfit-downloads](https://github.com/andreasboehlerstudio/codecfit-downloads). Quellcode, Buildskript und Tests liegen in diesem privaten Projekt-Repository.

![CodecFit mit Profilauswahl links, Eingabeprofil rechts und der Warteschlange unten](docs/CodecFit.png)

## Ein Video prüfen

Du brauchst Windows mit .NET Framework 4.8 und [FFmpeg samt FFprobe](https://ffmpeg.org/download.html). CodecFit wurde mit FFmpeg 8.1.1 Full Build getestet. Die EXE ist nicht digital signiert.

1. Öffne `CodecFit.exe`. Wähle in der dunklen Seitenleiste unter **Automatisch** dein Modell, **Apple TV 4K** oder **Apple TV HD**.
2. Klicke in der **Übersicht** bei der Filmillustration auf **Videos wählen** oder ziehe Dateien ins Fenster. Die Prüfung beginnt automatisch.
3. Markiere ein Video in der **Warteschlange**. Rechts siehst du das **Eingabeprofil** mit Container, Videocodec, Profil, Auflösung und Bildrate. Unter **Zielordner** kannst du den Speicherort ändern. Standardmäßig speichert CodecFit die Ausgabe im Unterordner `Infuse` neben dem Original.
4. Bei einer unsicheren Einschätzung erstellst du mit **30 s testen** einen Ausschnitt. Spiele ihn direkt in Infuse auf dem Apple TV ab.
5. Klicke auf **Anpassen**, um alle empfohlenen Änderungen auszuführen. Die Originaldateien bleiben erhalten.

Mit **Neu prüfen** startest du die Analyse erneut. **Liste leeren** entfernt die Einträge aus der Warteschlange. CodecFit liest die Metadaten der Dateien lokal aus. Die tatsächliche Wiedergabe hängt auch vom Gerät, der Infuse-Version und dem Wiedergabeweg ab.

## Mehrere Tonspuren

Über **Alle Spurdetails** oder per Doppelklick öffnest du die vollständige Liste. Für jede Tonspur stehen die erkannte Sprache, Codec und Kanalbelegung neben der geplanten Ausgabe. Falls die Quelle sie enthält, siehst du auch Titel, Abtastrate, Bitrate und die Markierung der Standardspur. Die Tonspuren bleiben in ihrer ursprünglichen Reihenfolge einzeln auswählbar.

![Beispiel mit drei Tonspuren und den geplanten Änderungen](docs/Tonspuren.png)

## Was die Profile tun

| Profil | Bild | Ton |
|---|---|---|
| Apple TV 4K | Kopiert die Bildspur. Bei geeignetem Dolby-Vision-Profil 8 wird nur die kompatible Basisspur übernommen. | Konvertiert Dolby und DTS in AAC. Mono, Stereo, 5.1 und 7.1 behalten ihre Kanalzahl. |
| Apple TV HD | Passt bei Bedarf Auflösung, Bildrate und HDR an die HD-Ausgabe an. | Wie bei Apple TV 4K. |
| MKV · Stereo | Übernimmt das Originalbild und gibt alle Dateien als MKV aus. | AAC-Stereo |
| MP4 · Full HD | Gibt alle Dateien in H.264 bis 1080p60 in SDR aus. Kopiert geeignete H.264-Spuren. | AAC-Stereo |

Die beiden Profile unter **Manuell** exportieren alle Dateien in der Warteschlange. Bei einer neuen Tonkodierung entfallen objektbasierte Informationen wie Dolby Atmos. Bestimmte Dolby-Vision-Profile, Untertitelformate und geschützte Inhalte lassen sich nicht umwandeln.

[Firecore erklärt die Dolby- und DTS-Einschränkung](https://community.firecore.com/t/infuse-free-version-bluray-mkv-mp4-capability/59034). Hinweise zu unterstützten Funktionen stehen in der [Infuse-Übersicht](https://firecore.com/infuse).

## HandBrake

Importiere [CodecFit-HandBrake.json](presets/CodecFit-HandBrake.json) über **Voreinstellungen → Importieren**. Wähle anschließend **CodecFit - Infuse Free MKV 1080p60**. Das Profil erstellt MKV mit H.264, RF 19 und SDR BT.709. AAC, MP3 und FLAC werden nach Möglichkeit kopiert, andere Tonspuren in AAC mit bis zu 5.1 Kanälen umgewandelt.

[HandBrake kodiert die Videospur immer neu](https://handbrake.fr/docs/en/latest/introduction/about.html). Verwende für die reine Tonumwandlung das automatische Profil der Windows-App.

## Selbst bauen

Im Projektordner unter Windows mit 64-Bit-.NET-Framework und PowerShell ausführen.

```powershell
.\build.ps1
.\build.ps1 -Test
```

Das Skript [build.ps1](build.ps1) bindet die Filmillustration `src/Cinema.jpg` in `build\CodecFit.exe` ein. Die zweite Befehlszeile erstellt die App erneut und führt zusätzlich die Tests aus. Sie benötigen FFmpeg und FFprobe im Suchpfad. Die Tests erzeugen kurze Videos in `work`, vergleichen die Prüfsummen kopierter Spuren, prüfen die Profilwahl und testen den Abbruch eines Exports.

## Hilfe und Projekt

In der Seitenleiste findest du unter **Hilfe** die Bedienhinweise und den erkannten FFmpeg-Pfad. **Über CodecFit** zeigt Version und Projektinformationen. Über **[Buy me a coffee](https://paypal.me/andyboehler)** kannst du die Weiterentwicklung freiwillig unterstützen. CodecFit ist ein unabhängiges Projekt von Andreas Böhler.
