using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Format v1. Only complete RGBA frames enter the player. Load each clip atomically.
internal sealed class FramePlayer : IDisposable {
    sealed class Frame {
        public string file { get; set; }
        public int ms { get; set; }
    }
    sealed class Clip : IDisposable {
        internal bool loop;
        internal int duration,offset,window;
        internal Bitmap poster;
        internal int[] slots;
        internal Frame[] rows;
        internal long cost, touched;
        internal bool ready, failed;
        internal readonly List<int> ends = new List<int>();
        internal readonly List<Bitmap> images = new List<Bitmap>();
        internal Bitmap[] owned;
        public void Dispose() {
            if(owned!=null)foreach(var b in owned)if(b!=null)b.Dispose();
            owned=null; images.Clear();
        }
    }
    static readonly string[] actions = {
        "idle","work","low","stopped","done","happy","night","medal","thinking","entry","sleep","drag","land",
        "tap_head","tap_horn","tap_curl","tap_hold","tap_ear","tap_left_cheek","tap_right_cheek",
        "tap_hand","tap_rapid","tap_wake","tap_laptop"
    };
    readonly Dictionary<string,Clip> clips = new Dictionary<string,Clip>();
    readonly Dictionary<string,int> fallback = new Dictionary<string,int>();
    // Complete 627x627 cells in pet.png and extra.png. Cell 6 is intentionally unused.
    static readonly string[] poses = {"idle","work","low","done","happy","sleep",null,"medal"};
    internal readonly List<string> Warnings = new List<string>();
    string current;
    long began, trigger;
    readonly string root;
    readonly object gate=new object();
    Clip wanted;
    bool running,disposed,started,draining;
    long bytes,tick,peak;
    internal long Reserved {get{lock(gate)return bytes;}}
    internal long Peak {get{lock(gate)return peak;}}
    internal bool Loading {get{lock(gate)return running;}}
    internal string[] Names {get{return new List<string>(clips.Keys).ToArray();}}
    internal int Duration(string name,int otherwise){
        Clip c;
        lock(gate)return clips.TryGetValue(name,out c)&&!c.failed?c.duration:otherwise;
    }
    // A preview uses the player's clock. Decoding time is not part of the loop.
    internal bool PreviewEnded(string name,long id,long now){
        lock(gate){
            Clip c;
            if(!clips.TryGetValue(name,out c)||c.failed)return true;
            return current==name&&trigger==id&&started&&now-began>=c.duration;
        }
    }
    static int EventLimit(string name){
        if(name=="done")return 2000;
        if(name=="entry"||name=="tap_rapid"||name=="tap_wake")return 1200;
        if(name=="land")return 667;
        return name.StartsWith("tap_",StringComparison.Ordinal)?1000:0;
    }
    internal bool InEvent(string name,long id,long now,long at,int otherwise){
        if(at<0||now<at)return false;
        lock(gate){
            Clip c;
            return now-at<(clips.TryGetValue(name,out c)&&!c.failed&&c.window>0?c.window:otherwise);
        }
    }
    internal static string Location(string local,string beside,string development){
        if(!String.IsNullOrEmpty(development)){
            if(!Regex.IsMatch(development,@"^[a-zA-Z]:[\\/]"))return null;
            return development;
        }
        // Per-copy preference: a portable build may select its packaged set
        // without moving the user's originals or changing other installations.
        var builtin=Path.Combine(beside,"animations");
        if(File.Exists(Path.Combine(beside,"use-bundled-art"))&&File.Exists(Path.Combine(builtin,"manifest.json")))return builtin;
        var path=Path.Combine(local,"SilverBell","animations","v1");
        if(File.Exists(Path.Combine(path,"manifest.json")))return path;
        // A desktop packaged install can redirect the user's external artwork.
        // Both launch paths must prefer that user's approved pack to bundled art.
        var redirected=Path.Combine(local,@"Packages\OpenAI.Codex_2p2nqsd0c76g0\LocalCache\Local\SilverBell\animations\v1");
        return File.Exists(Path.Combine(redirected,"manifest.json"))?redirected:builtin;
    }
    const int MaxMemory = 192 * 1024 * 1024;
    internal int Count { get { lock(gate){int n=0;foreach(var c in clips.Values)if(!c.failed)n++;return n;} } }
    internal int Pose(string action, int defaultPose) {
        int index;
        return fallback.TryGetValue(action, out index) ? index : defaultPose;
    }
    internal FramePlayer(string root) {
        try {
            this.root=root=Path.GetFullPath(root);
            string path = Path.Combine(root, "manifest.json");
            if (!File.Exists(path)) return;
            var manifest=ReadAsset(root,"manifest.json",262144);
            var parser = new JavaScriptSerializer { MaxJsonLength=262144, RecursionLimit=12 };
            var doc = parser.DeserializeObject(new System.Text.UTF8Encoding(false,true).GetString(manifest).TrimStart('\ufeff')) as Dictionary<string,object>;
            if (doc == null || !doc.ContainsKey("version") || !object.Equals(doc["version"],1) ||
                !doc.ContainsKey("clips")) throw new InvalidDataException("version");
            var entries = doc["clips"] as Dictionary<string,object>;
            if (entries == null || entries.Count > 64) throw new InvalidDataException("clips");
            foreach (var pair in entries) {
                try {
                    if (Array.IndexOf(actions,pair.Key)<0) throw new InvalidDataException("unknown action");
                    var fields=pair.Value as Dictionary<string,object>;
                    if(fields==null)throw new InvalidDataException("clip");
                    object value;
                    string pose=fields.TryGetValue("fallback",out value)?value as string:null;
                    int id=pose==null?-1:Array.IndexOf(poses,pose);
                    if(id<0)throw new InvalidDataException("fallback");
                    fallback.Add(pair.Key,id);
                    if(!fields.TryGetValue("loop",out value)||!(value is bool))throw new InvalidDataException("loop");
                    bool repeat=(bool)value;
                    var list=fields.TryGetValue("frames",out value)?value as object[]:null;
                    if(list==null||list.Length<1||list.Length>600)throw new InvalidDataException("frame count");
                    var frames=new Frame[list.Length];
                    for(int i=0;i<list.Length;i++){
                        var row=list[i] as Dictionary<string,object>;
                        if(row==null||!row.ContainsKey("file")||!row.ContainsKey("ms")||!(row["ms"] is int))
                            throw new InvalidDataException("frame fields");
                        frames[i]=new Frame {file=row["file"] as string,ms=(int)row["ms"]};
                    }
                    var clip=new Clip{loop=repeat,rows=frames};
                    foreach(var f in frames){
                        if(f.ms<1||f.ms>60000||!ValidName(f.file))throw new InvalidDataException("duration or PNG path");
                        clip.duration+=f.ms;clip.ends.Add(clip.duration);
                    }
                    int limit=EventLimit(pair.Key);
                    if(!repeat&&limit>0){
                        if(fields.TryGetValue("startMs",out value)){
                            if(!(value is int)||(int)value<0||(int)value>=clip.duration)throw new InvalidDataException("startMs");
                            clip.offset=(int)value;
                        }
                        if(fields.TryGetValue("playMs",out value)){
                            if(!(value is int)||(int)value<1||(int)value>limit)throw new InvalidDataException("playMs");
                            limit=(int)value;
                        }
                        clip.window=Math.Min(limit,clip.duration-clip.offset);
                    }
                    clips.Add(pair.Key,clip);
                } catch (Exception ex) { Warnings.Add(pair.Key + ": " + ex.Message); }
            }
        } catch (Exception ex) { Warnings.Add("manifest: " + ex.Message); }
    }
    static bool Linked(string path) { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
    static int Number(byte[] b,int p) { return b[p]<<24 | b[p+1]<<16 | b[p+2]<<8 | b[p+3]; }
    // Reject truncated or corrupt chunks even if the platform decoder tolerates them.
    static readonly uint[] crcTable=MakeTable();
    static uint[] MakeTable(){
        var table=new uint[256];
        for(uint i=0;i<256;i++){
            uint c=i;
            for(int j=0;j<8;j++)c=(c&1)==1 ? (c>>1)^0xedb88320u : c>>1;
            table[i]=c;
        }
        return table;
    }
    static void CheckChunks(byte[] data){
        for(int pos=8;pos<=data.Length-12;){
            int length=Number(data,pos),kind=Number(data,pos+4);
            if(length<0||length>data.Length-pos-12||kind==0x6163544c)
                throw new InvalidDataException("unsupported PNG chunk");
            int end=pos+8+length;
            uint crc=uint.MaxValue;
            for(int k=pos+4;k<end;k++)crc=crcTable[(crc^data[k])&255]^(crc>>8);
            if(~crc!=unchecked((uint)Number(data,end)))throw new InvalidDataException("corrupt PNG");
            pos=end+4;
            if(kind==0x49454e44){
                if(length==0&&pos==data.Length)return;
                break;
            }
        }
        throw new InvalidDataException("incomplete PNG");
    }
    internal static void CheckRoot(string dir){
        for(var d=new DirectoryInfo(dir);d!=null;d=d.Parent)
            try{if(Linked(d.FullName))throw new InvalidDataException("linked pack root");}
            catch(DirectoryNotFoundException){}catch(FileNotFoundException){}
    }
    static bool ValidName(string name) {
        if (name == null || name.Length>128 || !Regex.IsMatch(name,@"\A(?:[a-zA-Z0-9_-]+/)*[a-zA-Z0-9_-]+\.png\z"))
            return false;
        return true;
    }
    internal IEnumerable<string> Files(){
        var seen=new HashSet<string>(StringComparer.Ordinal);
        foreach(var clip in clips.Values)foreach(var row in clip.rows)
            if(seen.Add(row.file))yield return row.file;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Info {
        public uint attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME created,accessed,written;
        public uint volume,high,low,links,indexHigh,indexLow;
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,out Info info);
    internal static byte[] ReadAsset(string root,string name,int limit){
        if(name!="manifest.json"&&!ValidName(name))throw new InvalidDataException("asset name");
        CheckRoot(root);
        string path=root;
        foreach (var part in name.Split('/')) {
            if(Regex.IsMatch(part,@"\A(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
                throw new InvalidDataException("device path");
            path=Path.Combine(path,part);
            if (Linked(path)) throw new InvalidDataException("linked path");
        }
        byte[] data;
        using(var stream=File.OpenRead(path))
        using(var input=new BinaryReader(stream)){
            Info info;
            if(!GetFileInformationByHandle(stream.SafeFileHandle,out info)||info.links!=1)
                throw new InvalidDataException("linked or unreadable file");
            long length=input.BaseStream.Length;
            if(length>limit)throw new InvalidDataException("file too large");
            data=input.ReadBytes((int)length);
            if(data.Length!=length)throw new InvalidDataException("incomplete PNG");
        }
        return data;
    }
    static Bitmap Decode(string root,string name,Action<int,int> reserve) {
        var data=ReadAsset(root,name,8388608);
        if (data.Length<57 || Number(data,0)!=unchecked((int)0x89504e47) || Number(data,4)!=0x0d0a1a0a ||
            Number(data,8)!=13 || Number(data,12)!=0x49484452 || data[24]!=8 || data[25]!=6 ||
            Number(data,data.Length-8)!=0x49454e44) throw new InvalidDataException("expected RGBA8 PNG");
        CheckChunks(data);
        int w=Number(data,16),h=Number(data,20);
        if (w<1 || h<1 || w>2048 || h>2048) throw new InvalidDataException("size or memory budget");
        reserve(w,h);
        using (var stream=new MemoryStream(data,false))
        using (var source=Image.FromStream(stream,false,true)) {
            if (source.Width!=w || source.Height!=h || source.RawFormat.Guid!=ImageFormat.Png.Guid)
                throw new InvalidDataException("bad PNG");
            var copy=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            try {
                using (var g=Graphics.FromImage(copy)) {
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(source,0,0);
                }
                // Validate transparency, never derive a mask or change the alpha channel.
                var bits=copy.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,copy.PixelFormat);
                bool clear=false,visible=false;
                try {
                    byte[] row=new byte[w*4];
                    for(int y=0;y<h && !(clear&&visible);y++){
                        Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),row,0,row.Length);
                        for(int x=3;x<row.Length;x+=4){clear|=row[x]==0;visible|=row[x]!=0;}
                    }
                } finally {copy.UnlockBits(bits);}
                if(!clear || !visible) throw new InvalidDataException("missing transparency or visible pixels");
                return copy;
            } catch {copy.Dispose();throw;}
        }
    }
    // One producer per player. Never hold gate across file IO, PNG decode or eviction.
    // Sample borrows a bitmap until the next UI request. Only the UI thread draws it.
    void Reserve(Clip target,long cost){
        if(cost>MaxMemory)throw new InvalidDataException("clip exceeds 192 MiB");
        for(;;){
            Clip victim=null;
            lock(gate){
                if(disposed||wanted!=target)throw new OperationCanceledException();
                if(bytes+cost<=MaxMemory){
                    target.cost=cost;bytes+=cost;peak=Math.Max(peak,bytes);return;
                }
                foreach(var c in clips.Values)
                    if(c.ready&&(victim==null||c.touched<victim.touched))victim=c;
                if(victim==null)throw new InvalidDataException("cache reservation");
                victim.ready=false;
            }
            Release(victim);
        }
    }
    void Release(Clip c){
        lock(gate)c.poster=null;
        c.Dispose();
        lock(gate){bytes-=c.cost;c.cost=0;}
    }
    void Load(Clip clip){
        int width=0,height=0;
        Action<int,int> reserve=(w,h)=>{
            if(width==0){
                Reserve(clip,4L*w*h*clip.rows.Length);
                width=w;height=h;
            }else if(w!=width||h!=height)throw new InvalidDataException("inconsistent canvas");
        };
        var keys=new Dictionary<string,int>();
        var files=new List<string>();
        foreach(var row in clip.rows)if(!keys.ContainsKey(row.file)){
            keys.Add(row.file,files.Count);files.Add(row.file);
        }
        // Reserve the whole canvas set before further workers can allocate pixels.
        // Decode the selected event pose first, using the same allocation as the full clip.
        int index=clip.ends.FindIndex(end=>end>clip.offset);
        int first=keys[clip.rows[index].file];
        string initial=files[first];files[first]=files[0];files[0]=initial;
        keys[files[first]]=first;keys[initial]=0;
        clip.slots=Array.ConvertAll(clip.rows,row=>keys[row.file]);
        clip.owned=new Bitmap[files.Count];
        clip.owned[0]=Decode(root,files[0],reserve);
        lock(gate)clip.poster=clip.owned[0];
        var options=new ParallelOptions { MaxDegreeOfParallelism=Math.Min(4,Math.Max(1,Environment.ProcessorCount/3)) };
        Parallel.For(1,files.Count,options,(i,loop)=>{
            lock(gate)if(disposed||wanted!=clip){loop.Stop();return;}
            Volatile.Write(ref clip.owned[i],Decode(root,files[i],reserve));
        });
        if(Array.IndexOf(clip.owned,null)>=0)throw new OperationCanceledException();
        foreach(var row in clip.rows)clip.images.Add(clip.owned[keys[row.file]]);
    }
    void Pump(object unused){
        for(;;){
            Clip c,retired=null;
            lock(gate){
                c=wanted;
                if(draining&&!disposed){
                    foreach(var item in clips.Values)if(item.ready){
                        retired=item;item.ready=false;break;
                    }
                    if(retired==null)draining=false;
                }
                if(retired==null&&(disposed||c==null||c.ready||c.failed)){
                    running=false;Monitor.PulseAll(gate);return;
                }
            }
            if(retired!=null){Release(retired);continue;}
            try{
                Load(c);
                lock(gate){
                    if(!disposed&&wanted==c){
                        c.touched=++tick;c.ready=true;Monitor.PulseAll(gate);continue;
                    }
                }
            }catch(OperationCanceledException){}
            catch(Exception ex){
                lock(gate){
                    c.failed=true;
                    Warnings.Add(c.rows[0].file+": "+ex.GetBaseException().Message);
                }
            }
            Release(c);
        }
    }
    Clip Request(string name){
        Clip c;
        clips.TryGetValue(name,out c);
        draining=false;wanted=c;
        if(c==null||c.failed)return null;
        if(c.ready)c.touched=++tick;
        else if(!running){running=true;ThreadPool.QueueUserWorkItem(Pump);}
        return c;
    }
    internal void Prefetch(string name){
        lock(gate)if(!disposed)Request(name);
    }
    // A pending bitmap cannot escape this lock: cancellation may retire it immediately.
    // Ready clips keep the existing UI-thread borrowing contract.
    internal bool Paint(string name,long now,long id,long at,Action<Bitmap> draw){
        Bitmap b;
        lock(gate){
            b=Sample(name,now,id);
            Clip c=wanted;
            if(c!=null&&!c.failed&&!disposed){
                if(!c.ready){
                    if(c.poster==null)return false;
                    var early=c.poster;
                    if(at>=0&&now>=at&&now-at<c.window){
                        int index=c.ends.BinarySearch(c.offset+(int)(now-at)+1);
                        int slot=c.slots[index<0?~index:index];
                        early=Volatile.Read(ref c.owned[slot])??early;
                    }
                    draw(early);return true;
                }
                if(at>=0&&c.window>0&&now>=at){
                    long elapsed=now-at;
                    if(elapsed>=c.window)b=null;
                    else{
                        int i=c.ends.BinarySearch(c.offset+(int)elapsed+1);
                        b=c.images[i<0?~i:i];
                    }
                }
            }
        }
        draw(b);return true;
    }
    internal void Cancel(){
        lock(gate){
            wanted=null;current=null;started=false;
            if(disposed||bytes==0)return;
            draining=true;
            if(!running){running=true;ThreadPool.QueueUserWorkItem(Pump);}
        }
    }
    // Blocking callers are limited to the importer, offline tests and explicit preview.
    internal bool Prepare(string name){
        lock(gate){
            if(disposed)return false;
            var clip=Request(name);
            while(!disposed&&clip!=null&&wanted==clip&&!clip.ready&&!clip.failed&&running)
                Monitor.Wait(gate);
            return !disposed&&clip!=null&&clip.ready;
        }
    }
    internal void ValidateAll(){
        foreach(string name in Names)Prepare(name);
    }
    internal Bitmap Sample(string action,long now,long eventId){
        lock(gate){
            if(disposed)return null;
            if(action!=current||eventId!=trigger||now<began){
                current=action;trigger=eventId;started=false;
            }
            var clip=Request(action);
            if(clip==null||!clip.ready){started=false;return null;}
            if(!started){began=now;started=true;}
            long elapsed=now-began;
            if(clip.loop)elapsed%=clip.duration;
            else if(elapsed>=clip.duration)return null;
            int i=clip.ends.BinarySearch((int)elapsed+1);
            return clip.images[i<0?~i:i];
        }
    }
    public void Dispose(){
        var owned=new List<Clip>();
        lock(gate){
            if(disposed)return;
            disposed=true;wanted=null;
            foreach(var c in clips.Values)if(c.ready){c.ready=false;owned.Add(c);}
            Monitor.PulseAll(gate);
        }
        foreach(var c in owned)Release(c);
    }
}
