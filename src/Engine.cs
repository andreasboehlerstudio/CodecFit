using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace CodecFit
{
    // FFprobe liefert die Feldnamen in dieser Schreibweise.
    public class SideInfo
    {
        public string side_data_type { get; set; }
        public int dv_profile { get; set; }
        public int dv_bl_signal_compatibility_id { get; set; }
    }

    public class Flags
    {
        public int attached_pic { get; set; }
        public int @default { get; set; }
    }

    public class TrackTags
    {
        public string language { get; set; }
        public string title { get; set; }
        public string handler_name { get; set; }
        public string BPS { get; set; }
    }

    public class Track
    {
        public int index { get; set; }
        public string codec_name { get; set; }
        public string codec_type { get; set; }
        public string profile { get; set; }
        public int level { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        public string pix_fmt { get; set; }
        public string bits_per_raw_sample { get; set; }
        public string field_order { get; set; }
        public string color_transfer { get; set; }
        public string color_space { get; set; }
        public string color_primaries { get; set; }
        public string avg_frame_rate { get; set; }
        public string r_frame_rate { get; set; }
        public int channels { get; set; }
        public string channel_layout { get; set; }
        public string sample_rate { get; set; }
        public string bit_rate { get; set; }
        public Flags disposition { get; set; }
        public TrackTags tags { get; set; }
        public SideInfo[] side_data_list { get; set; }

        public bool Hdr()
        {
            return color_transfer == "smpte2084" || color_transfer == "arib-std-b67";
        }

        public static double Rate(string s)
        {
            var p = (s ?? "").Split('/');
            double a, b;
            if (p.Length == 2 && double.TryParse(p[0], out a) && double.TryParse(p[1], out b) && b > 0) return a / b;
            return 0;
        }

        public bool Interlaced()
        {
            return new[] { "tt", "bb", "tb", "bt" }.Contains(field_order);
        }

        public bool SuitableVideo()
        {
            double fps = Rate(avg_frame_rate);
            return codec_name == "h264" && pix_fmt == "yuv420p" && !Hdr() && !Interlaced()
                && width > 0 && width <= 1920 && height > 0 && height <= 1080
                && fps > 0 && fps <= 60.001 && Rate(r_frame_rate) <= 60.001
                && level > 0 && level <= 42 &&
                ((profile == "Main" || profile == "High") ||
                 (level <= 30 && (profile == "Baseline" || profile == "Constrained Baseline")));
        }

        public bool SuitableAudio()
        {
            int br;
            return codec_name == "aac" && profile == "LC" && channels == 2
                && (sample_rate == "48000" || sample_rate == "44100")
                && (!int.TryParse(bit_rate, out br) || br <= 320000);
        }
    }

    public class FormatTags { public string major_brand { get; set; } }
    public class FormatInfo
    {
        public string duration { get; set; }
        public string format_name { get; set; }
        public FormatTags tags { get; set; }
    }
    public class Media
    {
        public Track[] streams { get; set; }
        public FormatInfo format { get; set; }
        public Track Picture()
        {
            var v = (streams ?? new Track[0]).FirstOrDefault(t => t.codec_type == "video"
                && (t.disposition == null || t.disposition.attached_pic == 0) && t.width > 0 && t.height > 0);
            if (v == null) throw new InvalidDataException("Keine lesbare Videospur gefunden.");
            return v;
        }
        public double Seconds()
        {
            double d;
            return format != null && double.TryParse(format.duration, NumberStyles.Float,
                CultureInfo.InvariantCulture, out d) && d > 0 ? d : 0;
        }
    }

    public class Result
    {
        public string FileName;
        public string Details;
        public bool Skipped;
    }

    public enum Profile { Auto, AutoHD, Keep, Compatible }

    public class AudioInfo
    {
        public string Language, Codec, Layout, Title, Extras, ActionText;
        public bool Copy;
    }

    // Diese Bezeichnungen beschreiben die Quelle, unabhängig vom gewählten Zielprofil.
    internal static class SourceLabels
    {
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

        internal static string Container(FormatInfo format, string file)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            string brand = format == null || format.tags == null ? "" : (format.tags.major_brand ?? "").Trim().ToLowerInvariant();
            string name = format == null ? "" : (format.format_name ?? "").Split(',')[0];
            switch (name) {
                case "matroska": return ext == ".webm" ? "WebM" : "MKV";
                case "webm": return "WebM";
                case "mov": case "mp4":
                    if (brand == "qt" || (brand == "" && ext == ".mov")) return "MOV";
                    if (brand.StartsWith("3gp") || ext == ".3gp") return "3GP";
                    if (brand.StartsWith("3g2") || ext == ".3g2") return "3G2";
                    return ext == ".m4v" ? "M4V" : "MP4";
                case "mpegts": return ext == ".m2ts" ? "M2TS" : "MPEG-TS";
                case "mpeg": return "MPEG-PS";
                case "asf": return ext == ".wmv" ? "WMV" : "ASF";
                case "": return "Unbekannt";
                default: return name.ToUpperInvariant();
            }
        }

        internal static string Codec(Track t)
        {
            string profile = (t.profile ?? "").Trim();
            if (profile == "unknown") profile = "";
            string codec = (t.codec_name ?? "").ToUpperInvariant();
            switch (t.codec_name) {
                case "h264": codec = "H.264"; break;
                case "mpeg4": codec = "MPEG-4"; break;
                case "mpeg2video": codec = "MPEG-2"; break;
                case "mpeg1video": codec = "MPEG-1"; break;
                case "prores": codec = "ProRes"; break;
                case "aac": case "aac_latm":
                    if (profile == "") return "AAC";
                    return profile.Contains("AAC") ? profile : "AAC-" + profile;
                case "ac3": return "AC-3";
                case "eac3": return "E-AC-3";
                case "ac4": return "AC-4";
                case "dts": case "dca": return profile.StartsWith("DTS") ? profile : "DTS";
                case "truehd": return "TrueHD";
                case "opus": return "Opus";
                case "vorbis": return "Vorbis";
            }
            if (codec == "") return "Unbekannt";
            return t.codec_type == "video" && profile != "" ? codec + " · " + profile : codec.Replace('_', ' ');
        }

        internal static string VideoFormat(Track v, double fps, SideInfo dv)
        {
            var items = new List<string> { v.width + " × " + v.height };
            if (fps > 0) items.Add(fps.ToString("0.###", German) + " fps");
            if (dv != null) items.Add("Dolby Vision " + dv.dv_profile);
            else if (v.color_transfer == "arib-std-b67") items.Add("HLG");
            else if (v.color_transfer == "smpte2084") {
                bool mastering = (v.side_data_list ?? new SideInfo[0]).Any(s => s.side_data_type == "Mastering display metadata");
                items.Add(mastering && v.color_primaries == "bt2020" && v.pix_fmt == "yuv420p10le" ? "HDR10" : "HDR (PQ)");
            }
            else if (new[] { "bt709", "smpte170m", "smpte240m", "bt470bg", "bt470m", "iec61966-2-1",
                             "bt2020-10", "bt2020-12" }.Contains(v.color_transfer)) items.Add("SDR");
            return String.Join(" · ", items);
        }

        internal static string VideoDetails(Track v, double seconds)
        {
            var items = new List<string>();
            string pixels = v.pix_fmt ?? "";
            var planar = Regex.Match(pixels, @"^yuva?j?(4[124][0124])p(?:(\d+)(?:le|be))?$");
            int depth;
            if (!int.TryParse(v.bits_per_raw_sample, out depth) && planar.Success)
                depth = planar.Groups[2].Success ? int.Parse(planar.Groups[2].Value) : 8;
            if (depth > 0) items.Add(depth + " Bit");
            if (planar.Success) items.Add(String.Join(":", planar.Groups[1].Value.ToCharArray()));
            else if (pixels != "") items.Add(pixels);
            if (v.level > 0 && (v.codec_name == "hevc" || v.codec_name == "h264")) {
                double level = v.level / (v.codec_name == "hevc" ? 30.0 : 10.0);
                items.Add("Level " + level.ToString("0.0", CultureInfo.InvariantCulture));
            }
            if (v.Interlaced()) items.Add("Zeilensprung");
            if (v.color_primaries == "bt2020") items.Add("BT.2020");
            if (v.color_primaries == "bt709") items.Add("BT.709");
            if (seconds > 0 && seconds < TimeSpan.MaxValue.TotalSeconds - 1) {
                var duration = TimeSpan.FromSeconds(Math.Round(seconds));
                items.Add(((int)duration.TotalHours).ToString("00") + duration.ToString(@"\:mm\:ss"));
            }
            return String.Join(" · ", items);
        }

        static string Language(string language)
        {
            string code = (language ?? "").Trim().ToLowerInvariant();
            switch (code.Split('-', '_')[0]) {
                case "": case "und": return "Unbekannt";
                case "de": case "deu": case "ger": return "Deutsch";
                case "en": case "eng": return "Englisch";
                case "fr": case "fra": case "fre": return "Französisch";
                case "es": case "spa": return "Spanisch";
                case "it": case "ita": return "Italienisch";
                case "pt": case "por": return "Portugiesisch";
                case "nl": case "nld": case "dut": return "Niederländisch";
                case "pl": case "pol": return "Polnisch";
                case "tr": case "tur": return "Türkisch";
                case "ru": case "rus": return "Russisch";
                case "zh": case "zho": case "chi": return "Chinesisch";
                case "ja": case "jpn": return "Japanisch";
                case "ko": case "kor": return "Koreanisch";
                default: return code.ToUpperInvariant();
            }
        }

        static string Layout(Track t)
        {
            string layout = t.channel_layout ?? "";
            if (layout == "mono" || t.channels == 1) return "Mono";
            if (layout == "stereo" || t.channels == 2) return "Stereo";
            if (layout == "5.1(side)") return "5.1";
            if (layout != "" && layout != "unknown") return layout;
            return t.channels > 0 ? t.channels + " Kanäle" : "Unbekannt";
        }

        internal static AudioInfo Audio(Track t, bool copy, string target)
        {
            var tags = t.tags ?? new TrackTags();
            string title = tags.title;
            if (String.IsNullOrWhiteSpace(title) && tags.handler_name != "SoundHandler")
                title = tags.handler_name;
            var extras = new List<string>();
            int hz;
            long bps;
            if (int.TryParse(t.sample_rate, out hz) && hz > 0)
                extras.Add((hz / 1000.0).ToString("0.###", German) + " kHz");
            if (long.TryParse(t.bit_rate ?? tags.BPS, out bps) && bps > 0)
                extras.Add((bps / 1000.0).ToString("0", German) + " kbit/s");
            if (t.disposition != null && t.disposition.@default == 1) extras.Add("Standard");
            return new AudioInfo {
                Language = Language(tags.language), Codec = Codec(t), Layout = Layout(t),
                Title = (title ?? "").Trim().Replace('\r', ' ').Replace('\n', ' '),
                Extras = String.Join(" · ", extras), Copy = copy,
                ActionText = copy ? "Unverändert" : "→ AAC " + target
            };
        }
    }

    // Daten für die Vorschau und den Export werden mit denselben Regeln erzeugt.
    public class Plan
    {
        public bool Skip, Uncertain, CopyVideo, Matroska, StripVision;
        public bool[] CopyAudio;
        public int[] Channels;
        public string Summary, Explanation;
        public string ContainerLabel, VideoLabel, VideoFormat, VideoDetails;
        public AudioInfo[] AudioInfo;
        internal Track Picture;
        internal Track[] Audio, Subtitles;
        internal int SubtitleCount;
        internal bool IsMatroskaInput;
        internal double Duration;

        static string Name(Track t)
        {
            return (t.codec_name ?? "unbekannt").ToUpperInvariant();
        }

        static string Label(int ch)
        {
            return ch==6 ? "5.1" : ch==8 ? "7.1" : ch==2 ? "Stereo" : ch==1 ? "Mono" : ch+" Kanäle";
        }

        static bool PaidAudio(Track t)
        {
            return new[] {"ac3","eac3","truehd","dts","dca","mlp","ac4","dolby_e"}.Contains(t.codec_name);
        }

        internal static Plan Create(Media m, Profile profile, string file)
        {
            var p = new Plan();
            bool auto = profile==Profile.Auto || profile==Profile.AutoHD;
            var v = p.Picture = m.Picture();
            var a = p.Audio = m.streams.Where(t=>t.codec_type=="audio").ToArray();
            var sub = m.streams.Where(t=>t.codec_type=="subtitle").ToArray();
            var dv = (v.side_data_list ?? new SideInfo[0]).FirstOrDefault(s=>s.dv_profile>0);
            p.Duration=m.Seconds();
            p.SubtitleCount=sub.Length;
            var messages = new List<string>();
            string format = (m.format==null ? "" : m.format.format_name) ?? "";
            bool mp4 = format.Split(',').Contains("mp4") && new[]{".mp4",".m4v",".mov"}.Contains(Path.GetExtension(file).ToLowerInvariant());
            p.IsMatroskaInput = format.Split(',').Contains("matroska");
            double fps=Track.Rate(v.avg_frame_rate);
            if(fps<=0) fps=Track.Rate(v.r_frame_rate);
            p.ContainerLabel=SourceLabels.Container(m.format,file);
            p.VideoLabel=SourceLabels.Codec(v);
            p.VideoFormat=SourceLabels.VideoFormat(v,fps,dv);
            p.VideoDetails=SourceLabels.VideoDetails(v,p.Duration);
            bool tooLarge = v.width>1920 || v.height>1080;
            bool hdLimit = tooLarge || v.Hdr() || fps>60.01 || (v.codec_name=="hevc" && fps>30.01);
            p.CopyVideo = auto ? !(profile==Profile.AutoHD && hdLimit)
                               : profile==Profile.Keep || v.SuitableVideo();
            if(dv!=null) {
                if(dv.dv_profile==5 || dv.dv_bl_signal_compatibility_id==0)
                    throw new InvalidDataException("Dolby Vision ohne kompatible Basisspur. Für korrekte Farben wird eine SDR- oder HDR10-Fassung benötigt.");
                if(p.CopyVideo) {
                    if(dv.dv_profile!=8 || v.codec_name!="hevc" || !new[]{1,2,4}.Contains(dv.dv_bl_signal_compatibility_id))
                        throw new InvalidDataException("Dolby Vision mit unklarer Basisspur. Bitte die Wiedergabe prüfen oder „MP4 · Full HD“ wählen.");
                    p.StripVision=true;
                }
            }
            string picture = Name(v)+" · "+v.width+" × "+v.height+(v.Hdr()?" · HDR":"")+(dv!=null?" · Dolby Vision":"");
            string reason = profile==Profile.AutoHD ? "Grenze des Apple TV HD" : "MP4-Profil";
            messages.Add("Bild   "+picture+"\n"+(p.StripVision ? "Basisspur kopieren und Dolby-Vision-Daten entfernen." :
                p.CopyVideo ? "Bild unverändert lassen." : "H.264 bis Full HD ("+reason+")."));
            if(auto && p.CopyVideo) {
                bool known = v.codec_name=="h264" || v.codec_name=="hevc" || v.codec_name=="mpeg4" ||
                    v.codec_name=="mpeg2video" || v.codec_name=="mpeg1video";
                bool commonPixels = new[]{"yuv420p","yuvj420p","yuv420p10le"}.Contains(v.pix_fmt);
                if(!known || !commonPixels || fps>60.01 || v.width>3840 || v.height>2160 ||
                    (v.codec_name=="h264" && (tooLarge || v.pix_fmt=="yuv420p10le")) ||
                    (v.codec_name=="hevc" && v.profile!="Main" && v.profile!="Main 10") || v.Interlaced()) {
                    p.Uncertain=true;
                    messages.Add("Die Wiedergabe dieses Bildformats hängt vom Gerät ab. Bitte am Apple TV testen.");
                } else if(hdLimit && profile==Profile.Auto) {
                    messages.Add("Für Apple TV 4K ausgelegt. Bei einem Apple TV HD das HD-Profil wählen.");
                }
            }
            p.CopyAudio=new bool[a.Length]; p.Channels=new int[a.Length];
            p.AudioInfo=new AudioInfo[a.Length];
            for(int i=0;i<a.Length;i++) {
                var t=a[i];
                bool paid=PaidAudio(t);
                p.CopyAudio[i]=auto ? !paid : t.SuitableAudio();
                p.Channels[i]=p.CopyAudio[i] || (auto && new[]{1,2,6,8}.Contains(t.channels)) ? t.channels : 2;
                p.AudioInfo[i]=SourceLabels.Audio(t,p.CopyAudio[i],Label(p.Channels[i]));
                bool unsure=auto && !paid && !(new[]{"aac","mp3","flac","mp2","alac","vorbis"}.Contains(t.codec_name)
                    || (t.codec_name??"").StartsWith("pcm_")) || (auto && !paid && (t.channels<1 || t.channels>8));
                p.Uncertain |= unsure;
                string lang = t.tags==null ? null : t.tags.language;
                string track = "Ton "+(i+1)+(String.IsNullOrEmpty(lang) || lang=="und" ? "" : " ("+lang+")");
                messages.Add(track+"   "+Name(t)+" "+Label(t.channels)+"   →   "+
                    (p.CopyAudio[i] ? (unsure?"unverändert, bitte testen":"unverändert") : "AAC "+Label(p.Channels[i])+(paid?" (Pro-Ton)":"")));
            }
            if(a.Length==0) messages.Add("Keine Tonspur vorhanden.");
            int audioChanges=p.CopyAudio.Count(c=>!c);
            bool mp4Fits = (p.CopyVideo ? new[]{"h264","hevc","mpeg4","av1"}.Contains(v.codec_name) : true)
                && a.Where((t,i)=>p.CopyAudio[i]).All(t=>new[]{"aac","mp3","alac"}.Contains(t.codec_name))
                && sub.All(t=>t.codec_name=="mov_text");
            p.Matroska=auto ? !(mp4 && mp4Fits) : profile==Profile.Keep;
            p.Skip = auto && p.CopyVideo && !p.StripVision && audioChanges==0;
            var text = new[] {"subrip","ass","ssa","mov_text","webvtt","text","microdvd","sami"};
            var mkv = new[] {"hdmv_pgs_subtitle","dvd_subtitle","dvb_subtitle","subrip","ass","ssa","webvtt"};
            p.Subtitles = sub.Where(t=>text.Contains(t.codec_name) || (p.Matroska && (p.IsMatroskaInput || mkv.Contains(t.codec_name)))).ToArray();
            if(!mp4 && !p.IsMatroskaInput && !new[]{"avi","mpeg","mpegts","asf","flv","ogg","mov","mxf"}.Any(k=>format.Split(',').Contains(k)))
                p.Uncertain=auto;
            if(sub.Length>0) messages.Add("Untertitel   "+(p.Skip ? sub.Length+" im Original" :
                p.Subtitles.Length+" von "+sub.Length+" übernommen"+(p.Subtitles.Length<sub.Length?" · nicht alle übertragbar":"")));
            if(p.Skip) p.Summary=p.Uncertain ? "Am Apple TV testen · keine Änderung" : "Passt voraussichtlich · keine Änderung";
            else {
                string sound = audioChanges==0 ? "" : audioChanges+" von "+a.Length+" Tonspuren → AAC";
                if(a.Length==1 && audioChanges==1) sound=Name(a[0])+" → AAC "+Label(p.Channels[0]);
                string video = !p.CopyVideo ? "Bild → H.264" : p.StripVision ? "Basisspur behalten" :
                    audioChanges==0 ? "Bild und Ton kopieren" : "Bild bleibt";
                p.Summary=video+(sound.Length==0 ? "" : " · "+sound)+(p.Uncertain?" · testen":"");
            }
            messages.Add(p.Skip ? "Kein Export nötig. Das Original bleibt am bisherigen Ort." :
                "Ausgabe   "+(p.Matroska?"MKV":"MP4")+" · Die Originaldatei bleibt erhalten.");
            p.Explanation=String.Join("\n\n",messages);
            return p;
        }
    }

    public class Converter
    {
        private readonly string ffmpeg;
        private readonly string ffprobe;
        private readonly CancellationToken stop;

        public static string FindTools()
        {
            var folders = new List<string>();
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ffmpeg");
            try
            {
                if (Directory.Exists(root))
                    foreach (string d in Directory.GetDirectories(root, "ffmpeg-*").OrderByDescending(x => x))
                        folders.Add(Path.Combine(d, "bin"));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            folders.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'));
            foreach (string raw in folders)
            {
                string path = raw.Trim().Trim('"');
                if (path.Length < 3 || path[1] != ':' || path[2] != '\\') continue;
                try
                {
                    if (File.Exists(Path.Combine(path, "ffmpeg.exe")) && File.Exists(Path.Combine(path, "ffprobe.exe")))
                        return path;
                }
                catch (ArgumentException) { }
            }
            return null;
        }

        public Converter(string tools, CancellationToken token)
        {
            if (String.IsNullOrEmpty(tools)) throw new FileNotFoundException("FFmpeg und FFprobe fehlen.");
            ffmpeg = Path.Combine(tools, "ffmpeg.exe");
            ffprobe = Path.Combine(tools, "ffprobe.exe");
            stop = token;
        }

        // Dateiargumente sind vollständige Windows-Dateinamen. Es wird keine Shell aufgerufen.
        private static string Quote(string s)
        {
            if (s.IndexOf('"') >= 0) throw new ArgumentException("Ungültiges Anführungszeichen im Dateinamen.");
            return "\"" + s + "\"";
        }

        private string Run(string exe, string args, Action<double> time)
        {
            stop.ThrowIfCancellationRequested();
            var output = new StringBuilder();
            var errors = new StringBuilder();
            using (var p = new Process())
            {
                p.StartInfo = new ProcessStartInfo(exe, args) {
                    UseShellExecute = false, CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(exe),
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                };
                p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) {
                    if (e.Data == null) return;
                    if (time == null) { output.AppendLine(e.Data); return; }
                    long us;
                    if (e.Data.StartsWith("out_time_us=") && long.TryParse(e.Data.Substring(12), out us))
                        time(us / 1000000.0);
                };
                p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) {
                    if (e.Data != null && errors.Length < 3500) errors.AppendLine(e.Data);
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                using (stop.Register(delegate {
                    try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { }
                    catch (System.ComponentModel.Win32Exception) { }
                })) { p.WaitForExit(); }
                stop.ThrowIfCancellationRequested();
                if (p.ExitCode != 0)
                    throw new InvalidDataException(errors.Length == 0 ? "Die Datei konnte nicht verarbeitet werden." : errors.ToString().Trim());
            }
            return output.ToString();
        }

        public Media Inspect(string name)
        {
            string json = Run(ffprobe, "-v error -protocol_whitelist file -show_entries " +
                "format=duration,format_name:format_tags=major_brand:stream=index,codec_name,codec_type,width,height,pix_fmt,profile,level,field_order," +
                "color_transfer,color_space,color_primaries,avg_frame_rate,r_frame_rate,channels,channel_layout,sample_rate,bit_rate,bits_per_raw_sample" +
                ":stream_tags=language,title,handler_name,BPS:stream_disposition=attached_pic,default:stream_side_data=side_data_type,dv_profile,dv_bl_signal_compatibility_id" +
                " -of json -i " + Quote(Path.GetFullPath(name)), null);
            return new JavaScriptSerializer().Deserialize<Media>(json);
        }

        private static string Filters(Track v)
        {
            var chain = new List<string>();
            if (v.Interlaced()) chain.Add("bwdif=mode=send_frame:deint=all");
            if (v.Hdr())
            {
                string input = "zscale=transfer=linear:npl=100";
                if (String.IsNullOrEmpty(v.color_primaries)) input += ":primariesin=bt2020:primaries=bt2020";
                if (String.IsNullOrEmpty(v.color_space)) input += ":matrixin=bt2020nc";
                chain.Add(input + ",format=gbrpf32le,zscale=primaries=bt709,tonemap=tonemap=mobius:desat=2," +
                    "zscale=transfer=bt709:matrix=bt709:range=limited:dither=error_diffusion,format=yuv420p");
            }
            chain.Add("scale=w='min(1920,iw)':h='min(1080,ih)':force_original_aspect_ratio=decrease:" +
                "force_divisible_by=2:reset_sar=1:flags=lanczos,format=yuv420p");
            return String.Join(",", chain);
        }

        private static string Publish(string temp, string folder, string stem, string ext)
        {
            for (int i = 1; i < 10000; i++)
            {
                string final = Path.Combine(folder, stem + (i == 1 ? "" : " (" + i + ")") + ext);
                if (File.Exists(final) || Directory.Exists(final)) continue;
                try { File.Move(temp, final); return final; }
                catch (IOException) { if (!File.Exists(final)) throw; }
            }
            throw new IOException("Kein freier Dateiname im Zielordner.");
        }

        public Plan Assess(string source, Profile profile)
        {
            source = Path.GetFullPath(source);
            if (!File.Exists(source)) throw new FileNotFoundException("Quelldatei nicht gefunden.", source);
            return Plan.Create(Inspect(source),profile,source);
        }

        public Result Export(string source, string destination, Profile profile, bool sample, Action<string,int> progress)
        {
            source = Path.GetFullPath(source);
            progress("Datei wird geprüft", 0);
            Plan plan=Assess(source,profile);
            if(plan.Skip && !sample) return new Result { Skipped=true, Details=plan.Summary };
            Track v=plan.Picture;
            var a=plan.Audio;
            var kept=plan.Subtitles;
            bool original=plan.Matroska;
            string dir = String.IsNullOrWhiteSpace(destination) ? Path.Combine(Path.GetDirectoryName(source), "Infuse") : Path.GetFullPath(destination);
            Directory.CreateDirectory(dir);
            string tmp = Path.Combine(dir, ".infuse-" + Guid.NewGuid().ToString("N") + ".part");
            bool copy = plan.CopyVideo;
            double duration = sample && (plan.Duration > 30 || plan.Duration == 0) ? 30 : plan.Duration;
            string state = copy ? (plan.StripVision?"Basisspur wird kopiert":"Bild wird kopiert") :
                (v.Hdr() ? "HDR wird in SDR umgewandelt" : "Bild wird in H.264 umgewandelt");
            int converted=plan.CopyAudio.Count(c=>!c);
            if (converted>0) state += " · "+converted+"× Ton zu AAC";
            var cmd = new StringBuilder("-hide_banner -nostdin -loglevel error -nostats -progress pipe:1 -n -xerror -protocol_whitelist file ");
            if (String.Equals(Path.GetExtension(source), ".avi", StringComparison.OrdinalIgnoreCase)) cmd.Append("-fflags +genpts ");
            cmd.Append("-i ");
            cmd.Append(Quote(source));
            if (sample) cmd.Append(" -t 30");
            cmd.Append(" -map 0:" + v.index);
            foreach (var t in a) cmd.Append(" -map 0:" + t.index);
            foreach (var t in kept) cmd.Append(" -map 0:" + t.index);
            if(original && plan.IsMatroskaInput) cmd.Append(" -map 0:t? -c:t copy");
            cmd.Append(sample ? " -map_chapters -1" : " -map_chapters 0");
            if (copy) {
                cmd.Append(" -c:v copy");
                if(plan.StripVision) cmd.Append(" -bsf:v dovi_rpu=strip=1");
                if(!original && v.codec_name=="hevc") cmd.Append(" -tag:v hvc1");
            }
            else
            {
                cmd.Append(" -vf " + Quote(Filters(v)) +
                    " -c:v libx264 -pix_fmt yuv420p -profile:v high -level:v 4.2 -preset fast -crf 19" +
                    " -maxrate:v 32M -bufsize:v 40M -fpsmax:v 60 -threads:v 8");
                if (v.Hdr()) cmd.Append(" -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv");
            }
            for (int i = 0; i < a.Length; i++)
            {
                string spec = ":a:" + i;
                cmd.Append(" -c" + spec);
                if (plan.CopyAudio[i]) cmd.Append(" copy");
                else {
                    int n=plan.Channels[i];
                    string kbps=n==8 ? "640k" : n==6 ? "512k" : n==1 ? "112k" : "192k";
                    cmd.Append(" aac -profile" + spec + " aac_low -ac" + spec + " "+n+" -ar" + spec + " 48000 -b" + spec + " "+kbps);
                    if(n==6 || n==8) cmd.Append(" -channel_layout"+spec+(n==6 ? " 5.1" : " 7.1"));
                }
            }
            for (int i = 0; i < kept.Length; i++) {
                string codec=kept[i].codec_name;
                bool asText=new[]{"mov_text","text","microdvd","sami"}.Contains(codec);
                string method=original ? (asText?"srt":"copy") : (codec=="mov_text"?"copy":"mov_text");
                cmd.Append(" -c:s:" + i + " " + method);
            }
            cmd.Append(original ? " -f matroska " : " -movflags +faststart -f mp4 ");
            cmd.Append(Quote(tmp));
            progress(state, 1);
            try
            {
                Run(ffmpeg, cmd.ToString(), delegate(double sec) {
                    progress(state, duration > 0 ? (int)Math.Max(1, Math.Min(98, sec * 98 / duration)) : -1);
                });
                progress("Ausgabe wird geprüft", 99);
                Media check = Inspect(tmp);
                Track pic = check.Picture();
                var sound = check.streams.Where(t => t.codec_type == "audio").ToArray();
                if (pic.codec_name != (copy ? v.codec_name : "h264") || sound.Length != a.Length ||
                    (copy && (pic.width!=v.width || pic.height!=v.height || pic.Hdr()!=v.Hdr())) ||
                    (plan.StripVision && (pic.side_data_list??new SideInfo[0]).Any(s=>s.dv_profile>0)) ||
                    (!copy && (pic.width > 1920 || pic.height > 1080 || pic.pix_fmt != "yuv420p" || pic.Hdr())))
                    throw new InvalidDataException("Das Ergebnis entspricht nicht dem gewählten Profil.");
                for(int i=0;i<sound.Length;i++)
                    if(sound[i].channels!=plan.Channels[i] || (plan.CopyAudio[i] ?
                        sound[i].codec_name!=a[i].codec_name : (sound[i].codec_name!="aac" || sound[i].profile!="LC")))
                        throw new InvalidDataException("Tonspur "+(i+1)+" entspricht nicht dem geplanten Format.");
                if(!sample && check.streams.Count(t=>t.codec_type=="subtitle")<kept.Length)
                    throw new InvalidDataException("Untertitel konnten nicht vollständig übertragen werden.");
                if (duration > 5 && check.Seconds() > 0 && check.Seconds() < duration * 0.95 - 1)
                    throw new InvalidDataException("Die Ausgabe ist unerwartet kurz. Prüfe bitte die Quelle.");
                stop.ThrowIfCancellationRequested();
                string name = Publish(tmp, dir, Path.GetFileNameWithoutExtension(source) + (sample ? " - Test" : ""), original ? ".mkv" : ".mp4");
                string details = (copy ? (plan.StripVision?"Basisspur kopiert":"Bild kopiert") : (v.Hdr() ? "H.264 · SDR" : "H.264")) +
                    (a.Length == 0 ? " · ohne Ton" : converted==0 ? " · Ton kopiert" : " · " + converted + "× zu AAC");
                if (plan.SubtitleCount > kept.Length) details += " · " + (plan.SubtitleCount - kept.Length) + " UT ausgelassen";
                return new Result { FileName = name, Details = details };
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }
}
