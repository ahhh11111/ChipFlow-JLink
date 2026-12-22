using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ChipFlow {
 public partial class MainShell {
    static string shots, binDir, initialLanguage;
    static string ExampleName {get{return initialLanguage=="en" ? "Controller assembly" : "控制板 · 整机套件";}}
    static string BackupName {get{return initialLanguage=="en" ? "Backup workflow" : "备用流程";}}
    static int rc=1;
    [STAThread] public static int Main(string[] args){
        binDir=Path.GetFullPath(args[0]);
        initialLanguage=args.Length>1 && args[1]=="en"?"en":"zh-CN";
        shots=Path.Combine(binDir,"screenshots",initialLanguage);
        Directory.CreateDirectory(shots);
        try{
            var path=Path.Combine(shots,"ViewTest-"+Guid.NewGuid().ToString("N"));
            var app=new Application();LoadStyles(app);
            var files=new Store(path);
            if(initialLanguage=="en")Disk.Save(files.PrefsPath,new Preferences{Language="en"});
            var ui=new MainShell(files);
            ui.WindowStartupLocation=WindowStartupLocation.Manual;ui.Left=-16000;ui.Top=-16000;
            ui.ShowActivated=false;ui.ShowInTaskbar=false;
            app.DispatcherUnhandledException+=(s,e)=>{Console.Error.WriteLine(e.Exception);rc=1;e.Handled=true;app.Shutdown();};
            ui.ContentRendered+=ui.TestWindow;
            app.Run(ui);
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        return rc;
    }
    void Snap(string name){
        root.UpdateLayout();
        double factor=name=="ready" || name=="empty"?1.5:1.0;
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth*factor),(int)Math.Ceiling(root.ActualHeight*factor),96*factor,96*factor,PixelFormats.Pbgra32);
        bmp.Render(root);
        if(name=="ready" || name=="small"){
            int w=bmp.PixelWidth,h=bmp.PixelHeight;
            var pixels=new byte[4*w*h];
            bmp.CopyPixels(pixels,4*w,0);
            Func<int,int,bool> framed=(x,y)=>{
                int start=4*(y*w+x);
                return pixels[start+3]>200 && pixels[start+2]<195 && pixels[start+1]<210;
            };
            Require(framed(0,h/2) && framed(w-1,h/2) && framed(w/2,0) && framed(w/2,h-1),"visible outline on all four edges at "+name+" size");
        }
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(Path.Combine(shots,name+".png")))encoder.Save(stream);
    }
    static void Require(bool pass,string label){
        if(!pass)throw new Exception("FAIL: "+label);Console.WriteLine("PASS "+label);
    }
    async Task WaitUntil(Func<bool> done){
        for(int i=0;!done();i++){if(i>350)throw new Exception("Window test timed out. "+S.State+" #"+S.Index+" "+statusTitle.Text+" "+latest.Text);await Task.Delay(60);}
        await Task.Delay(120);
    }
    void Press(Button b){if(!b.IsEnabled)throw new Exception("disabled button");b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    Button LastAction(int index=-1){
        var frame=(Border)cover.Children[0];var col=(Grid)frame.Child;
        var actions=(StackPanel)col.Children[col.Children.Count-1];return (Button)actions.Children[index<0?actions.Children.Count-1:index];
    }
    void CheckModelFrame(string size){
        var original=device.BorderBrush;
        device.BorderBrush=B(Teal);
        root.UpdateLayout();
        Require(device.ActualHeight<=config.RowDefinitions[Grid.GetRow(device)].ActualHeight+0.01,
            "model field fits its row at "+size+" size");
        var origin=device.TranslatePoint(new Point(),root);
        double x=origin.X,y=origin.Y,w=device.ActualWidth,h=device.ActualHeight;
        foreach(double scale in new[]{1.0,1.25,1.5,2.0}){
            var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth*scale),(int)Math.Ceiling(root.ActualHeight*scale),
                96*scale,96*scale,PixelFormats.Pbgra32);
            bmp.Render(root);
            Func<double,double,bool> edge=(u,v)=>{
                byte[] pixel=new byte[4*5*5];
                bmp.CopyPixels(new Int32Rect((int)(u*scale)-2,(int)(v*scale)-2,5,5),pixel,20,0);
                for(int k=0;k<pixel.Length;k+=4)if(pixel[k+1]-pixel[k+2]>28 && pixel[k+3]>200)return true;
                return false;
            };
            Require(edge(x+w/2,y) && edge(x+w/2,y+h) && edge(x,y+h/2) && edge(x+w,y+h/2),
                "all four model field edges visible "+size+" "+(int)(scale*100)+"%");
        }
        Snap("model-"+size);
        device.BorderBrush=original;
    }
    async Task CheckCycles(){
        string off=Path.Combine(store.Root,"power-off"),log=Path.Combine(store.Root,"writes.txt");
        int baseline=File.ReadAllLines(log).Length;
        Require(P.Cycles==1 && !cycleMinus.IsEnabled && cycleInput.Text=="1","default cycle control");
        Press(cyclePlus);
        Require(P.Cycles==2 && S.Total==12 && Disk.Read<Plan>(store.FlowPath(P.Id)).Cycles==2,"cycle stepper edits current workflow");
        cycleInput.Text="9999";root.UpdateLayout();
        Require(P.Cycles==Plan.MaxCycles && !cyclePlus.IsEnabled && S.Total==59994,"direct cycle entry and upper bound");
        Snap("max-cycles");
        cycleInput.Text="0";
        Require(P.Cycles==Plan.MaxCycles && cycleInput.Text=="9999","invalid zero does not enter the workflow");
        cycleInput.Text="3";Press(cycleMinus);
        Press(L.English?chinese:english);
        Require(P.Cycles==2 && cycleInput.Text=="2" && cycleProgress.Visibility==On,"language switch preserves cycle count");
        Press(L.English?chinese:english);
        queue.SelectedIndex=4;Press(startHere);
        Require(S.Busy && !cycleInput.IsEnabled && !cycleMinus.IsEnabled && !cyclePlus.IsEnabled,"cycle controls locked during write");
        await WaitUntil(()=>Monitoring && S.Done==1);
        Require(S.Index==5 && S.Cycle==1 && S.Total==4 && !cycleInput.IsEnabled,"two-row range has four total writes");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>Monitoring && S.Done==2 && voltage.HasValue);
        Require(S.First==4 && S.Index==4 && S.Cycle==2 && statusTitle.Text==String.Format(L.WaitOff,6) &&
            statusNote.Text.Contains(P.Items[4].Name) && progressNumber.Text=="2" && progressTotal.Text=="/ 4","boundary asks for removal of last chip before returning to start");
        var checkpoint=Disk.Read<Session>(store.SessionPath);checkpoint.Check();
        Require(checkpoint.Cycle==2 && checkpoint.Done==2 && checkpoint.Index==4 && checkpoint.State==Phase.Swap,"resume checkpoint includes cycle and row");
        Snap("cycles");
        await Task.Delay(1050);
        Require((File.ReadAllLines(log).Length-baseline)==2 && S.Done==2,"old target cannot trigger the next cycle");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>Monitoring && S.Done==3);
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        string[] rows=File.ReadAllLines(log).Skip(baseline).ToArray();
        Require(rows.Length==4 && rows[0].Contains("image.bin") && rows[1].Contains("image.hex") &&
            rows[0]==rows[2] && rows[1]==rows[3] && !Monitoring && S.Total==4 && S.Done==4,"exact BIN HEX BIN HEX order and final stop");
        Snap("cycles-complete");Press(go);Press(autoSwitch);
        queue.SelectedIndex=5;Press(startHere);
        await WaitUntil(()=>S.State==Phase.Swap && go.IsEnabled);
        Require(S.Cycle==2 && S.Index==5 && S.Done==1 && !Monitoring && !cycleInput.IsEnabled &&
            (File.ReadAllLines(log).Length-baseline)==5,"manual mode requires swap at one-row boundary");
        Press(go);await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        Require((File.ReadAllLines(log).Length-baseline)==6 && S.Done==2,"manual cycle ends after explicit swap");
        Press(autoSwitch);Press(cycleMinus);
        Require(P.Cycles==1 && S.State==Phase.Idle && S.Cycle==1 && S.Done==0,"editing cycles clears previous completion");
    }
    string DisplayedSpeed(){
        root.UpdateLayout();
        return FindChild<TextBlock>(speed).Text;
    }
    async Task CheckAutomaticClock(){
        string sweeps=Path.Combine(store.Root,"sweeps.txt"),guards=Path.Combine(store.Root,"guards.txt"),
            log=Path.Combine(store.Root,"writes.txt"),off=Path.Combine(store.Root,"power-off");
        int before=File.ReadAllLines(log).Length;
        P.Speed=4000;Changed();
        cycleInput.Text="3";queue.SelectedIndex=5;Press(autoRate);
        Require(P.AutoSpeed && DisplayedSpeed()==L.RatePending && !File.Exists(sweeps),"automatic speed is opt-in on an existing manual workflow");
        Snap("auto");Press(startHere);
        await WaitUntil(()=>Monitoring && S.Done==1);
        Require(DisplayedSpeed()=="2000" && Disk.Read<Plan>(store.FlowPath(P.Id)).AutoSpeed && P.Speed==4000 &&
            ClockRecord.Find(Disk.Read<Preferences>(store.PrefsPath),P,S.Serial,P.Device(S.Picked))==2000 &&
            File.ReadAllLines(sweeps).Length==1 && File.ReadAllLines(guards).Single()=="Speed 2000" &&
            File.ReadAllLines(log).Length==before+1,"one read-only sweep picks 2000 before a single successful guarded write");
        Snap("auto-ready");
        File.WriteAllText(Path.Combine(store.Root,"missing-core"),"");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>Retrying && retrySeconds>=4);
        Require(S.Error==L.CoreNotReady && S.Done==1 && DisplayedSpeed()=="2000" &&
            File.ReadAllLines(log).Length==before+1,"after a swap a missing core triggers reset recovery without lowering SWD or writing");
        Snap("recover");
        await WaitUntil(()=>Monitoring && S.Done==2);
        Require(File.ReadAllLines(sweeps).Length==1 && File.ReadAllLines(guards).SequenceEqual(new[]{"Speed 2000","Speed 2000","Speed 2000"}) &&
            File.ReadAllLines(log).Length==before+2,"same model reuses measured speed across swaps and recovery, one write per chip");
        File.WriteAllText(Path.Combine(store.Root,"bad-clock"),"");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>Retrying);
        Require(S.Error==L.BadClock && DisplayedSpeed()=="1500" && SavedSpeed(S.Picked)==2000 &&
            File.ReadAllLines(log).Length==before+2,"readback mismatch prevents download, previous qualified speed kept until success");
        await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        Require(S.Done==3 && File.ReadAllLines(log).Length==before+3 && File.ReadAllLines(sweeps).Length==1 &&
            File.ReadAllLines(guards).Last()=="Speed 1500" && DisplayedSpeed()=="1500" &&
            ClockRecord.Find(Disk.Read<Preferences>(store.PrefsPath),P,S.Serial,P.Device(S.Picked))==1500,
            "only a verified retry replaces the automatic clock");
        Press(go);cycleInput.Text="1";queue.SelectedIndex=5;
        Press(autoRate);Press(autoRate);
        Require(DisplayedSpeed()==L.RatePending && SavedSpeed(S.Picked)==0,"enabling automatic speed again forces a new measurement");
        string weak=Path.Combine(store.Root,"weak-link");
        File.WriteAllText(weak,"");Press(startHere);
        await WaitUntil(()=>Retrying);
        Require(runningRate==0 && S.Done==0 && buffer.ToString().Contains(String.Format(L.AttachFallback,500)),
            "a real link failure during calibration reduces the connection rate only");
        await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        Require(DisplayedSpeed()=="2000" && ClockRecord.FindConnection(Disk.Read<Preferences>(store.PrefsPath),P,S.Serial,P.Device(S.Picked))==500 &&
            File.ReadAllLines(log).Length==before+4 && File.ReadAllLines(sweeps).Length==2,
            "learned 500 kHz connection with 2000 kHz download, one successful write");
        Press(go);queue.SelectedIndex=5;Press(startHere);
        await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        Require(retryNumber==0 && File.ReadAllLines(log).Length==before+5 && File.ReadAllLines(sweeps).Length==2 &&
            File.ReadAllLines(guards).Last()=="Speed 2000","reuse both connection and transfer speeds without a new sweep");
        File.Delete(weak);Press(go);
        Press(speed);var list=FindChild<ListBox>(cover);list.SelectedIndex=Array.IndexOf(Plan.Speeds,4000);Press(LastAction());
        Require(!P.AutoSpeed && P.Speed==4000 && DisplayedSpeed()=="4000","manual selection exits automatic speed mode");
    }
    async Task CheckSpeedReuse(){
        string lost=Path.Combine(store.Root,"fail-connect"),attempts=Path.Combine(store.Root,"attempts.txt"),
            off=Path.Combine(store.Root,"power-off");
        var otherId=Directory.GetFiles(store.Flows,"*.xml").Single(path=>path!=store.FlowPath(P.Id));
        var otherHash=Disk.Digest(otherId);
        int before=File.ReadAllLines(attempts).Length;
        Require(P.Speed==4000 && DisplayedSpeed()=="4000" && S.State==Phase.Idle,"speed reuse case starts at 4000 kHz");
        File.WriteAllText(lost,"1");Press(go);await WaitUntil(()=>Retrying);
        Require(DisplayedSpeed()=="2000" && retryNumber==1 && P.Speed==4000,"4000 kHz fallback appears in the actual speed field");
        await WaitUntil(()=>Monitoring && S.Index==1);
        Require(P.Speed==2000 && DisplayedSpeed()=="2000" && Disk.Read<Plan>(store.FlowPath(P.Id)).Speed==2000,
            "successful first retry becomes workflow clock while monitoring");
        Snap("retained");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>Monitoring && S.Index==2);
        var calls=File.ReadAllLines(attempts).Skip(before).ToArray();
        Require(calls.Length==3 && calls[0].Contains("-Speed 4000 ") && calls[1].Contains("-Speed 2000 ") &&
            calls[2].Contains("-Speed 2000 ") && calls[2].Contains("image.bin") && S.Done==2,
            "next firmware and different model immediately use the saved clock with zero extra attempts");
        Press(go);await WaitUntil(()=>!Monitoring && go.IsEnabled);EndRound();Press(LastAction());
        var restored=Disk.Read<Plan>(store.FlowPath(P.Id));ChangePlan(restored);
        Press(L.English?chinese:english);
        Require(DisplayedSpeed()=="2000" && P.Speed==2000 && Disk.Digest(otherId)==otherHash,
            "reopen and switch language preserve learned speed without affecting other workflows");
        Press(L.English?chinese:english);
        Press(speed);var list=FindChild<ListBox>(cover);list.SelectedIndex=Array.IndexOf(Plan.Speeds,4000);Press(LastAction());
        Require(P.Speed==4000 && DisplayedSpeed()=="4000" && Disk.Read<Plan>(store.FlowPath(P.Id)).Speed==4000,
            "manual speed selection overrides the learned value");
        File.WriteAllText(Path.Combine(store.Root,"fail-verify"),"");
        queue.SelectedIndex=5;Press(startHere);await WaitUntil(()=>Retrying);
        Require(retrySeconds==2 && DisplayedSpeed()=="2000","verification failure keeps longer safety countdown");
        await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        var checkpoint=Disk.Read<Session>(store.SessionPath);checkpoint.Check();
        Require(P.Speed==2000 && DisplayedSpeed()=="2000" && checkpoint.State==Phase.Completed &&
            checkpoint.Done==1 && checkpoint.Plan.Speed==2000 && Disk.Read<Plan>(store.FlowPath(P.Id)).Speed==2000,
            "lower speed saved on last chip without resetting completed progress");
        Press(go);
    }
    async Task CheckContinuousAndRetry(){
        string lost=Path.Combine(store.Root,"fail-connect"),attempts=Path.Combine(store.Root,"attempts.txt");
        string off=Path.Combine(store.Root,"power-off"),unknown=Path.Combine(store.Root,"uncertain");
        var identical=Path.Combine(store.Root,"unchanged");
        Func<int> calls=()=>File.ReadAllLines(attempts).Length;
        int before=calls();
        cycleInput.Text="9999";Press(cycleForever);root.UpdateLayout();
        Require(P.RepeatForever && P.Cycles==9999 && cycleInput.Visibility==Off && continuousLabel.IsVisible &&
            progressTotal.Text=="/ ∞" && Disk.Read<Plan>(store.FlowPath(P.Id)).RepeatForever,"infinite loop is explicit and saved separately from 9999");
        Press(L.English?chinese:english);
        Require(P.RepeatForever && continuousLabel.Text==L.InfiniteLabel && S.Total==null,"infinite switch survives language change");
        Press(L.English?chinese:english);
        Press(cycleForever);
        Require(!P.RepeatForever && cycleInput.Text=="9999" && S.Total==59994,"restore last finite cycle count");
        cycleInput.Text="1";Press(cycleForever);
        P.Speed=8000;Changed();
        queue.SelectedIndex=5;Snap("infinite");
        File.WriteAllText(lost,"2");Press(startHere);
        await WaitUntil(()=>Retrying);
        Require(!cycleForever.IsEnabled && !english.IsEnabled && !endRound.IsVisible && go.IsEnabled &&
            S.Index==5 && S.First==5 && S.Done==0 && S.Cycle==1 && S.State==Phase.Failed && cover.Visibility==Off,
            "transient failure starts cancelable retry at same position, no confirmation");
        var checkpoint=Disk.Read<Session>(store.SessionPath);checkpoint.Check();
        Require(checkpoint.State==Phase.Failed && checkpoint.Done==0 && checkpoint.Plan.RepeatForever,"restart during retry is disarmed");
        Require(DisplayedSpeed()=="4000" && P.Speed==8000 && checkpoint.Plan.Speed==8000 && !speed.IsEnabled,
            "speed field previews first retry while persistent speed stays unchanged");
        await WaitUntil(()=>Retrying && retryNumber==2);
        Require(DisplayedSpeed()=="2000" && P.Speed==8000 && !speed.IsEnabled,"speed field follows the second retry and is read-only");
        Snap("retry");
        await WaitUntil(()=>Monitoring && S.Done==1 && voltage.HasValue);
        var sequence=File.ReadAllLines(attempts).Skip(before).ToArray();
        Require(sequence.Length==3 && sequence[0].Contains("-Speed 8000 ") && sequence[1].Contains("-Speed 4000 ") &&
            sequence[2].Contains("-Speed 2000 ") && sequence.All(a=>a.Contains("-Device STM32F103C8 ") && a.EndsWith("LoadFile image.hex")) &&
            P.Speed==2000 && Disk.Read<Plan>(store.FlowPath(P.Id)).Speed==2000,"two automatic retries preserve firmware and probe and retain successful SWD clock");
        checkpoint=Disk.Read<Session>(store.SessionPath);checkpoint.Check();
        Require(DisplayedSpeed()=="2000" && checkpoint.Plan.Speed==2000 && checkpoint.Done==1 &&
            buffer.ToString().Contains(String.Format(L.SpeedRetained,8000,2000)),"workflow speed and successful progress share a restart checkpoint");
        Require(S.Index==5 && S.Cycle==2 && S.Done==1 && S.HasNext && !cycleForever.IsEnabled,"infinite one-row queue waits for a real swap after retry");
        Snap("continuous");await Task.Delay(1000);
        Require(calls()==before+3 && S.Done==1,"no automatic write on the same powered target");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);
        File.WriteAllText(identical,"");File.Delete(off);
        await WaitUntil(()=>Monitoring && S.Done==2);
        File.Delete(identical);
        Require(S.Cycle==3 && calls()==before+4 && File.ReadAllLines(attempts).Last().Contains("-Speed 2000 ") &&
            buffer.ToString().Contains(L.AlreadyMatches),"next infinite cycle uses 2000 kHz immediately and identical contents count once");
        Press(go);await WaitUntil(()=>!Monitoring && go.IsEnabled);
        Press(cycleForever);
        Require(!P.RepeatForever && P.Cycles==3 && S.Done==2 && S.Total==3,"stop infinite mode while paused keeps completed chips");
        EndRound();Press(LastAction());P.Speed=4000;Changed();cycleInput.Text="1";
        before=calls();File.WriteAllText(lost,"1");Press(go);await WaitUntil(()=>Retrying);
        Require(DisplayedSpeed()=="2000" && retrySeconds==1 && P.Speed==4000,
            "4000 kHz target failure previews 2000 kHz without a redundant 4000 attempt");
        Press(go);
        await WaitUntil(()=>!Retrying && go.IsEnabled);await Task.Delay(1400);
        Require(calls()==before+1 && S.Done==0 && S.State==Phase.Failed && !Monitoring,"stopping a retry cancels all pending writes");
        Require(DisplayedSpeed()=="4000" && P.Speed==4000 && Disk.Read<Plan>(store.FlowPath(P.Id)).Speed==4000,
            "cancel restores previous clock, without saving a preview");
        File.WriteAllText(lost,"1");Press(go);
        Require(S.Busy && S.Index==0 && cover.Visibility==Off,"manual retry starts immediately with no confirmation");
        await WaitUntil(()=>Retrying);File.WriteAllText(off,"");
        await WaitUntil(()=>!Retrying && go.IsEnabled);File.Delete(off);
        Require(calls()==before+2 && S.Error==L.RetryPower && S.Done==0,"voltage loss aborts automatic retry without advancing");
        File.WriteAllText(lost,"3");Press(go);await WaitUntil(()=>Retrying);
        await WaitUntil(()=>!Retrying && !S.Busy && go.IsEnabled && !File.Exists(lost));
        Require(calls()==before+5 && !Monitoring && S.State==Phase.Failed && S.Done==0 && buffer.ToString().Contains(L.RetryLimit),
            "persistent connection failure stops after two retries");
        Require(File.ReadAllLines(attempts).Skip(before+2).Select(a=>a.Split(new[]{"-Speed "},StringSplitOptions.None)[1].Split(' ')[0])
            .SequenceEqual(new[]{"4000","2000","1000"}) && DisplayedSpeed()=="4000" && P.Speed==4000 &&
            Disk.Read<Plan>(store.FlowPath(P.Id)).Speed==4000 && Disk.Read<Session>(store.SessionPath).Plan.Speed==4000,
            "all failed retries 4000 to 2000 to 1000 leave workflow and session speed unchanged");
        File.WriteAllText(unknown,"");Press(go);
        await WaitUntil(()=>!Retrying && !S.Busy && go.IsEnabled);File.Delete(unknown);
        Require(calls()==before+6 && S.State==Phase.Failed && S.Done==0,"ambiguous LoadFile never automatically retries");
        File.WriteAllText(lost,"1");Press(go);await WaitUntil(()=>Retrying);
        LogDialog();await WaitUntil(()=>!Retrying && go.IsEnabled);
        Require(calls()==before+7 && cover.Visibility==On && S.Done==0,"opening log cancels pending retry");HideDialog();
        File.WriteAllText(lost,"1");Press(go);Press(pauseAfter);
        await WaitUntil(()=>!Retrying && !S.Busy && go.IsEnabled);
        Require(calls()==before+8 && S.State==Phase.Failed && S.Done==0,"pause after chip suppresses automatic retries");
        EndRound();Press(LastAction());
        db.Probes.Clear();RefreshAll();Press(go);
        await WaitUntil(()=>Monitoring && S.Done==1);
        Require(calls()==before+9 && cover.Visibility==Off && screen.IsEnabled && AllowDrop,"single click rescans newly attached probe and starts once");
        Press(go);await WaitUntil(()=>!Monitoring && go.IsEnabled);
        EndRound();Press(LastAction());
    }
    async Task CheckAutomaticBatch(){
        string off=Path.Combine(store.Root,"power-off"),lost=Path.Combine(store.Root,"probe-lost"),log=Path.Combine(store.Root,"writes.txt");
        Func<int> writes=()=>File.Exists(log)?File.ReadAllLines(log).Length:0;
        Require(pref.AutoSwap && !Monitoring && writes()==0,"auto-swap defaults on but opening a flow never arms it");
        pref.Sound=false;Press(go);
        Require(S.Busy && cover.Visibility==Off && pauseAfter.Visibility==On,"one click starts first chip without confirmation");
        await WaitUntil(()=>Monitoring && voltage==3300);
        Require(!autoSwitch.IsEnabled && !settings.IsEnabled && !runSwitch.IsEnabled && !addFiles.IsEnabled && !probe.IsEnabled,
            "detector locks configuration and probe controls");
        await Task.Delay(1100);
        Require(S.State==Phase.Swap && S.Index==1 && !detector.Detached && writes()==1,"leaving the first chip in place never advances");
        pref.Sound=true;RefreshAll();Snap("waiting");
        File.WriteAllText(off,"");
        await WaitUntil(()=>Monitoring && detector.Detached);
        Require(S.Index==1 && writes()==1 && statusTitle.Text==L.InsertNext+String.Format(L.ChipNumber,2),"power off only waits for insertion");
        Snap("insert");pref.Sound=false;
        File.Delete(off);
        await WaitUntil(()=>Monitoring && detector.Stabilizing);
        Require(writes()==1 && !S.Busy,"no write during power stabilization");
        await WaitUntil(()=>Monitoring && S.Index==2);
        Require(writes()==2 && File.ReadAllLines(log)[1]=="LoadFile image.bin 0x08000000" && !detector.Detached,
            "one physical cycle maps to exactly one next BIN command");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);
        File.Delete(off);await WaitUntil(()=>Monitoring && detector.Stabilizing);
        Press(go);await WaitUntil(()=>!Monitoring && go.IsEnabled);
        await Task.Delay(1050);
        Require(S.Index==2 && writes()==2 && !S.Busy && statusTitle.Text.StartsWith(L.Paused),
            "pausing during stabilization cancels the pending trigger");
        Snap("resume");Press(go);
        await WaitUntil(()=>Monitoring && voltage.HasValue);
        Require(!detector.Detached && writes()==2,"resume detection requires a fresh swap");
        File.WriteAllText(lost,"");await WaitUntil(()=>!Monitoring && cover.Visibility==On);
        Require(S.State==Phase.Swap && S.Index==2 && writes()==2,"probe outage pauses without advancing");
        File.Delete(lost);HideDialog();
        Press(flashSwapped);
        Require(S.Busy && cover.Visibility==Off && pauseAfter.Visibility==On,"explicit resume after chip swapped while paused needs no confirmation");
        Press(pauseAfter);
        await WaitUntil(()=>!S.Busy && go.IsEnabled);
        Require(!Monitoring && S.Index==3 && writes()==3 && S.State==Phase.Swap,"pause after current never interrupts the in-flight write");
        var checkpoint=Disk.Read<Session>(store.SessionPath);checkpoint.Check();
        Require(checkpoint.Index==3 && checkpoint.State==Phase.Swap && !checkpoint.Busy,"paused checkpoint restores the next chip");
        EndRound();Press(LastAction());
        queue.SelectedIndex=4;
        Require(startHere.Visibility==On && S.Index==0 && S.Selected==4,"selecting a row alone does not change the starting point");
        Snap("choose");Press(startHere);Snap("start-at");
        Require(cover.Visibility==Off && S.Busy && S.First==4,"middle start needs no confirmation");
        await WaitUntil(()=>Monitoring && S.Index==5);
        checkpoint=Disk.Read<Session>(store.SessionPath);checkpoint.Check();
        Require(S.First==4 && S.Done==1 && S.Total==2 && checkpoint.First==4 && checkpoint.Done==1 && writes()==4,
            "partial range persists and counts real writes only");
        File.WriteAllText(off,"");await WaitUntil(()=>Monitoring && detector.Detached);File.Delete(off);
        await WaitUntil(()=>S.State==Phase.Completed && go.IsEnabled);
        Require(!Monitoring && S.First==4 && S.Done==2 && S.Total==2 && writes()==5,"auto-flash stops at last row without looping");
        Snap("partial");Press(go);Require(S.State==Phase.Idle && S.First==0 && writes()==5,"new batch is disarmed");
        Press(autoSwitch);Require(!pref.AutoSwap && !Disk.Read<Preferences>(store.PrefsPath).AutoSwap,"manual fallback preference persisted");
    }
    async void TestWindow(object sender,EventArgs e){
        ContentRendered-=TestWindow;
        try{
            await WaitUntil(()=>!reading);
            Require(db.Devices.Count>1000,"Commander catalog loaded in WPF");
            // All write requests in this executable must run against the test double.
            string testTool=Path.Combine(store.Root,"JLink.exe");
            File.Copy(Path.Combine(binDir,"StubCommander.exe"),testTool);
            db=new Library{Path=testTool,Devices=db.Devices,Version=db.Version,
                Probes=new System.Collections.Generic.List<Probe>{new Probe{Serial="123456789",Product="J-Link"}}};
            Require(footer.ColumnDefinitions.Count==2 && footer.Children.Count==2,"footer contains log and message only");
            Require(L.Language==initialLanguage && Title==L.WindowTitle,"startup language "+initialLanguage);
            Require(!windowOutline.IsHitTestVisible && System.Windows.Shell.WindowChrome.GetWindowChrome(this).ResizeBorderThickness.Right>=5,"outline allows resize hit testing");
            Require(System.Windows.Shell.WindowChrome.GetIsHitTestVisibleInChrome(english) && System.Windows.Shell.WindowChrome.GetIsHitTestVisibleInChrome(chinese),"language buttons in draggable caption");
            pref.Sound=false;RefreshAll();
            Require(!go.IsEnabled && P.Items.Count==0,"empty-state guard");
            int broken;
            Press(newFlow);Press(newFlow);
            Require(P.Id=="" && store.All(out broken).Count==0 && cover.Visibility==Off,"blank workflows leave no library entries");
            Require(P.AutoSpeed,"new workflows request automatic SWD speed");
            pref.Sound=true;RefreshAll();Snap("empty");
            var paths=new[]{"Motor_Control_v2.3.hex","Sensor_Node_01.bin","Display_Driver.elf","Gateway_BLE_v1.2.hex","Relay_Board_02.bin","Power_Control.hex"}.Select(n=>Path.Combine(store.Root,n)).ToArray();
            foreach(var file in paths)File.WriteAllBytes(file,new byte[48310]);
            AddFiles(paths,null);await WaitUntil(()=>!importing);
            Require(P.Items.Count==6 && S.Selected==0,"bulk add");
            string originalId=P.Id;
            Require(Plan.CorrectId(originalId) && P.Name=="Motor_Control_v2.3" && !S.Dirty && cover.Visibility==Off,"first firmware names workflow without a dialog");
            Require(store.All(out broken).Single().Plan.Items.Count==6,"batch immediately in library");
            Assign("STM32F103C8");Require(P.Device(P.Items[2])=="STM32F103C8","shared model");
            Require(autoRate.IsVisible && DisplayedSpeed()==L.RatePending,"Cortex-M enables the pending speed display");
            Press(autoRate);Require(!P.AutoSpeed && DisplayedSpeed()=="4000","manual speed restored");
            CheckModelFrame("normal");
            var oldWidth=Width;var oldHeight=Height;
            Width=MinWidth;Height=MinHeight;await Task.Delay(120);
            CheckModelFrame("small");
            var modelContent=device.Content;
            device.Content=Field("MCU_LONG_MODEL_NAME_WITH_A_VARIANT_12345","chip");
            root.UpdateLayout();
            var fullName=FindChild<TextBlock>(device);
            var right=fullName.TranslatePoint(new Point(fullName.ActualWidth,0),device);
            Require(fullName.TextTrimming==TextTrimming.None && right.X<=device.ActualWidth-22 && right.X>180,
                "long model text fits before the arrow without trimming");
            device.Content=modelContent;
            Width=oldWidth;Height=oldHeight;await Task.Delay(120);
            Press(individual);
            string[] chips={"STM32F407VG","STM32F103C8","STM32F407ZG","nRF52832_xxAA","GD32F103C8","STM32F103C8"};
            for(int i=0;i<6;i++){
                queue.SelectedIndex=i;Assign(chips[i]);
                Require(P.Device(P.Items[i])==chips[i] && db.Lookup(chips[i])!=null,"per-device "+i);
            }
            Press(global);Press(individual);Require(P.Device(P.Items[1])==chips[1],"assigned models retained");
            queue.SelectedIndex=1;Require(address.IsEnabled && address.Text=="0x08000000","auto BIN address");
            Move(1,4);Move(4,1);Require(P.Items[1].Name=="Sensor_Node_01.bin","reorder");
            var beforeEdit=latest.Text;
            address.Text="0x08000100";
            var stored=Disk.Read<Plan>(store.FlowPath(originalId));
            Require(stored.Separate && stored.Items[1].Address=="0x08000100" && stored.Items[1].Chip==chips[1],"BIN edits, order and model persisted in place");
            Require(beforeEdit==latest.Text && cover.Visibility==Off && flowTitle.Text==P.Name,"no save message on edit");
            Press(resetAddress);
            Require(store.All(out broken).Single().Plan.Items[1].Address=="","address reset updates same entry");
            var originalSession=S;
            var originalTarget=S.Picked;
            var originalWindow=new System.Windows.Interop.WindowInteropHelper(this).Handle;
            string originalTitle=Title;
            Press(L.English?chinese:english);
            await Task.Delay(80);
            Require(L.Language!=initialLanguage && Title!=originalTitle && Title==L.WindowTitle && Filter==L.FileFilter,"change language in place");
            Require(new System.Windows.Interop.WindowInteropHelper(this).Handle==originalWindow && S==originalSession && !S.Dirty && S.Picked==originalTarget && queue.SelectedIndex==1 && address.Text=="0x08000000","workflow, selection and BIN address preserved");
            Require(Disk.Read<Preferences>(store.PrefsPath).Language==L.Language,"language preference persisted");
            Press(L.English?chinese:english);
            Require(L.Language==initialLanguage && Title==originalTitle && !S.Dirty,"return to original language");
            NamePlan(false);
            await Task.Delay(90);
            var name=FindChild<TextBox>(cover);name.Text=ExampleName;Press(LastAction());
            Require(!S.Dirty && P.Id==originalId && store.All(out broken).Single().Plan.Name==ExampleName,"rename in place");
            await Task.Delay(150);Snap("ready");
            QuickDialog();await Task.Delay(100);FindChild<TextBox>(cover).Text="STM32F103C8";await Task.Delay(90);Snap("models");HideDialog();
            NamePlan(true);await Task.Delay(90);FindChild<TextBox>(cover).Text=ExampleName;Press(LastAction());
            Require(cover.Visibility==On && store.All(out broken).Count==1,"prevent duplicate name");
            FindChild<TextBox>(cover).Text=BackupName;Press(LastAction());
            Require(P.Id!=originalId && P.Name==BackupName,"duplicate gets its own identity");
            LibraryDialog();await Task.Delay(100);Snap("flows");
            var libraryList=FindChild<ListBox>(cover);Require(libraryList.Items.Count==2,"saved projects in library");libraryList.SelectedIndex=1;Press(LastAction());
            Require(P.Name==ExampleName && P.Id==originalId && cover.Visibility==Off,"switch without prompts");
            var lockedTime=File.GetLastWriteTimeUtc(store.FlowPath(originalId));
            SettingsDialog();await Task.Delay(100);Snap("settings");HideDialog();
            Require(db.Path==testTool && S.State==Phase.Idle,"isolated test probe, no automatic write");
            await CheckAutomaticBatch();
            pref.Sound=false;Press(go);
            Require(!english.IsEnabled && !chinese.IsEnabled,"language controls locked during programming");
            Require(S.Busy,"test subprocess in flight");await WaitUntil(()=>!S.Busy && go.IsEnabled);
            Require(S.State==Phase.Swap && S.Index==1 && !addFiles.IsEnabled,"one file and wait");
            var pending=S.Current;string pinned=S.Serial;
            Press(L.English?chinese:english);
            Require(S.State==Phase.Swap && S.Current==pending && S.Index==1 && S.Serial==pinned && !S.Dirty && !addFiles.IsEnabled,"switch preserves pending swap and pinned probe");
            Press(L.English?chinese:english);
            pref.Sound=true;RefreshAll();await Task.Delay(100);Snap("manual");pref.Sound=false;
            Press(go);await WaitUntil(()=>!S.Busy && go.IsEnabled);
            Require(S.State==Phase.Swap && S.Index==2,"manual continue");
            LogDialog();await Task.Delay(100);Snap("logs");HideDialog();
            EndRound();Press(LastAction());Require(S.State==Phase.Idle && S.Index==0,"end round reset");
            Require(File.GetLastWriteTimeUtc(store.FlowPath(originalId))==lockedTime,"swap and reset checkpoints leave workflow timestamps intact");
            Press(autoSwitch);
            await CheckCycles();await CheckContinuousAndRetry();await CheckSpeedReuse();await CheckAutomaticClock();pref.Sound=true;
            S.Start();S.Finish(true,"");RefreshAll();await Task.Delay(100);Snap("swap");
            Width=MinWidth;Height=MinHeight;await Task.Delay(200);Snap("small");
            S.Start();S.Finish(false,L.LinkFailed);RefreshAll();await Task.Delay(100);Snap("failed");
            string oldError=statusNote.Text;
            Press(L.English?chinese:english);
            Require(S.State==Phase.Failed && S.Index==1 && oldError!=statusNote.Text && statusNote.Text==L.LinkFailed,"failure view translates without changing the cursor");
            Press(L.English?chinese:english);
            Require(statusNote.Text==oldError && S.Index==1,"return from translated error");
            foreach(int k in new[]{0,1,2}){
                using(var wave=new MemoryStream(Tones.Wave(k)))
                using(var player=new System.Media.SoundPlayer(wave)){player.Load();Require(player.IsLoadCompleted,"load PCM sound "+k);}
            }
            Require(Tones.Wave(0).Length>1000 && Tones.Wave(1).Length!=Tones.Wave(2).Length,"three PCM sounds");
            S.Reset();RefreshAll();
            string package=Path.Combine(store.Root,"copy.xflow");
            store.Export(P,package);
            ImportPlan(package);await WaitUntil(()=>!importing);
            string imported=P.Id;
            Require(P.Name==ExampleName+" (2)" && imported!=originalId && store.All(out broken).Count==3,"import creates uniquely named workflow immediately");
            RemoveAt(0);Press(runSwitch);
            Require(!Disk.Read<Plan>(store.FlowPath(imported)).Run && Disk.Read<Plan>(store.FlowPath(originalId)).Items.Count==6,"editing imported workflow leaves original intact");
            ClearQueue();Press(LastAction());
            Require(Disk.Read<Plan>(store.FlowPath(imported)).Items.Count==0 && P.Id==imported,"clearing queue retains workflow identity");
            LibraryDialog();Press(LastAction(0));Press(LastAction());
            Require(P.Id=="" && !S.Dirty && !File.Exists(store.FlowPath(imported)) && store.All(out broken).Count==2,"delete active workflow clears selection");
            HideDialog();Remember();
            var restart=Disk.Read<Session>(store.SessionPath);restart.Check();
            Require(restart.Plan.Id=="" && !restart.Dirty && !File.Exists(store.FlowPath(imported)),"deleted workflow stays deleted across restart");
            Assign("STM32F103C8");string settingsId=P.Id;
            Require(Plan.CorrectId(settingsId) && Disk.Read<Plan>(store.FlowPath(settingsId)).Chip=="STM32F103C8","configuration first is retained");
            Press(newFlow);
            Require(P.Id=="" && cover.Visibility==Off && store.All(out broken).Count==3,"new workflow without save prompt");
            rc=0;Console.WriteLine("SUCCESS. No target operation.");
        }catch(Exception ex){Console.Error.WriteLine(ex);}
        finally{Application.Current.Shutdown();}
    }
 }
}
