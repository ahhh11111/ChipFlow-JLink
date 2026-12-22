using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;

namespace ChipFlow {
    public sealed class Firmware {
        public string Name="", Hash="", Chip="", Address="";
        public long Length;
        [XmlIgnore] public string Extension { get { return Path.GetExtension(Name).ToLowerInvariant(); } }
        [XmlIgnore] public bool Binary { get { return Extension==".bin"; } }
        public Firmware Copy(){return (Firmware)MemberwiseClone();}
        public static readonly string[] Extensions={".hex",".bin",".elf",".mot",".s",".s19",".s37",".srec"};
        public static bool Supported(string path){return Extensions.Contains(Path.GetExtension(path).ToLowerInvariant());}
        public static string Size(long bytes){
            return bytes>=1048576 ? (bytes/1048576.0).ToString("0.##")+" MB" :
                bytes>=1024 ? (bytes/1024.0).ToString("0.#")+" KB" : bytes+" B";
        }
    }
    public sealed class Plan {
        public int Version=1;
        public string Id="", Name="", Chip="", Port="SWD";
        public bool Separate=false, Run=true;
        public int Speed=4000;
        public bool AutoSpeed;
        public const int MaxCycles=9999;
        public int Cycles=1;
        // Keep the last finite choice when switching to continuous operation.
        [System.ComponentModel.DefaultValue(false)] public bool RepeatForever;
        [XmlIgnore] public bool Repeats {get{return RepeatForever || Cycles>1;}}
        public List<Firmware> Items=new List<Firmware>();
        public static readonly int[] Speeds={100,200,400,500,1000,1500,2000,4000,6000,8000,10000,12000,15000,20000,25000,30000,50000};
        public static readonly string[] Ports={"SWD","JTAG"};
        public string Device(Firmware f){return Separate ? f.Chip : Chip;}
        public Plan Clone(){
            var p=(Plan)MemberwiseClone();
            p.Items=Items.Select(f=>f.Copy()).ToList(); return p;
        }
        public static bool CorrectId(string s){return s!=null && Regex.IsMatch(s,@"\A[0-9a-f]{32}\z");}
        public const int Limit=1000;
        public static bool ValidName(string name){return !String.IsNullOrWhiteSpace(name) && name.Length<=60 && !name.Any(Char.IsControl);}
        public void Check(bool draft){
            if(Version!=1 || Cycles<1 || Cycles>MaxCycles || Id==null || (Id!="" && !CorrectId(Id)) || Name==null || (!(draft && Name=="") && !ValidName(Name)) ||
                Items==null || Items.Count>Limit || !Ports.Contains(Port) || !Speeds.Contains(Speed) || !DeviceInfo.ValidOrEmpty(Chip))
                throw new InvalidDataException(L.InvalidPlan);
            foreach(var f in Items){
                if(f==null || String.IsNullOrWhiteSpace(f.Name) || f.Name.Length>255 || f.Name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                    !Firmware.Supported(f.Name) || !DeviceInfo.ValidOrEmpty(f.Chip) || f.Address==null || f.Address.Length>20 ||
                    f.Hash==null || !Regex.IsMatch(f.Hash,@"\A[0-9a-f]{64}\z") || f.Length<=0 || f.Length>Store.MaxImage)
                    throw new InvalidDataException(L.InvalidEntry);
            }
        }
    }
    public enum Phase { Idle, Writing, Swap, Failed, Completed }
    public sealed class Session {
        public Plan Plan=new Plan();
        // v1.1.0 and earlier kept edits separate from the library until a manual save.
        [XmlElement("Dirty"), System.ComponentModel.DefaultValue(false)]
        public bool LegacyEdit;
        [XmlElement("PendingEdit"), System.ComponentModel.DefaultValue(false)]
        public bool Dirty;
        // Read v1.0.0 sessions without carrying simulated progress into a real batch.
        [XmlElement("Practice"), System.ComponentModel.DefaultValue(false)]
        public bool LegacyPreview;
        public int Index, Selected, First;
        // The range starts at First on every pass. Only successful writes count.
        public long Cycle=1;
        [XmlIgnore] public int PerCycle {get{return Plan.Items.Count-First;}}
        [XmlIgnore] public long Done {get{return (Cycle-1)*PerCycle+Index-First;}}
        [XmlIgnore] public int? Total {get{return Plan.RepeatForever?(int?)null:Plan.Cycles*PerCycle;}}
        [XmlIgnore] public bool HasNext {get{return Plan.RepeatForever || Done+1<Total;}}
        [XmlIgnore] public int PreviousChip {get{return Index==First && Cycle>1?Plan.Items.Count:Index;}}
        public Phase State;
        public string Error="", Serial="";
        [XmlIgnore] public bool Locked {get{return State==Phase.Writing || State==Phase.Swap || State==Phase.Failed;}}
        [XmlIgnore] public bool Busy {get{return State==Phase.Writing;}}
        [XmlIgnore] public Firmware Current {get{return Index>=0 && Index<Plan.Items.Count ? Plan.Items[Index] : null;}}
        [XmlIgnore] public Firmware Picked {get{return Selected>=0 && Selected<Plan.Items.Count ? Plan.Items[Selected] : null;}}
        public void Check(){
            Plan.Check(true);
            if(LegacyEdit){
                // Preserve the last explicitly named version and keep the newer edits as a copy.
                var defaults=new Plan();
                LegacyEdit=false;Plan.Id="";
                Dirty=Plan.Name!="" || Plan.Items.Count!=0 || Plan.Chip!="" || Plan.Separate!=defaults.Separate ||
                    Plan.Speed!=defaults.Speed || Plan.Port!=defaults.Port || Plan.Run!=defaults.Run || Plan.Cycles!=defaults.Cycles || Plan.RepeatForever;
            }
            if(LegacyPreview){
                LegacyPreview=false;
                State=Phase.Idle;
                Reset();
            }
            if(First<0 || First>Index || Index>Plan.Items.Count || Cycle<1 || (!Plan.RepeatForever && Cycle>Plan.Cycles) ||
               Cycle>=Int64.MaxValue/Plan.Limit ||
               (Locked && Current==null) || (State==Phase.Completed && (Plan.RepeatForever || Index!=Plan.Items.Count || Cycle!=Plan.Cycles || Done==0)) ||
               (State==Phase.Idle && (Index!=0 || Cycle!=1)) || (State==Phase.Swap && Done==0))
                throw new InvalidDataException(L.InvalidSession);
            if(Selected<0 || Selected>=Plan.Items.Count) Selected=0;
            if(Busy){ State=Phase.Failed; Error=L.InterruptedWrite; }
            if(Locked) Selected=Index;
        }
        public void Start(int? startAt=null){
            if(startAt.HasValue){
                if(Busy || startAt.Value<0 || startAt.Value>=Plan.Items.Count)throw new InvalidOperationException(L.NoJob);
                First=Index=startAt.Value;Cycle=1;State=Phase.Idle;
            }
            if(Busy || Current==null || State==Phase.Completed) throw new InvalidOperationException(L.NoJob);
            State=Phase.Writing; Selected=Index; Error="";
        }
        public void Finish(bool success,string message){
            if(!Busy) throw new InvalidOperationException(L.NoRunningJob);
            if(!success){ State=Phase.Failed; Error=message; return; }
            Index++;
            if(Index==Plan.Items.Count && (Plan.RepeatForever || Cycle<Plan.Cycles)){
                // A boundary needs the same confirmed chip swap as any two adjacent rows.
                Cycle++;Index=First;
            }
            State=Index==Plan.Items.Count ? Phase.Completed : Phase.Swap;
            Selected=Math.Min(Index,Plan.Items.Count-1);
        }
        public void Reset(){
            if(Busy) throw new InvalidOperationException(L.CannotReset);
            State=Phase.Idle; First=Index=0; Cycle=1; Selected=0; Error=""; Serial="";
        }
    }
    public sealed class Preferences {
        public string Commander="", Serial="", Language="zh-CN";
        public int Timeout=180;
        public bool Sound=true, AutoSwap=true;
        public List<string> Recent=new List<string>();
        public List<ClockRecord> Clocks=new List<ClockRecord>();
    }
    public sealed class Record {
        public Plan Plan;
        public DateTime Time;
    }

