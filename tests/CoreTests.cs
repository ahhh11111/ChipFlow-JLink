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
    static void CycleChecks(Plan original,Store store){
        var plan=original.Clone();
        var legacy=new Session{Plan=plan};
        using(var bytes=new MemoryStream()){
            Disk.Write(bytes,legacy);
            string xml=Encoding.UTF8.GetString(bytes.ToArray()).Replace("<Cycles>1</Cycles>","").Replace("<Cycle>1</Cycle>","");
            using(var input=new MemoryStream(Encoding.UTF8.GetBytes(xml)))legacy=Disk.Read<Session>(input);
        }
        legacy.Check();
        Check(legacy.Cycle==1 && legacy.Plan.Cycles==1 && legacy.Total==2,"existing workflows and sessions default to one cycle");
        plan.Cycles=0;Throws(()=>plan.Check(false),"zero cycles rejected");
        plan.Cycles=Plan.MaxCycles+1;Throws(()=>plan.Check(false),"cycle limit enforced on imported workflows");
        plan.Cycles=Plan.MaxCycles;plan.Check(false);
        var many=new Session{Plan=plan};
        Check(many.Total==2*Plan.MaxCycles && many.Done==0,"cycle count does not duplicate firmware rows");
        plan.Cycles=3;
        var batch=new Session{Plan=plan};
        bool ordered=true;
        for(int k=0;k<6;k++){
            batch.Check();
            ordered&=batch.Current==plan.Items[k%2] && batch.Cycle==1+k/2 && batch.Done==k && batch.HasNext==(k!=5);
            batch.Start();
            if(k==2){
                batch.Finish(false,"failure");batch.Check();
                Check(batch.Index==0 && batch.Cycle==2 && batch.Done==2 && batch.State==Phase.Failed,"failure does not advance the cycle or chip");
                batch.Start();
            }
            batch.Finish(true,"");
            if(k<5)ordered&=batch.State==Phase.Swap && batch.PreviousChip==1+k%2;
            if(k==1){
                Disk.Save(store.SessionPath,batch);
                var resumed=Disk.Read<Session>(store.SessionPath);resumed.Check();
                Check(resumed.Index==0 && resumed.Cycle==2 && resumed.Total==6 && resumed.Done==2 && resumed.State==Phase.Swap,
                    "restart at a cycle boundary restores the next chip without writing");
            }
        }
        batch.Check();
        Check(ordered && batch.State==Phase.Completed && batch.Done==6 && batch.Total==6,"three full cycles in order with a swap between every chip");
        batch.Reset();
        Check(batch.First==0 && batch.Cycle==1 && batch.Done==0 && batch.Total==6,"reset keeps configured cycles");
        batch.Start(1);batch.Finish(true,"");batch.Check();
        Check(batch.First==1 && batch.Index==1 && batch.Cycle==2 && batch.Done==1 && batch.Total==3 && batch.PreviousChip==2,
            "custom range repeats from the requested row");
        batch.Start();batch.Finish(true,"");batch.Start();batch.Finish(true,"");batch.Check();
        Check(batch.State==Phase.Completed && batch.Done==3,"partial range stops after requested cycles");
        plan.Items.RemoveAt(1);plan.Cycles=2;
        var one=new Session{Plan=plan};one.Start();one.Finish(true,"");one.Check();
        Check(one.State==Phase.Swap && one.Current==plan.Items[0] && one.PreviousChip==1 && one.Done==1 && !one.HasNext,"one-row cycle still waits for a new chip");
        one.Start();one.Finish(true,"");one.Check();
        Check(one.Done==2 && one.Cycle==2 && one.State==Phase.Completed,"single-row loop ends exactly once");
        Throws(()=>new Session{Plan=plan,Cycle=0}.Check(),"invalid active cycle rejected");
        Throws(()=>new Session{Plan=plan,Cycle=3,State=Phase.Swap}.Check(),"out of range cycle rejected");
        Throws(()=>new Session{Plan=plan,Cycle=1,State=Phase.Completed,Index=1}.Check(),"early loop completion rejected");
        var package=Path.Combine(store.Root,"cycles.xflow");store.Export(plan,package);
        Check(store.Import(package).Cycles==2,"cycling survives workflow package round trip");
        plan.RepeatForever=true;
        var forever=new Session{Plan=plan,Cycle=Int32.MaxValue,State=Phase.Swap};
        forever.Check();forever.Start();forever.Finish(true,"");forever.Check();
        Check(forever.Cycle==(long)Int32.MaxValue+1 && forever.Done==Int32.MaxValue && forever.HasNext &&
            !forever.Total.HasValue && forever.State==Phase.Swap,"infinite loop uses 64-bit progress with no finite stop");
        forever.Start();forever.Finish(false,"failed");store.Persist(forever);
        var restored=Disk.Read<Session>(store.SessionPath);restored.Check();
        Check(restored.Plan.RepeatForever && restored.State==Phase.Failed && restored.HasNext &&
            restored.Done==Int32.MaxValue && restored.Cycle==forever.Cycle,"infinite loop retains failed position after restart");
        Throws(()=>new Session{Plan=plan,Cycle=2,State=Phase.Completed,Index=1}.Check(),"continuous mode cannot have a finite completion");
        store.Export(plan,package);var imported=store.Import(package);
        Check(imported.RepeatForever && imported.Cycles==2,"infinite setting and previous cycle count round-trip in package");
        forever.Reset();forever.Start();forever.Finish(true,"");
        Check(forever.Cycle==2 && forever.Done==1 && forever.State==Phase.Swap && forever.HasNext,"single-row infinite still requires the next physical swap");
    }
    static void SwapChecks(Plan plan){
        var partial=new Session{Plan=plan.Clone()};
        partial.Start(1);
        Check(partial.First==1 && partial.Index==1 && partial.Selected==1 && partial.Done==0 && partial.Total==1,
            "middle start excludes skipped chips from progress");
        Throws(()=>partial.Start(0),"cannot change starting chip in flight");
        partial.Finish(false,"failed");partial.Check();
        Check(partial.First==1 && partial.Index==1 && partial.Done==0,"partial retry keeps start position");
        partial.Start();partial.Finish(true,"");partial.Check();
        Check(partial.State==Phase.Completed && partial.Done==1,"partial range ends at last chip");
        partial.Reset();Check(partial.First==0 && partial.Done==0 && partial.Total==2,"reset removes skipped range");
        Throws(()=>partial.Start(-1),"negative starting row");
        Throws(()=>partial.Start(2),"out of range starting row");
        Throws(()=>new Session{Plan=plan,Index=1,First=1,State=Phase.Swap}.Check(),"corrupt swap cursor rejected");
        const string data="J-Link>ShowHWStatus\r\nConnecting to J-Link ...O.K.\r\nS/N: 123456789\r\nVTref=3.310V\r\nVTref=0.000V\r\nITarget=0mA\r\nJ-Link>Exit\r\n\r\nScript processing completed.\r\n";
        Func<string,int> read=text=>ProbeVoltage.Parse(new CmdResult{Output=text},"123456789");
        Check(read(data)==0 && read(data.Replace("0.000V","3.301V"))==3301,"status sample overrides banner voltage");
        Throws(()=>read(data.Replace("123456789","123456788")),"foreign probe cannot signal disconnect");
        Throws(()=>read(data.Replace("0.000V","n/a")),"broken voltage is never power off");
        Throws(()=>read(data.Replace("VTref=0.000V\r\nITarget=0mA\r\n","")),"banner alone cannot stand in for a hardware sample");
        Throws(()=>read(data.Replace("0.000V","7.530V")),"reject impossible voltage");
        Throws(()=>read(data.Replace("Script processing completed.","")),"reject incomplete hardware query");
        Throws(()=>read(data.Replace("ITarget","Error: disconnected\nITarget")),"reject USB error with zero reading");
        Throws(()=>ProbeVoltage.Parse(new CmdResult{Exit=1,Output=data},"123456789"),"ignore nonzero process exit during detection");
        Throws(()=>ProbeVoltage.Parse(new CmdResult{TimedOut=true,Output=data},"123456789"),"detection timeout never advances");
        var d=new SwapDetector();
        bool triggered=false;
        for(int i=0;i<15;i++)triggered|=d.Observe(3300,i*200);
        Check(!triggered && !d.Detached,"old target continuously powered cannot advance");
        d.Observe(0,3050);d.Observe(0,3300);d.Observe(3300,3490);
        Check(!d.Detached,"brief drop rejected");
        d.Observe(0,3600);d.Observe(40,3820);d.Observe(0,4050);
        Check(d.Detached && !d.Triggered && !d.Stabilizing,"sustained disconnect accepted");
        d.Observe(1800,4300);d.Observe(1820,4650);d.Observe(0,4900);
        Check(!d.Stabilizing,"contact bounce resets settling interval");
        d.Observe(1900,5100);d.Observe(2100,5350);d.Observe(2400,5650);d.Observe(2750,5900);
        Check(!d.Observe(3300,6200),"ramp is not stable power");
        Check(!d.Observe(3310,6500) && !d.Observe(3290,6800) && !d.Observe(3300,7099) && d.Observe(3300,7100),"one stable insertion triggers at the time boundary");
        Check(!d.Observe(3300,7450) && !d.Observe(0,7800),"detector cannot trigger twice");
        var gap=new SwapDetector();gap.Observe(0,1);
        Throws(()=>gap.Observe(0,2500),"stale readings cannot bridge sleep");
        Check(SwapDetector.Powered(1800,0) && !SwapDetector.Powered(200,0) && !SwapDetector.Powered(1800,3300),"pre-write voltage guard");
    }
    static void CheckClockAndRecovery(){
        var plan=new Plan{Id=Guid.NewGuid().ToString("N"),AutoSpeed=true};
        var prefs=new Preferences();
        const string serial="123456789",model="STM32F103C8";
        var cortex=new DeviceInfo{Core="Cortex-M3"};
        Check(SwdClock.Supported(plan,cortex) && !SwdClock.Supported(new Plan{Port="JTAG"},cortex) &&
            !SwdClock.Supported(plan,null) && !SwdClock.Supported(plan,new DeviceInfo{Core="Cortex-A9"}),"speed sweep restricted to known SWD Cortex-M models");
        Check(SwdClock.Lower(4000)==2000 && SwdClock.Lower(15000)==12000 && SwdClock.Lower(100)==0,"automatic retries use adjacent tested speeds");
        ClockRecord.Set(prefs,plan,serial,model,2000);
        Check(ClockRecord.Find(prefs,plan,serial,model)==2000 && ClockRecord.Find(prefs,plan,"12",model)==0 &&
            ClockRecord.Find(prefs,plan,serial,"STM32F407VG")==0 && ClockRecord.Find(prefs,new Plan(),serial,model)==0,
            "automatic rate is isolated by workflow, probe and part number");
        ClockRecord.Set(prefs,plan,serial,model,1500,500);
        Check(ClockRecord.FindConnection(prefs,plan,serial,model)==500 &&
            ClockRecord.FindConnection(prefs,plan,"12",model)==1000,"successful attachment rate persisted independently");
        Throws(()=>SwdClock.Sweep(50000),"attach clock limited to conservative range");
        Check(prefs.Clocks.Count==1 && prefs.Clocks[0].Khz==1500,"relearning replaces only the same key");
        ClockRecord.Set(prefs,plan,serial,model,0);
        Check(ClockRecord.Find(prefs,plan,serial,model)==0,"manual reset forgets the selected speed");
        const string verify="J-Link>VerifyBin reference.bin 0xE000ED00\n";
        string header="S/N: "+serial+"\nCPUID register: 0x410FC231\nE000ED00 = 410FC231\n";
        byte[] reference=BitConverter.GetBytes(0x410FC231u);
        Func<int,string> step=khz=>"J-Link>Speed "+khz+"\nSelecting "+khz+" kHz as target interface speed\n";
        string good=String.Concat(Enumerable.Repeat(verify+"Verify successful.\n",SwdClock.Checks));
        string end="Script processing completed.\n";
        string mismatch=verify+"ERROR: Verify failed.\n"+end;
        string sample=header+String.Concat(Plan.Speeds.TakeWhile(k=>k<4000).Select(k=>step(k)+good))+step(4000)+mismatch;
        Func<string,int> select=text=>SwdClock.Select(new CmdResult{Output=text,Exit=1},serial,reference);
        Check(select(sample)==2000 && select(header+step(100)+mismatch)==0,"first mismatch stops calibration at the last complete rate");
        Check(select(sample.Replace("Verify successful.","O.K."))==0 && select(sample.Replace("Speed 2000","Speed 4000"))==0 &&
            select(sample.Replace(end,""))==0 && select(sample.Replace("Verify failed","Connection lost"))==0,
            "incomplete, reordered, interrupted or disconnected sweeps fail closed");
        Check(select(sample.Replace(serial,"7777"))==0 && select(sample.Replace("410FC231","410FC232"))==0 &&
            select(sample.Replace("E000ED00 = 410FC231","E000ED00 = 00000000"))==0 &&
            SwdClock.Select(new CmdResult{Output=sample,Exit=1,TimedOut=true},serial,reference)==0,
            "reject changed probe, bad CPUID, bad reference and timeout");
        string all=header+String.Concat(Plan.Speeds.Select(k=>step(k)+good))+step(SwdClock.AttachKhz)+"J-Link>Exit\n"+end;
        Check(SwdClock.Select(new CmdResult{Output=all},serial,reference)==Plan.Speeds.Last(),"successful full sweep selects highest complete clock");
        string checkedLoad=header+step(2000)+String.Concat(Enumerable.Repeat(verify+"Verify successful.\n",SwdClock.GuardChecks))+
            "J-Link>LoadFile image.bin\nDownloading file image.bin\nO.K.\nJ-Link>Exit\n"+end;
        Check(SwdClock.GuardConfirmed(checkedLoad,2000) && !SwdClock.GuardConfirmed(checkedLoad,1000) &&
            !SwdClock.GuardConfirmed(checkedLoad.Replace("Verify successful.","O.K."),2000) &&
            !SwdClock.GuardConfirmed(checkedLoad.Replace("J-Link>LoadFile","J-Link>Exit"),2000),
            "guard requires eight individual matches at the requested speed before LoadFile");
        var guard=Commander.Interpret(new CmdResult{Output=mismatch,Exit=1});
        Check(guard.GuardFailed && guard.CanRetry && !guard.Ok && !Commander.Interpret(new CmdResult{Output="Device locked\n"+mismatch,Exit=1}).CanRetry,
            "explicit read mismatch is retryable only without protection errors");
        Check(!Commander.Interpret(new CmdResult{Output="J-Link>LoadFile image.hex\n"+mismatch,Exit=1}).CanRetry &&
            !Commander.Interpret(new CmdResult{Output=header+good+"J-Link>Exit\n"+end}).Ok,
            "register checks cannot count as firmware success or authorize an ambiguous second write");
        Check(!SwdClock.Sweep().Contains("LoadFile") && SwdClock.Sweep().Contains("Speed 2000\r\n") &&
            SwdClock.Sweep().Split(new[]{"VerifyBin "},StringSplitOptions.None).Length==1+SwdClock.Checks*Plan.Speeds.Length,
            "calibration is read-only and tests every rate including 2000 kHz");
        Check(ProbeVoltage.ReportsReset("TCK=0 TRES=0, TDI=1") && !ProbeVoltage.ReportsReset("TRES=0\nnRESET = 1") &&
            !ProbeVoltage.ReportsReset("TCK=0"),"reset uses the latest explicit reset sample only");
        var recover=Commander.Interpret(new CmdResult{Exit=1,Output="DAP initialized successfully\nFound SW-DP\n"+
            "Invalid implementer code read from CPUIDVal[31:24] = 0x00\nCould not find core in Coresight setup\n"+end});
        Check(recover.CoreNotReady && recover.Message==L.CoreNotReady && recover.CanRetry && recover.BeforeDownload,
            "SW-DP with invalid CPUID requires reset recovery at the same speed");
        recover.SupplyMv=3300;
        var gate=new RetryGate(recover,1);
        Check(!gate.Observe(3300,true,0) && !gate.Observe(3300,true,900) && !gate.Observe(3310,false,1700) &&
            !gate.Observe(3305,false,2900) && !gate.Observe(3305,false,3950) && !gate.Observe(3300,false,5100) &&
            gate.Observe(3300,false,5250),"core recovery waits for both the delay and sustained reset release");
        var held=new RetryGate(recover,1);
        for(int i=0;i<SwapDetector.MaxResetMs;i+=1000)held.Observe(3300,true,i);
        Throws(()=>held.Observe(3300,true,SwapDetector.MaxResetMs),"stuck reset aborts retry");
        Throws(()=>new RetryGate(recover,1).Observe(0,true,1),"power loss cancels reset recovery");
        Throws(()=>new RetryGate(recover,1).Observe(3300,false,1600),"sampling gap cancels reset recovery");
        var detector=new SwapDetector();
        detector.Observe(0,0);detector.Observe(0,250);detector.Observe(0,550);
        Check(!detector.Observe(3300,900,true) && detector.WaitingReset && !detector.Observe(3300,1800,true) &&
            !detector.Observe(3300,2100) && !detector.Observe(3300,3100) && !detector.Observe(3300,4100) &&
            !detector.Observe(3300,5100) && detector.Observe(3300,5600) && !detector.Observe(3300,5800),
            "swap detector waits through reset and fires only once after recovery");
    }
    static int Main(string[] args){
        var root=Path.Combine(Path.GetTempPath(),"ChipFlow-Test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            CheckClockAndRecovery();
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
            CycleChecks(p,store);
            SwapChecks(p);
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
            const string warning="WARNING: This probe does not handle I/D-cache correctly. Proper debugging functionality cannot be guaranteed if cache is enabled\n";
            const string connect="Error occurred: Could not connect to the target device.\nScript processing completed.\n";
            Func<string,Result> failure=output=>Commander.Interpret(new CmdResult{Output=output,Exit=1});
            var same=Commander.Interpret(new CmdResult{Output=warning+good});
            Check(same.Ok && same.Message==L.AlreadyMatches && !same.CanRetry && same.Raw.Contains(warning),"cache warning plus identical contents is successful, warning retained");
            var programmed=good.Replace("skipped. Contents already match","1 range affected\nJ-Link: Flash download: Program & Verify speed: 500 KB/s");
            Check(Commander.Interpret(new CmdResult{Output=warning+programmed}).Message==L.WriteSuccess,"cache warning plus Program & Verify is a successful write");
            Check(!Commander.Interpret(new CmdResult{Output=warning+"WARNING: Cannot program device\n"+good}).Ok,"independent failure remains fatal beside a cache warning");
            Check(!Commander.Interpret(new CmdResult{Output=warning+good.Replace("O.K.","Not O.K.")}).Ok,"only standalone OK is a receipt");
            Check(!Commander.Interpret(new CmdResult{Output=good.Replace("O.K.","").Replace("Downloading file","O.K.\nDownloading file")}).Ok,"a receipt before the download is unrelated");
            Check(!failure(connect.Replace("Script processing completed.","")).CanRetry,"truncated failing script cannot trigger a retry");
            Check(!Commander.Interpret(new CmdResult{Output=warning+good.Replace("Script processing completed.","")}).Ok,"no success without exit receipt");
            Check(failure(connect).CanRetry && failure(connect).Message==L.LinkFailed,"target connect failure allows automatic retry");
            Check(!failure("VTref=0.000V\n"+connect).CanRetry && !failure("Device locked\n"+connect).CanRetry,"no retry with lost power or locked device");
            Check(!failure(programmed+"\n"+connect).CanRetry,"post-write failure never retries a successful LoadFile");
            string rejected=good.Replace("O.K.","Error: verification failed");
            Check(failure(rejected).CanRetry && failure(rejected).Message==L.VerifyFailed,"explicit verification failure allows supervised retry");
            Check(!failure("Flash protected\n"+rejected).CanRetry && !failure(good.Replace("O.K.","")).CanRetry &&
                !Commander.Interpret(new CmdResult{Output=connect,Exit=1,TimedOut=true}).CanRetry,"protected, ambiguous and timed out commands never retry");
            var swdPlan=new Plan{Speed=4000};
            Check(RetryPolicy.Speed(swdPlan,0)==4000 && RetryPolicy.Speed(swdPlan,1)==2000 && RetryPolicy.Speed(swdPlan,2)==1000,
                "4000 kHz retries at 2000 before 1000");
            Check(RetryPolicy.Speed(new Plan{Speed=8000},1)==4000 && RetryPolicy.Speed(new Plan{Speed=8000},2)==2000,
                "higher SWD clocks use both fallback tiers");
            Check(Plan.Speeds.All(start=>{
                var probe=new Plan{Speed=start};
                for(int attempt=1;attempt<=RetryPolicy.Limit;attempt++){
                    int prior=RetryPolicy.Speed(probe,attempt-1),next=RetryPolicy.Speed(probe,attempt);
                    if(!Plan.Speeds.Contains(next) || (prior>100?next>=prior:next!=100))return false;
                }
                return probe.Speed==start;
            }),"all SWD clocks drop strictly to a supported speed until the minimum, without mutating the plan");
            Check(Plan.Speeds.All(start=>RetryPolicy.Speed(new Plan{Speed=start,Port="JTAG"},2)==start),"all JTAG speeds unchanged by retries");
            Check(failure(connect).BeforeDownload && !failure(rejected).BeforeDownload &&
                RetryPolicy.DelaySeconds(1,true)==1 && RetryPolicy.DelaySeconds(2,true)==2 &&
                RetryPolicy.DelaySeconds(1,false)==2 && RetryPolicy.DelaySeconds(2,false)==3,
                "shorter countdown only for a proven pre-download connection failure");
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
                Throws(()=>commander.Run(offline,p,f,"123456789",30,1800),"changed voltage stops staged write");
                Check(!File.Exists(Path.Combine(root,"writes.txt")),"voltage guard runs before LoadFile");
                Check(commander.Run(offline,p,f,"123456789",30,3300).Ok,"subprocess and staged BIN with local Commander test double");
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
