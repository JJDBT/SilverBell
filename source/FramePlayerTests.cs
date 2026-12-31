using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

class FramePlayerTests {
    static FramePlayer Validated(string root){
        var player=new FramePlayer(root);player.ValidateAll();return player;
    }
    static int checks;
    static void Expect(bool value,string message){
        if(!value)throw new Exception(message);
        checks++;
    }
    static void Block(string path,Color color,int size,bool opaque){
        using(var b=new Bitmap(size,size,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(color);
                if(!opaque)b.SetPixel(0,0,Color.Transparent);
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    static void Shared(string root,string path){
        var json=new JavaScriptSerializer();
        var cases=(Map)json.DeserializeObject(File.ReadAllText("frames.json"));
        foreach(var item in (Map)cases["files"])
            File.WriteAllBytes(Path.Combine(root,item.Key),Convert.FromBase64String((string)item.Value));
        var manifest=(Map)cases["manifest"];
        File.WriteAllText(path,json.Serialize(manifest));
        using(var p=Validated(root)){
            foreach(object[] row in (object[])cases["timeline"]){
                var frame=p.Sample((string)row[0],(int)row[2],(int)row[1]);
                string actual=frame==null?"fallback":frame.GetPixel(1,0).R==255?"a":"b";
                Expect(actual==(string)row[3]&&p.Pose((string)row[0],0)==1,"timeline at "+row[2]+" got "+actual);
            }
        }
        var work=(Map)((Map)manifest["clips"])["work"];
        var list=(object[])work["frames"];
        foreach(var row in (object[])cases["invalidFrames"]){
            list[1]=row;
            File.WriteAllText(path,json.Serialize(manifest));
            using(var p=Validated(root)){
                Expect(p.Sample("work",0,0)==null&&p.Pose("work",0)==1&&p.Sample("done",0,0)!=null,
                    "bad frame must not disable sibling "+json.Serialize(row));
            }
        }
    }
    static void Repeated(string root,string path){
        var json=new JavaScriptSerializer();
        Block(Path.Combine(root,"large.png"),Color.Red,512,false);
        foreach(int count in new[]{192,193}){
            var rows=Enumerable.Repeat(new {file="large.png",ms=1},count).ToArray();
            var clip=new {loop=true,fallback="idle",frames=rows};
            File.WriteAllText(path,json.Serialize(new {version=1,clips=new {idle=clip}}));
            long before=System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
            using(var p=Validated(root)){
                if(count==193){Expect(p.Count==0,"references must still cost 192 MiB max");continue;}
                Console.WriteLine("Private byte delta loading 192 references: "+(System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64-before));
                var first=p.Sample("idle",0,0);
                Expect(first!=null&&ReferenceEquals(first,p.Sample("idle",191,0)),"repeated path decoded multiple times");
                for(int t=0;t<100000;t++)if(!ReferenceEquals(first,p.Sample("idle",t,0)))throw new Exception("sample reallocated");
                p.Dispose();
                Expect(p.Sample("idle",10,0)==null,"disposed player still sampling");
                bool closed=false;
                try{first.GetPixel(1,1);}catch(ArgumentException){closed=true;}
                Expect(closed,"disposed player retained bitmap");
            }
        }
        Console.WriteLine("PASS repeated frame reuse, 100000 samples, 192 MiB boundary and bitmap disposal");
    }
    static void LargePack(string root,string path){
        var clips=new Map();
        string[] names="idle thinking work done entry drag land sleep night happy low stopped medal tap_head tap_horn tap_ear tap_left_cheek tap_right_cheek tap_curl tap_hold".Split(' ');
        for(int i=0;i<names.Length;i++){
            var files=new string[12];
            for(int k=0;k<12;k++){
                files[k]=i+"_"+k+".png";
                Block(Path.Combine(root,files[k]),Color.FromArgb(10+i,k,20),512,false);
            }
            clips.Add(names[i],new {loop=false,fallback="idle",frames=files.Select(f=>new {file=f,ms=42}).ToArray()});
        }
        File.WriteAllText(path,new JavaScriptSerializer().Serialize(new {version=1,clips=clips}));
        using(var p=new FramePlayer(root)){
            Expect(p.Reserved==0,"startup decoded frames");
            Expect(p.Count==20,"240 MiB pack lost clips: "+p.Count);
            Bitmap first=null;
            for(int i=0;i<names.Length;i++){
                Expect(p.Sample(names[i],0,0)==null,"cold load on UI");
                Expect(p.Prepare(names[i]),"prepare "+names[i]);
                var b=p.Sample(names[i],9000,0);
                if(i==0)first=b;
                Expect(b.GetPixel(1,1).G==0&&p.Sample(names[i],9042,0).GetPixel(1,1).G==1,"cold clock");
                Expect(p.Sample(names[i],9504,0)==null&&p.Sample(names[i],9505,1)==b,"once and repeat");
                Expect(b!=null&&b.GetPixel(1,1).R==10+i,"wrong action "+names[i]);
            }
            bool evicted=false;
            try{first.GetPixel(1,1);}catch(ArgumentException){evicted=true;}
            Expect(evicted&&p.Peak<=192L*1024*1024,"LRU eviction and ceiling");
            for(int i=0;i<100;i++)p.Sample(names[i%20],i,i);
            p.Cancel();
            Expect(System.Threading.SpinWait.SpinUntil(()=>!p.Loading,5000)&&p.Reserved==0,"hidden player retained cache");
            Expect(p.Prepare("idle")&&p.Sample("idle",1,4).GetPixel(1,1).R==10,"last request wins");
            p.Sample("thinking",50,1);p.Dispose();
            Expect(System.Threading.SpinWait.SpinUntil(()=>!p.Loading,5000)&&p.Reserved==0,"cancel and drain");
            Console.WriteLine("PASS 20 clips / 240 MiB, cold timing, replay, churn, disposal, peak "+p.Peak);
        }
    }
    static void Main(){
        var root=Path.Combine(Path.GetTempPath(),"silver-frames-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var path=Path.Combine(root,"manifest.json");
            using(var missing=Validated(root)) Expect(missing.Sample("work",0,0)==null,"absent");
            File.WriteAllText(path,"{");
            using(var broken=Validated(root)) Expect(broken.Count==0&&broken.Warnings.Count==1,"bad json");
            Block(Path.Combine(root,"r.png"),Color.Red,8,false);
            Block(Path.Combine(root,"b.png"),Color.Blue,8,false);
            Block(Path.Combine(root,"solid.png"),Color.Blue,8,true);
            Block(Path.Combine(root,"other.png"),Color.Red,16,false);
            File.WriteAllText(Path.Combine(root,"bad.png"),"invalid");
            var corrupt=File.ReadAllBytes(Path.Combine(root,"r.png"));corrupt[32]^=1;
            File.WriteAllBytes(Path.Combine(root,"broken.png"),corrupt);
            var src=@"{'version':1,'clips':{
              'idle':{'fallback':'idle','loop':true,'frames':[{'file':'r.png','ms':30},{'file':'b.png','ms':70}]},
              'tap_head':{'fallback':'happy','loop':false,'frames':[{'file':'b.png','ms':60},{'file':'r.png','ms':10}]},
              'drag':{'fallback':'work','loop':true,'frames':[{'file':'r.png','ms':1},{'file':'bad.png','ms':1}]}
            }}".Replace('\'','"');
            foreach(var bad in new[]{"bad.png","broken.png","absent.png","other.png","solid.png","../r.png","movie.mp4","x.gif"}){
                File.WriteAllText(path,src.Replace("bad.png",bad));
                using(var player=Validated(root)){
                    Expect(player.Count==2&&player.Warnings.Count==1,string.Join(";",player.Warnings));
                    Expect(player.Sample("drag",0,0)==null&&player.Pose("drag",0)==1,"atomic fallback");
                }
            }
            File.WriteAllText(path,src);
            using(var player=Validated(root)){
                Func<string,long,int,int> red=(name,t,serial)=>player.Sample(name,t,serial).GetPixel(4,4).R;
                Expect(red("idle",100,0)==255&&red("idle",129,0)==255,"first");
                Expect(red("idle",130,0)==0&&red("idle",199,0)==0,"boundary");
                Expect(red("idle",200,0)==255&&red("idle",10000000030,0)==0,"wrap and skip");
                Expect(red("tap_head",10000000031,1)==0&&red("tap_head",10000000091,1)==255,"switch");
                Expect(red("tap_head",10000000092,2)==0,"retrigger");
                Expect(player.Sample("tap_head",10000000162,2)==null&&player.Pose("tap_head",0)==4,"once");
                Expect(player.Sample("idle",0,0).GetPixel(0,0).A==0,"transparency");
                Expect(player.Sample("unmapped",10,0)==null&&player.Pose("unmapped",2)==2,"missing clip");
            }
            foreach(var bad in new[]{src.Replace(":30",":1.5"),src.Replace(":30",":0"),src.Replace(":30",":-1"),src.Replace(":30",":60001"),src.Replace("\"version\":1","\"version\":2")}){
                File.WriteAllText(path,bad);
                using(var p=Validated(root))Expect(p.Sample("idle",0,0)==null,"bad manifest field");
            }
            string side=Path.Combine(root,"SilverBell","animations","v1");
            Expect(FramePlayer.Location(root,root,null)==Path.Combine(root,"animations"),"no pack");
            var packaged=Path.Combine(root,@"Packages\OpenAI.Codex_2p2nqsd0c76g0\LocalCache\Local\SilverBell\animations\v1");
            Directory.CreateDirectory(packaged);
            File.WriteAllText(Path.Combine(packaged,"manifest.json"),src);
            Expect(FramePlayer.Location(root,root,null)==packaged,"packaged private art before bundled art");
            Directory.CreateDirectory(side);
            File.WriteAllText(Path.Combine(side,"manifest.json"),src);
            Expect(FramePlayer.Location(root,root,null)==side,"private precedence");
            var choice=Path.Combine(root,"use-bundled-art");
            File.WriteAllText(choice,"");
            Expect(FramePlayer.Location(root,root,null)==side,"incomplete built-in must not hide personal pack");
            var shipped=Path.Combine(root,"animations");
            Directory.CreateDirectory(shipped);
            File.WriteAllText(Path.Combine(shipped,"manifest.json"),src);
            Expect(FramePlayer.Location(root,root,null)==shipped,"opt in to packaged artwork for this copy");
            File.Delete(choice);
            Expect(FramePlayer.Location(root,root,null)==side,"per-copy preference is reversible");
            Expect(FramePlayer.Location(root,root,root)==root&&FramePlayer.Location(root,root,"../test")==null,"test override");
            var window=src.Replace("\"loop\":false","\"loop\":false,\"startMs\":60,\"playMs\":10");
            File.WriteAllText(path,window);
            using(var p=Validated(root)){
                Expect(p.InEvent("tap_head",1,109,100,3000)&&!p.InEvent("tap_head",1,110,100,3000),"trigger deadline");
                p.Paint("tap_head",100,1,100,b=>Expect(b.GetPixel(4,4).R==255,"curated offset"));
            }
            File.WriteAllText(path,window.Replace("startMs\":60","startMs\":70"));
            using(var p=Validated(root))Expect(p.Duration("tap_head",0)==0,"invalid event window");
            Shared(root,path);
            Repeated(root,path);
            LargePack(root,path);
            Console.WriteLine("PASS full PNG frames "+checks+" checks");
        } catch(Exception error){
            Console.Error.WriteLine("FAIL "+error.GetType().Name+" "+error.Message);
            Environment.ExitCode=1;
        } finally {Directory.Delete(root,true);}
    }
}
