using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using SpurCheck;

internal static class VerifyAuto
{
    static readonly string root = Path.GetFullPath(Path.Combine("work", "auto-tests", Guid.NewGuid().ToString("N")));
    static readonly string tools = Converter.FindTools();
    static readonly Converter engine = new Converter(tools, CancellationToken.None);
    static int checks, failures, cases;

    static void Check(bool success, string message)
    {
        checks++;
        if (!success) throw new InvalidDataException(message);
    }

    static string FileDigest(string path)
    {
        using (var input = File.OpenRead(path))
        using (var hash = SHA256.Create())
            return Convert.ToBase64String(hash.ComputeHash(input));
    }

    // Hash encoded packet payloads directly. A visual match after re-encoding would not be sufficient.
    static string[] StreamDigests(string path)
    {
        var args = "-nostdin -loglevel error -i \"" + Path.GetFullPath(path) +
            "\" -map 0:v:0 -map 0:a -map 0:s? -c copy -f streamhash -hash sha256 -";
        var start = new ProcessStartInfo(Path.Combine(tools, "ffmpeg.exe"),args) {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        using (var proc = Process.Start(start))
        {
            var err = proc.StandardError.ReadToEndAsync();
            var rows = proc.StandardOutput.ReadToEnd().Split(new[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries);
            proc.WaitForExit();
            Check(proc.ExitCode == 0, "Streamhash fehlgeschlagen: " + err.Result);
            Check(rows.Length >= 2 && rows.All(r => r.Contains("SHA256=") && r.Split('=').Last().Length == 64), "Fehlende Prüfsumme");
            return rows;
        }
    }

    static void Test(string rel, Profile profile, bool skip, bool changeVideo)
    {
        cases++;
        var source = Path.GetFullPath(Path.Combine("work",rel));
        var dest = Path.Combine(root, cases.ToString("00"));
        Console.WriteLine("[{0}] {1} {2}",cases,profile,rel);
        try
        {
            string original = FileDigest(source);
            var plan = engine.Assess(source,profile);
            Console.WriteLine("  " + plan.Summary);
            Check(!String.IsNullOrWhiteSpace(plan.Summary) && !String.IsNullOrWhiteSpace(plan.Explanation), "Prüfergebnis fehlt");
            Check(plan.Skip == skip, "Unerwarteter Plan: " + plan.Explanation);
            Check(!Directory.Exists(dest), "Prüfung erzeugte Zielordner");
            var result = engine.Export(source,dest,profile,false,(s,n) => {});
            Check(result.Skipped == skip, "Export widerspricht Planung");
            Check(FileDigest(source) == original, "Quelldatei verändert");
            if (skip)
            {
                Check(result.FileName == null && !Directory.Exists(dest), "Überflüssige Ausgabe beim Überspringen");
                Console.WriteLine("  OK unverändert, kein Zielordner");
                return;
            }

            var output = result.FileName;
            Check(File.Exists(output), "Ergebnis fehlt");
            Check(String.Equals(Path.GetDirectoryName(Path.GetFullPath(output)), dest, StringComparison.OrdinalIgnoreCase), "Falsches Ziel");
            Check(Directory.GetFiles(dest).Length == 1, "Zusätzliche Datei nach der Umwandlung");
            Check(String.Equals(Path.GetExtension(source),Path.GetExtension(output),StringComparison.OrdinalIgnoreCase), "Unnötiger Containerwechsel");
            var a = engine.Inspect(source);
            var b = engine.Inspect(output);
            var va = a.Picture();
            var vb = b.Picture();
            var ha = StreamDigests(source);
            var hb = StreamDigests(output);
            Check(ha.Length == hb.Length, "Unterschiedliche Anzahl von Spuren");
            if (changeVideo)
            {
                Check(vb.width == 1920 && vb.height == 1080 && !vb.Hdr() && ha[0] != hb[0], "Erwartet wurde Full HD SDR");
            }
            else
            {
                Check(ha[0] == hb[0], "Komprimierte Bilddaten nicht identisch");
                Check(va.width == vb.width && va.height == vb.height && va.codec_name == vb.codec_name &&
                    va.pix_fmt == vb.pix_fmt && va.color_transfer == vb.color_transfer &&
                    va.color_primaries == vb.color_primaries && va.color_space == vb.color_space, "Bildformat oder Farbkennzeichnung verändert");
            }
            var audioA = a.streams.Where(t=>t.codec_type == "audio").ToArray();
            var audioB = b.streams.Where(t=>t.codec_type == "audio").ToArray();
            Check(audioA.Length == audioB.Length, "Unterschiedliche Anzahl von Tonspuren");
            for (int i=0; i<audioA.Length; i++)
            {
                string codec = audioA[i].codec_name;
                bool change = codec == "ac3" || codec == "eac3" || codec == "dts";
                string label = "Tonspur " + (i+1) + " (" + codec + ") ";
                Check(audioB[i].channels == audioA[i].channels, label + "Kanalzahl verändert");
                Check(audioB[i].codec_name == (change ? "aac" : codec), label + "unerwarteter Codec");
                Check((ha[i+1] != hb[i+1]) == change, label + "unerwartete Änderung der komprimierten Daten");
            }
            Check(a.streams.Where(t=>t.codec_type=="subtitle").Select(t=>t.codec_name)
                .SequenceEqual(b.streams.Where(t=>t.codec_type=="subtitle").Select(t=>t.codec_name)), "Untertitelspuren verändert");
            Check(ha.Skip(1+audioA.Length).SequenceEqual(hb.Skip(1+audioB.Length)), "Untertitelinhalt verändert");
            Check(engine.Assess(output,profile).Skip, "Neue Datei löst weitere Konvertierung aus");
            Console.WriteLine("  OK Bild {0}, {1} Tonspuren, erneuter Check überspringt Ausgabe",changeVideo ? "auf HD skaliert" : "bitgleich",audioB.Length);
        }
        catch (Exception ex)
        {
            failures++;
            Console.WriteLine("  FEHLER: " + ex.Message);
        }
    }

    static int Main()
    {
        Console.WriteLine("Testziel: " + root);
        foreach (string rel in new[] {"fixtures/Kompatibel.mp4", "smartfixtures/AVC-Mono.mp4", "smartfixtures/AVC-AAC-SRT.mkv",
            "smartfixtures/AVC-MP3.mkv", "smartfixtures/HEVC-AAC51.mkv"})
            Test(rel,Profile.Auto,true,false);
        foreach (string rel in new[] {"fixtures/Bär & Löwe [DE].mkv","fixtures/HEVC PQ.mkv",
            "smartfixtures/AVC-DTS-AC3-FLAC.mkv","smartfixtures/AVC-EAC3-UT.mp4","smartfixtures/UHD-HDR10-AC3-AAC.mkv"})
            Test(rel,Profile.Auto,false,false);
        Test("smartfixtures/UHD-HDR10-AC3-AAC.mkv",Profile.AutoHD,false,true);
        Console.WriteLine("{0} Fälle, {1} Prüfungen, {2} Fehler", cases,checks,failures);
        return failures == 0 ? 0 : 1;
    }
}
