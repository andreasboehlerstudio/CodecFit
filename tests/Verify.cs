using System;
using System.IO;
using System.Threading;
using System.Linq;
using System.Security.Cryptography;
using SpurCheck;

class Verify {
    static int checks;
    static void Check(bool ok,string name) {
        if(!ok) throw new Exception(name);
        Console.WriteLine("OK "+name); checks++;
    }
    static string Hash(string file) {
        using(var sha=SHA256.Create())
        using(var f=File.OpenRead(file)) return Convert.ToBase64String(sha.ComputeHash(f));
    }
    static void Main() {
        string dest="work/verified";
        string tools=Converter.FindTools();
        Console.WriteLine(typeof(Converter).Assembly.Location);
        var conv=new Converter(tools,CancellationToken.None);
        var quiet=new Action<string,int>((s,i)=>{});
        string orig="work/fixtures/Bär & Löwe [DE].mkv";
        string sourceHash=Hash(orig);
        var first=conv.Export(orig,dest,Profile.Compatible,false,quiet);
        var hash=Hash(first.FileName);
        var second=conv.Export(orig,dest,Profile.Compatible,false,quiet);
        Check(first.FileName!=second.FileName && hash==Hash(first.FileName) && sourceHash==Hash(orig),"Original und vorhandene Ausgaben unverändert");
        var m=conv.Inspect(first.FileName);
        Check(m.streams.Count(t=>t.codec_name=="aac")==2 && m.streams.Count(t=>t.codec_name=="mov_text")==1,"2 AAC-Spuren und Textuntertitel");
        var v=conv.Inspect(conv.Export("work/edge/Big.mp4",dest,Profile.Compatible,false,quiet).FileName).Picture();
        Check(v.width==1920 && v.height==1080 && v.codec_name=="h264","4K zu Full HD");
        v=conv.Inspect(conv.Export("work/edge/Fast.mp4",dest,Profile.Compatible,false,quiet).FileName).Picture();
        Check(Track.Rate(v.avg_frame_rate)<=60,"Maximal 60 Bilder pro Sekunde");
        v=conv.Inspect(conv.Export("work/fixtures/HEVC PQ.mkv",dest,Profile.Keep,false,quiet).FileName).Picture();
        Check(v.codec_name=="hevc" && v.Hdr(),"HDR erhalten (MKV)");
        v=conv.Inspect(conv.Export("work/edge/more/PQunmarked.mkv",dest,Profile.Compatible,false,quiet).FileName).Picture();
        Check(v.color_transfer=="bt709","HDR mit unvollständigen Farbangaben zu SDR");
        v=conv.Inspect(conv.Export("work/edge/more/X264.avi",dest,Profile.Keep,false,quiet).FileName).Picture();
        Check(v.codec_name=="h264","AVI zu MKV");
        string dts="work/long-DTS.mkv";
        var progress=0;
        var cut=conv.Export(dts,dest,Profile.Auto,true,(s,p)=>{if(p>1&&p<99) progress++;});
        m=conv.Inspect(cut.FileName);
        Console.WriteLine("Länge: "+m.Seconds()+" Sekunden");
        Check(Math.Abs(m.Seconds()-30)<0.3 && m.streams.Any(t=>t.codec_name=="aac" && t.channels==6),"30-s-Probe mit DTS zu AAC 5.1");
        Check(progress>0,"Fortschritt erkannt");
        using(var cts=new CancellationTokenSource()) {
            bool stopped=false;
            try{
                new Converter(tools,cts.Token).Export(dts,dest,Profile.Auto,false,(s,pc)=>{ if(pc==1)cts.CancelAfter(10); });
            } catch(OperationCanceledException) { stopped=true; }
            Check(stopped && !Directory.EnumerateFiles(dest,"*.part").Any(),"Abbruch ohne Teilkopie");
        }
        Console.WriteLine(checks+" Prüfungen bestanden.");
    }
}
