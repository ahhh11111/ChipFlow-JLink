using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using ChipFlow;

class CoreTests {
    static int count;
    static void Check(bool valid,string label){
        if(!valid)throw new Exception("FAILED: "+label);
        count++;Console.WriteLine("PASS "+label);
    }
    static void Throws(Action a,string label){
        try{a();}catch(Exception){Check(true,label);return;}Check(false,label);
    }
    static int Main(string[] args){
        var root=Path.Combine(Path.GetTempPath(),"ChipFlow-Test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            var store=new Store(Path.Combine(root,"测试 user"));
            var commander=new Commander(store);
            var lib=commander.Scan("",true);
            Console.WriteLine("J-Link "+lib.Version+" | "+lib.Devices.Count+" names | "+lib.Probes.Count+" USB | "+lib.Warning);
            Check(lib.Devices.Count>1000,"export catalog in non-ASCII path");
            Check(lib.Lookup("stm32f103c8").Default=="0x08000000","STM32 Flash address");
            Check(lib.Lookup("nRF52832_xxAA").Default=="0x00000000","zero base");
            Check(!lib.Lookup("STM32F103C8").Fits(0x0800FF00,257),"end bound");
            Check(lib.Lookup("STM32F103C8").Fits(0x0800FF00,256),"last byte");
            Check(lib.Lookup("STM32H743ZI").Fits(0x080FFF00,512),"contiguous banks");
            Check(lib.Lookup("GD32F103C8")!=null,"alias");
            var sample=Commander.ParseProbes("J-Link[0]: Connection: USB, Serial number: 100000012, ProductName: J-Link Pro, Nickname: <not set>\nJ-Link[1]: Connection: USB, Serial number: 100000013, ProductName: J-Link BASE\r\n");
            Check(sample.Count==2 && sample[0].Product=="J-Link Pro","parse USB probe list");
            Check(new Library{Probes=sample}.Choose("")==null && new Library{Probes=sample}.Choose(sample[1].Serial)==sample[1],"multiple probes require explicit selection");
            var a=Path.Combine(root,"主控 板 1.BIN");var b=Path.Combine(root,"外设.hex");
            File.WriteAllBytes(a,new byte[128]);File.WriteAllText(b,":0400000508000000EF\r\n:00000001FF");
            var f=store.Add(a); var g=store.Add(b); var copy=store.Add(a);
            Check(copy.Hash==f.Hash && Directory.GetFiles(store.Images).Length==2,"content dedup");
            var p=new Plan{Id=Guid.NewGuid().ToString("N"),Name="批次 A",Chip="STM32F103C8",Items=new List<Firmware>{f,g}};
            File.Delete(a);File.Delete(b);store.CheckFile(f);
            Check(lib.Issue(p,f)=="" && lib.Address(p,f)=="0x08000000","uniform model and local snapshot");
            p.Separate=true;f.Chip="nRF52832_xxAA";g.Chip="GD32F103C8";
            Check(lib.Address(p,f)=="0x00000000" && p.Device(g)=="GD32F103C8","per-row model");
            p.Separate=false;Check(lib.Address(p,f)=="0x08000000" && g.Chip=="GD32F103C8","return to shared model without data loss");
            f.Address="0x20000000";Check(lib.Issue(p,f)!="","reject out-of-bank BIN");
            f.Address="0x0800QQQQ";Check(lib.Issue(p,f)!="","reject malformed BIN address");
            f.Address="8002000";
            Check(Commander.Script(p,f,lib.Address(p,f))=="r\r\nh\r\nLoadFile image.bin 0x08002000\r\nr\r\ng\r\nExit\r\n","BIN command sequence");
            p.Run=false;
            Check(Commander.Script(p,g,"")=="r\r\nh\r\nLoadFile image.hex\r\nr\r\nh\r\nExit\r\n","HEX without address, no run");
            p.Port="JTAG";
            Check(Commander.Arguments(p,f,"123456789").Contains("-If JTAG -Speed 4000 -JTAGConf -1,-1"),"JTAG parameters");
            Throws(()=>Commander.Arguments(p,f,"1 -commandfile ..."),"invalid probe");
            var bad=p.Clone();bad.Chip="ABC\"\nexit";Throws(()=>Commander.Arguments(bad,f,"1234567"),"invalid model");
            var s=new Session{Plan=p};
            store.Save(p);Disk.Save(store.SessionPath,s);
            var snap=Disk.Read<Session>(store.SessionPath);snap.Check();
            Check(snap.Plan.Items[1].Name==g.Name && snap.Plan.Items[0].Address=="8002000","persist ordered workflow");
            int broken;var second=p.Clone();second.Id=Guid.NewGuid().ToString("N");second.Name="另一流程";second.Separate=true;store.Save(second);
            Check(store.All(out broken).Count==2 && broken==0,"multiple saved flows");
            var package=Path.Combine(root,"甲.xflow");store.Export(p,package);
            var store2=new Store(Path.Combine(root,"store2"));
            var unpacked=store2.Import(package);
            Check(unpacked.Id=="" && unpacked.Items[0].Hash==f.Hash && unpacked.Items[1].Hash==g.Hash,"portable flow round-trip");
            store2.CheckFile(f);
            var draft=new Session{Plan=unpacked,Dirty=true};
            var untouched=new Session{LegacyEdit=true};untouched.Check();
            Check(!untouched.Dirty && untouched.Plan.Id=="","ignore blank legacy workspace with default settings");
            store2.Persist(draft);
            string firstId=draft.Plan.Id;
            Check(!draft.Dirty && store2.All(out broken).Single().Plan.Name==p.Name,"new edit creates one workflow");
            var recovered=Disk.Read<Session>(store2.SessionPath);recovered.Check();
            Check(recovered.Dirty && recovered.Plan.Id==firstId,"interrupted commit retains the intended ID");
            store2.Persist(recovered);
            Check(store2.All(out broken).Count==1 && !recovered.Dirty,"recovery replay is idempotent");
            using(var blocked=File.Open(store2.FlowPath(firstId),FileMode.Open,FileAccess.Read,FileShare.Read)){
                recovered.Plan.Speed=1000;recovered.Dirty=true;
                Throws(()=>store2.Persist(recovered),"report a locked workflow instead of losing an edit");
                Check(recovered.Dirty && Disk.Read<Plan>(store2.FlowPath(firstId)).Speed==4000,"keep previous version until replacement succeeds");
            }
            recovered=Disk.Read<Session>(store2.SessionPath);recovered.Check();
            store2.Persist(recovered);
            Check(store2.All(out broken).Single().Plan.Speed==1000,"pending edit recovered after releasing file lock");
            store2.Persist(recovered);
            Check(!Disk.Read<Session>(store2.SessionPath).Dirty,"clean exit clears pending edit");
            string baseline=File.ReadAllText(store2.SessionPath);
            File.WriteAllText(store2.SessionPath,baseline.Replace("<Index>","<Dirty>true</Dirty><Index>"));
            var migrated=Disk.Read<Session>(store2.SessionPath);migrated.Check();
            migrated.Plan.Speed=500;
            store2.Persist(migrated);
            Check(migrated.Plan.Id!=firstId && migrated.Plan.Name==p.Name+" (2)" && store2.All(out broken).Count==2 &&
                Disk.Read<Plan>(store2.FlowPath(firstId)).Speed==1000,"legacy edits become a copy without overwriting the original");
            Check(store2.UniqueName(p.Name.ToLowerInvariant())==p.Name.ToLowerInvariant()+" (3)","case insensitive name collisions");
            string longName=store2.UniqueName(new string('a',59)+"\U0001F642");
            Check(Plan.ValidName(longName) && longName.Length==59,"truncate without splitting a surrogate pair");
            Check(store2.Remove(migrated,firstId)==migrated && !File.Exists(store2.FlowPath(firstId)),"deleting another workflow keeps active session");
            using(var blocked=File.Open(store2.FlowPath(migrated.Plan.Id),FileMode.Open,FileAccess.Read,FileShare.Read)){
                Throws(()=>store2.Remove(migrated,migrated.Plan.Id),"report a blocked deletion");
                Check(Disk.Read<Session>(store2.SessionPath).Plan.Id==migrated.Plan.Id,"failed deletion restores session");
            }
            var lockedFile=File.Open(store.SessionPath,FileMode.Open,FileAccess.Read,FileShare.Read);
            var release=new Thread(()=>{Thread.Sleep(90);lockedFile.Dispose();});
            release.Start();Disk.Save(store.SessionPath,s);release.Join();
            Check(Disk.Read<Session>(store.SessionPath).Plan.Name==p.Name,"retry transient lock without removing old session");
            s.Start();Throws(()=>s.Start(),"no double start");
            Disk.Save(store.SessionPath,s);
            var crash=Disk.Read<Session>(store.SessionPath);crash.Check();
            Check(crash.State==Phase.Failed && crash.Index==0,"interrupted write cannot advance");
            s.Finish(false,"failure");Check(s.Index==0 && s.State==Phase.Failed,"failure stays on same chip");
            s.Start();s.Finish(true,"");
            Check(s.State==Phase.Swap && s.Index==1 && s.Current==g,"successful write waits for chip swap");
            Disk.Save(store.SessionPath,s);
            s=Disk.Read<Session>(store.SessionPath);s.Check();
            Check(s.State==Phase.Swap && s.Index==1,"restore waiting without auto-start");
            string xml=File.ReadAllText(store.SessionPath);
            Check(!xml.Contains("<Practice>"),"new sessions omit the retired flag");
            string old=xml.Replace("<Index>", "<Practice>true</Practice><Index>");
            foreach(var state in new[]{"Swap","Writing","Failed","Completed"}){
                string legacy=old.Replace("<State>Swap</State>","<State>"+state+"</State>");
                if(state=="Completed")legacy=legacy.Replace("<Index>1</Index>","<Index>2</Index>");
                File.WriteAllText(store.SessionPath,legacy);
                var upgraded=Disk.Read<Session>(store.SessionPath);upgraded.Check();
                Check(upgraded.State==Phase.Idle && upgraded.Index==0 && upgraded.Selected==0 && upgraded.Current.Hash==f.Hash &&
                    upgraded.Plan.Name==p.Name && upgraded.Plan.Items.Count==2 && upgraded.Serial=="","discard non-hardware progress at "+state);
            }
            File.WriteAllText(store.SessionPath,old.Replace("<Practice>true","<Practice>false"));
            var real=Disk.Read<Session>(store.SessionPath);real.Check();
            Check(real.State==Phase.Swap && real.Index==1 && real.Current.Hash==g.Hash,"preserve real v1.0.0 batch position");
            Check(new Library().Issue(p,f)!="","require device data before flashing");
            s.Start();s.Finish(true,"");Check(s.State==Phase.Completed && s.Index==2,"batch complete");
            Throws(()=>s.Start(),"no implicit repeat");
            s.Reset();Check(s.State==Phase.Idle && s.Index==0,"reuse without stale progress");
            string good="J-Link Commander will now exit on Error\r\nJ-Link>LoadFile image.bin 0x08002000\r\nDownloading file [image.bin]...\r\nJ-Link: Flash download: Bank 0 skipped. Contents already match\r\nO.K.\r\nJ-Link>r\r\nJ-Link>g\r\nJ-Link>Exit\r\nScript processing completed.";
            Check(Commander.Interpret(new CmdResult{Output=good}).Ok,"valid success receipt");
            Check(!Commander.Interpret(new CmdResult{Output=good,Exit=-1}).Ok,"nonzero exit overrides receipt");
            Check(!Commander.Interpret(new CmdResult{Output=good.Replace("O.K.","")}).Ok,"missing receipt");
            Check(!Commander.Interpret(new CmdResult{Output=good.Replace("O.K.","Error: verification failed\nO.K.")}).Ok,"verify error overrides receipt");
            Check(!Commander.Interpret(new CmdResult{Output=good,TimedOut=true}).Ok,"timeout");
            Check(!Commander.Interpret(new CmdResult{Output="O.K.\nJ-Link>Exit\nScript processing completed."}).Ok,"unrelated OK");
            if(args.Length==1){
                // Copy the explicitly named, in-tree test double to a new private directory.
                var stub=Path.Combine(root,"JLink.exe");
                if(Path.GetFileName(args[0])!="StubCommander.exe")throw new InvalidOperationException();
                File.Copy(args[0],stub);
                var offline=new Library{Path=stub,Devices=lib.Devices};
                Check(commander.Run(offline,p,f,"123456789",30).Ok,"subprocess and staged BIN with local Commander test double");
                Check(!commander.Run(offline,p,g,"123456789",30).Ok,"subprocess failure stays failed");
                Throws(()=>commander.Run(offline,p,g,"987654321",30),"pinned serial mismatch stops prior to write");
            }
            File.WriteAllBytes(store.Blob(f),new byte[]{2,3,5});
            Throws(()=>store.CheckFile(f),"corrupted snapshot not accepted");
            Throws(()=>store.Export(p,package),"failed export preserves old package");
            store2.Import(package);
            Check(!Directory.EnumerateDirectories(store.Work).Any(),"clean Commander workspace");
            Console.WriteLine("SUCCESS: "+count+" checks. No target connection or write requested.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{
            if(Path.GetDirectoryName(root).TrimEnd('\\')==Path.GetTempPath().TrimEnd('\\') && Path.GetFileName(root).StartsWith("ChipFlow-Test-"))Directory.Delete(root,true);
        }
    }
}