    public static class Disk {
        public static T Read<T>(Stream stream){
            var options=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=4194304};
            using(var reader=XmlReader.Create(stream,options)) return (T)new XmlSerializer(typeof(T)).Deserialize(reader);
        }
        public static T Read<T>(string file){
            using(var stream=File.OpenRead(file)) return Read<T>(stream);
        }
        public static void Write<T>(Stream stream,T value){
            using(var writer=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=true}))
                new XmlSerializer(typeof(T)).Serialize(writer,value);
        }
        // File indexers and readers may briefly hold an old snapshot. Never delete it as a fallback.
        public static void Commit(string temp,string file){
            for(int attempt=0;;attempt++){
                try{
                    if(File.Exists(file))File.Replace(temp,file,null);
                    else File.Move(temp,file);
                    return;
                }catch(IOException){
                    if(attempt>=5 || !File.Exists(temp))throw;
                }catch(UnauthorizedAccessException){
                    if(attempt>=5 || !File.Exists(temp))throw;
                }
                System.Threading.Thread.Sleep(20<<attempt);
            }
        }
        public static void Atomic(string file,Action<Stream> write){
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var s=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){write(s);s.Flush(true);}
                Commit(temp,file);
            }finally{Delete(temp);}
        }
        public static void Save<T>(string file,T data){ Atomic(file,s=>Write(s,data)); }
        public static void Delete(string path){ try{if(File.Exists(path))File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){} }
        public static string Digest(Stream s){
            using(var hash=SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(s)).Replace("-","").ToLowerInvariant();
        }
        public static string Digest(string file){using(var s=File.OpenRead(file))return Digest(s);}
    }

    // The library holds snapshots by content. A package never supplies a path or an executable.
    public sealed class Store {
        public readonly string Root, Flows, Images, Logs, Work, PrefsPath, SessionPath;
        public const long MaxImage=512L*1024*1024;
        public Store(string root){
            Root=root;
            Flows=Path.Combine(root,"Flows"); Images=Path.Combine(root,"Images"); Logs=Path.Combine(root,"Logs"); Work=Path.Combine(root,"Work");
            PrefsPath=Path.Combine(root,"settings.xml"); SessionPath=Path.Combine(root,"session.xml");
            foreach(string path in new[]{Flows,Images,Logs,Work}) Directory.CreateDirectory(path);
        }
        public string FlowPath(string id){
            if(!Plan.CorrectId(id))throw new ArgumentException(L.BadId);
            return Path.Combine(Flows,id+".xml");
        }
        public string Blob(Firmware f){
            if(!Regex.IsMatch(f.Hash,@"\A[0-9a-f]{64}\z"))throw new ArgumentException(L.BadDigest);
            return Path.Combine(Images,f.Hash+".image");
        }
        public void Save(Plan plan){plan.Check(false); Disk.Save(FlowPath(plan.Id),plan);}
        static string ShortName(string name,int limit){
            if(name.Length<=limit)return name;
            if(Char.IsHighSurrogate(name[limit-1]))limit--;
            return name.Substring(0,limit).TrimEnd();
        }
        public string UniqueName(string proposed,string suffix=""){
            int broken;
            var used=new HashSet<string>(All(out broken).Select(r=>r.Plan.Name),StringComparer.OrdinalIgnoreCase);
            string stem=proposed.Trim();
            if(stem=="")stem=L.DefaultWorkflow;
            for(int number=1;;number++){
                string ending=suffix+(number==1?"":" ("+number+")");
                string name=ShortName(stem,60-ending.Length)+ending;
                if(!used.Contains(name))return name;
            }
        }
        public void Identify(Plan plan){
            if(plan.Id!="")return;
            string name=plan.Name;
            if(name=="" && plan.Items.Count>0)name=Path.GetFileNameWithoutExtension(plan.Items[0].Name);
            plan.Name=UniqueName(name);
            plan.Id=Guid.NewGuid().ToString("N");
        }
        public void Persist(Session session){
            if(session.Dirty)Identify(session.Plan);
            // Write the pending edit first. After a crash, replay it to the same ID.
            // The next progress checkpoint or clean exit clears the marker on disk.
            Disk.Save(SessionPath,session);
            if(!session.Dirty)return;
            Save(session.Plan);
            session.Dirty=false;
        }
        public Session Remove(Session session,string id){
            string file=FlowPath(id);
            if(session.Plan.Id!=id){File.Delete(file);return session;}
            // Detach the active workflow before removing it so restart cannot recreate it.
            var blank=new Session();
            Persist(blank);
            try{File.Delete(file);}
            catch{Persist(session);throw;}
            return blank;
        }
        public List<Record> All(out int broken){
            broken=0;
            var list=new List<Record>();
            foreach(string file in Directory.GetFiles(Flows,"*.xml")){
                try{
                    var p=Disk.Read<Plan>(file);p.Check(false);
                    if(!Plan.CorrectId(p.Id) || Path.GetFileNameWithoutExtension(file)!=p.Id) throw new InvalidDataException();
                    list.Add(new Record{Plan=p,Time=File.GetLastWriteTime(file)});
                }catch(Exception){broken++;}
            }
            return list.OrderByDescending(t=>t.Time).ToList();
        }
        // Only collect unreferenced content at startup, after all manifests were read successfully.
        public void Collect(Session session){
            int broken; var records=All(out broken);
            if(broken!=0)return;
            var keep=new HashSet<string>(records.SelectMany(r=>r.Plan.Items).Concat(session.Plan.Items).Select(f=>f.Hash));
            foreach(string file in Directory.GetFiles(Images,"*.image")){
                string id=Path.GetFileNameWithoutExtension(file);
                if(Regex.IsMatch(id,@"\A[0-9a-f]{64}\z") && !keep.Contains(id))Disk.Delete(file);
            }
        }
        Firmware Stage(Stream input,string name,long expected,string expectedHash){
            if(expected<=0 || expected>MaxImage)throw new InvalidDataException(name+L.FileSizeError);
            string temp=Path.Combine(Images,Guid.NewGuid().ToString("N")+".tmp");
            try{
                var f=new Firmware{Name=name,Length=expected};
                using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                    byte[] b=new byte[81920]; int n; long len=0;
                    while((n=input.Read(b,0,b.Length))>0){
                        len+=n;
                        if(len>expected)throw new InvalidDataException(L.ChangedLength+name);
                        file.Write(b,0,n);
                    }
                    if(len!=expected)throw new InvalidDataException(L.WrongLength+name);
                    file.Flush(true);file.Position=0;f.Hash=Disk.Digest(file);
                }
                if(expectedHash!=null && f.Hash!=expectedHash)throw new InvalidDataException(L.PackageHashError);
                string dest=Blob(f);
                if(!File.Exists(dest) || Disk.Digest(dest)!=f.Hash)Disk.Commit(temp,dest);
                return f;
            }finally{Disk.Delete(temp);}
        }
        public Firmware Add(string file){
            if(!Firmware.Supported(file))throw new InvalidDataException(L.UnsupportedFile+Path.GetFileName(file)+L.SupportedFormats);
            using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
                return Stage(stream,Path.GetFileName(file),stream.Length,null);
        }
        public void CheckFile(Firmware f){
            string path=Blob(f);
            if(!File.Exists(path) || new FileInfo(path).Length!=f.Length || Disk.Digest(path)!=f.Hash)
                throw new InvalidDataException(f.Name+L.MissingFile);
        }
        public void Export(Plan p,string target){
            p.Check(false);
            if(p.Items.GroupBy(f=>f.Hash).Sum(g=>g.First().Length)>4294967296L)
                throw new InvalidDataException(L.OversizePackage);
            Disk.Atomic(target,s=>{
                using(var zip=new ZipArchive(s,ZipArchiveMode.Create,true)){
                    using(var z=zip.CreateEntry("flow.xml").Open())Disk.Write(z,p);
                    foreach(var f in p.Items.GroupBy(x=>x.Hash).Select(g=>g.First())){
                        CheckFile(f);
                        using(var z=zip.CreateEntry("images/"+f.Hash,CompressionLevel.Fastest).Open())
                        using(var data=File.OpenRead(Blob(f)))data.CopyTo(z);
                    }
                }
            });
        }
        public Plan Import(string source){
            using(var stream=File.OpenRead(source))
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
                var entry=zip.GetEntry("flow.xml");
                if(entry==null || entry.Length>4194304)throw new InvalidDataException(L.NoManifest);
                Plan p;
                using(var s=entry.Open())p=Disk.Read<Plan>(s);
                p.Check(false); p.Id="";
                var seen=new HashSet<string>(); long sum=0;
                foreach(var f in p.Items){
                    if(!seen.Add(f.Hash))continue;
                    var data=zip.GetEntry("images/"+f.Hash);sum+=f.Length;
                    if(data==null || data.Length!=f.Length || sum>4294967296L)throw new InvalidDataException(L.BadPackage);
                    using(var s=data.Open())Stage(s,f.Name,f.Length,f.Hash);
                }
                return p;
            }
        }
        public void Log(string line){
            File.AppendAllText(Path.Combine(Logs,DateTime.Now.ToString("yyyy-MM-dd")+".log"),line+Environment.NewLine,Encoding.UTF8);
        }
    }
}
