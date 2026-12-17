# SpurCheck

SpurCheck prüft lokale Videos für **Infuse Free auf dem Apple TV**. Unter Windows zeigt die App vor dem Export, was sich an jeder Spur ändern würde. Bei einem 4K-Film mit deutschem Dolby-Ton und englischem AAC-Ton kann sie zum Beispiel nur die deutsche Spur in AAC umwandeln. Das Bild und der englische Ton bleiben unverändert.

[Windows-App herunterladen](https://github.com/andreasboehlerstudio/SpurCheck/releases/latest/download/SpurCheck.exe) · [HandBrake-Vorlage](https://github.com/andreasboehlerstudio/SpurCheck/releases/latest/download/SpurCheck-HandBrake.json) · [Abspieltest](samples/Abspieltest.mp4) · [Anleitung](docs/Anleitung.txt)

![Vier Beispielvideos mit unterschiedlichen Prüfergebnissen](docs/SpurCheck.png)

## Ein Video prüfen

1. Starte die App unter Windows mit .NET Framework 4.8 und [FFmpeg samt FFprobe](https://ffmpeg.org/download.html). Getestet mit FFmpeg 8.1.1 Full Build. Die EXE ist nicht digital signiert.
2. Wähle **Auto · Apple TV 4K** oder **Auto · Apple TV HD**. Ziehe eine oder mehrere Dateien ins Fenster.
3. Öffne das Prüfergebnis per Doppelklick. Bei einer unsicheren Einschätzung kannst du mit **30 s testen** einen kurzen Ausschnitt erstellen und direkt in Infuse abspielen.
4. **Anpassen** verarbeitet die Dateien, für die die Automatik Änderungen empfiehlt. Standardmäßig liegt die neue Datei im Unterordner `Infuse` neben dem Original. Du kannst auch einen eigenen Zielordner wählen.

Die Automatik überspringt Dateien ohne erkannten Änderungsbedarf. Originale bleiben erhalten. Die Prüfung wertet Metadaten aus und kommuniziert nicht mit deinem Apple TV. Gerät, Infuse-Version und die verwendete Quelle können das Ergebnis beeinflussen.

## Was die Profile tun

| Profil | Bild | Ton |
|---|---|---|
| Auto · Apple TV 4K | Kopiert die Bildspur. Bei geeignetem Dolby-Vision-Profil 8 wird nur die kompatible Basisspur übernommen. | Konvertiert Dolby und DTS in AAC. Mono, Stereo, 5.1 und 7.1 behalten ihre Kanalzahl. |
| Auto · Apple TV HD | Passt bei Bedarf Auflösung, Bildrate und HDR an die HD-Ausgabe an. | Wie bei Auto · Apple TV 4K. |
| MKV · Stereo | Übernimmt das Originalbild und gibt alle Dateien als MKV aus. | AAC-Stereo |
| MP4 · Full HD | Gibt alle Dateien in H.264 bis 1080p60 in SDR aus. Kopiert geeignete H.264-Spuren. | AAC-Stereo |

Die manuellen Profile dienen als Ausweichmöglichkeit. Bei einer neuen Tonkodierung entfallen objektbasierte Informationen wie Dolby Atmos. Nicht alle Dolby-Vision-Profile, Untertitelformate oder geschützten Inhalte lassen sich umwandeln.

[Firecore erklärt die Dolby- und DTS-Einschränkung](https://community.firecore.com/t/infuse-free-version-bluray-mkv-mp4-capability/59034). Hinweise zu unterstützten Funktionen stehen in der [Infuse-Übersicht](https://firecore.com/infuse).

## HandBrake

Über das Menü **Voreinstellungen → Importieren** die Datei [SpurCheck-HandBrake.json](presets/SpurCheck-HandBrake.json) öffnen. Das Profil **SpurCheck - Infuse Free MKV 1080p60** erstellt MKV mit H.264, RF 19 und SDR BT.709. AAC, MP3 und FLAC werden nach Möglichkeit kopiert, andere Tonspuren in AAC mit bis zu 5.1 Kanälen umgewandelt.

[HandBrake kodiert die Videospur immer neu](https://handbrake.fr/docs/en/latest/introduction/about.html). Verwende für die reine Tonumwandlung das automatische Profil der Windows-App.

## Selbst bauen

Im Projektordner unter Windows mit 64-Bit-.NET-Framework und PowerShell ausführen.

```powershell
.\build.ps1
.\build.ps1 -Test
```

Die App liegt anschließend in `build\SpurCheck.exe`. Die Tests benötigen FFmpeg und FFprobe im Suchpfad. Sie erzeugen kurze, synthetische Videos in `work`, vergleichen die Prüfsummen kopierter Spuren, prüfen die Profilwahl und testen den Abbruch eines Exports. Der Ordner `work` ist für temporäre Dateien reserviert.

Die Schaltfläche **Über** zeigt die Projektinformationen. Über **[Buy me a coffee](https://paypal.me/andyboehler)** kannst du die Weiterentwicklung freiwillig unterstützen. SpurCheck ist ein unabhängiges Projekt.
