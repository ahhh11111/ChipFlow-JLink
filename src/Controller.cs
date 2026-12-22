using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Automation;
using System.Windows.Threading;

namespace ChipFlow {
 public partial class MainShell {
    readonly StringBuilder buffer=new StringBuilder();
    TextBox visibleLog;
    readonly Stopwatch elapsed=new Stopwatch();
    DateTime nextAllowed;
    bool nativeOpen;
    void Log(string text,string detail=""){
        string line=DateTime.Now.ToString("HH:mm:ss")+"   "+text;
        latest.Text=line;latest.ToolTip=text;
        string entry=line+(String.IsNullOrEmpty(detail)?"":"\n"+detail.Trim())+"\n";
        buffer.AppendLine(entry);
        if(buffer.Length>500000)buffer.Remove(0,buffer.Length-400000);
        if(visibleLog!=null && visibleLog.IsVisible){
            visibleLog.Text=buffer.ToString();visibleLog.ScrollToEnd();
        }
        try{store.Log(entry);}catch(Exception){latest.Text=L.LogWriteFailure+text;}
    }
    bool Remember(bool notify=true){
        try{Disk.Save(store.SessionPath,S);return true;}
        catch(Exception ex){if(notify)Log(L.SessionNotSaved+ex.Message);return false;}
    }
    void SavePreferences(){
        try{Disk.Save(store.PrefsPath,pref);}catch(Exception ex){Log(L.PreferencesNotSaved+ex.Message);}
    }
    void Changed(bool refresh=true){
        if(S.State==Phase.Completed){int select=S.Selected;S.Reset();S.Selected=select;}
        S.Dirty=true;Remember();if(refresh)RefreshAll();else RefreshTitle();
    }
    void RefreshTitle(){
        flowTitle.Text=String.IsNullOrWhiteSpace(P.Name)?L.NewWorkflow:P.Name;
        flowName.ToolTip=flowTitle.Text+L.SwitchTooltip;
        flowBadge=S.Dirty?TagText(L.Unsaved,Orange,"#FFF1D9"):P.Id==""?TagText(L.Draft,Sub,"#E6ECF0"):TagText(L.Saved,Teal,"#DDF4ED");
        nameHost.Child=flowBadge;
        save.IsEnabled=saveAs.IsEnabled=!Frozen;
        openFlow.IsEnabled=newFlow.IsEnabled=flowName.IsEnabled=!S.Locked && !importing;
    }
    void RefreshAll(){
        RefreshTitle();UpdateProbe();RefreshQueue();UpdateConfig();UpdateStatus();
        SetIcon(sound,pref.Sound?"sound":"mute",pref.Sound?Ink:Muted);
        sound.ToolTip=pref.Sound?L.MuteHint:L.UnmuteHint;
        settings.IsEnabled=!Frozen && !reading;probe.IsEnabled=!reading && !Frozen;
        SwitchFace(practice,S.Practice);practice.IsEnabled=!S.Locked && !importing;
        practiceName.Text=S.Practice?L.DryRunFlag:L.DryRunMode;
        practiceName.Foreground=B(S.Practice?Orange:Sub);
    }
    async void Scan(bool full,Action after=null){
        if(reading || Frozen)return;
        reading=true;UpdateProbe();settings.IsEnabled=probe.IsEnabled=false;UpdateStatus();UpdateConfig();
        try{
            string path=full?pref.Commander:db.Path;
            var info=await Task.Run(()=>engine.Scan(path,full));
            if(!full && db.Devices.Count!=0 && info.Path==db.Path)info.Devices=db.Devices;
            else if(!full && info.Warning=="")info=await Task.Run(()=>engine.Scan(path,true));
            db=info;
            string text=db.Warning!=""?db.Warning:"J-Link "+db.Version+"   ·   "+db.Devices.Count.ToString("N0")+L.DeviceTotal+
                (db.Probes.Count>0?String.Format(L.ProbeCountLabel,db.Probes.Count):L.NoUsbProbe);
            Log(text);
        }catch(Exception ex){Log(L.ScanError+ex.Message);}
        finally{reading=false;RefreshAll();}
        if(after!=null)after();
    }
    string PreferredSerial{get{return S.Locked && !String.IsNullOrEmpty(S.Serial)?S.Serial:pref.Serial;}}
    void UpdateProbe(){
        var found=db.Choose(PreferredSerial);
        if(reading){deviceLight.Fill=B("#A1B7BB");deviceStatus.Text=L.Scanning;return;}
        bool ok=found!=null;
        deviceStatus.Text=ok?found.Product:db.Path==""?L.NoCommander:db.Probes.Count>1?L.ChooseProbe:L.ProbeOffline;
        deviceLight.Fill=B(ok?"#12B485":"#D7A346");
        probe.ToolTip=(ok?found.ToString():L.ProbeSettingsHint)+L.ScanHint;
    }
    void Mode(bool separate){
        if(Frozen || S.Locked || P.Separate==separate)return;
        P.Separate=separate;
        if(!separate && P.Chip=="" && S.Picked!=null)P.Chip=S.Picked.Chip;
        Changed();
    }
    void ModeFace(Button b,bool active,string title){
        b.Content=T(title,13.5,active?Teal:Sub,active);
        b.Background=B(active?White:Clear);b.BorderBrush=B(active?Line:Clear);b.Tag="7";
        b.IsEnabled=!S.Locked && !importing;
    }
    Grid Field(string text,string icon=null,bool hint=false){
        var g=G("a,*,a");
        if(icon!=null)At(g,MarginOf(I(icon,18,hint?Muted:Teal),0,0,9,0));
        At(g,T(text,14,hint?Muted:Ink,!hint),1);
        At(g,MarginOf(I("chev",15,Muted),4,0,0,0),2);
        return g;
    }
    void UpdateConfig(){
        bool was=painting;painting=true;
        try{
            ModeFace(global,!P.Separate,L.SingleModel);ModeFace(individual,P.Separate,L.IndividualModels);
            var f=S.Picked;string name=P.Separate?(f==null?"":f.Chip):P.Chip;
            modelLabel.Text=P.Separate && f!=null?L.ChipPrefix+(S.Selected+1).ToString("00")+L.ModelSuffix:L.ChipModel;
            device.Content=Field(name==""?(P.Separate && f==null?L.AddFilesFirst:L.SelectDevice):name,"chip",name=="");
            device.ToolTip=String.IsNullOrEmpty(name)?L.NativePickerHint:name+L.PickAgain;
            device.IsEnabled=!Frozen && !reading && (!P.Separate || f!=null) && (!S.Locked || P.Separate || S.Index==0);
            quick.IsEnabled=device.IsEnabled;
            port.Content=Field(P.Port);speed.Content=Field(P.Speed.ToString());
            port.IsEnabled=speed.IsEnabled=runSwitch.IsEnabled=!Frozen;
            var isBin=f!=null && f.Binary;
            address.IsEnabled=isBin && !Frozen;
            addressLabel.Text=isBin?L.BinAddress:L.Address;
            address.FontFamily=isBin?Mono:NormalFont;
            address.FontSize=isBin?14:13;
            if(!address.IsKeyboardFocused){
                address.Text=isBin?db.Address(P,f):f==null?L.BinOnlyNotice:L.AddressFromFile;
            }
            addrHint.Text=isBin?(f.Address==""?L.AddressAutomatic:L.AddressManual):"";
            resetAddress.Visibility=isBin?On:Off;resetAddress.IsEnabled=isBin && !Frozen && f.Address!="";
            AddressColor();
            SwitchFace(runSwitch,P.Run);
        }finally{painting=was;}
    }
    void AddressColor(){
        var f=S.Picked;
        bool warning=f!=null && f.Binary && db.Issue(P,f,S.Practice)!="" && P.Device(f)!="";
        address.BorderBrush=B(warning?Red:"#D8E1E7");
        address.ToolTip=warning?db.Issue(P,f,S.Practice):L.BinAddressHint;
    }
    void ShowPorts(){
        PopupMenu(port,Plan.Ports.Select(v=>ButtonText(v,()=>{P.Port=v;Changed();},P.Port==v?"check":null,"flat")),port.ActualWidth);
    }
    void ShowSpeeds(){
        ChooseList(L.ChooseSpeed,Plan.Speeds.Select(n=>n+" kHz").ToArray(),Array.IndexOf(Plan.Speeds,P.Speed),i=>{P.Speed=Plan.Speeds[i];Changed();});
    }
    void DeviceDialog(){
        if(!device.IsEnabled || nativeOpen || Frozen || reading)return;
        if(!Commander.Executable(db.Path)){QuickDialog();return;}
        try{
            nativeOpen=true;
            var name=DevicePicker.For(db.Path).Pick(new WindowInteropHelper(this).Handle);
            if(!String.IsNullOrEmpty(name)){
                if(db.Lookup(name)==null){Log(L.UnknownNativeDevice);QuickDialog();return;}
                Assign(name);
            }
        }catch(Exception ex){Log(L.NativePickerUnavailable+ex.Message);QuickDialog();}
        finally{nativeOpen=false;Activate();}
    }
    void Assign(string name){
        if(Frozen || String.IsNullOrWhiteSpace(name))return;
        if(P.Separate){
            if(S.Picked==null)return;
            S.Picked.Chip=name;
        }else P.Chip=name;
        pref.Recent.RemoveAll(n=>String.Equals(n,name,StringComparison.OrdinalIgnoreCase));pref.Recent.Insert(0,name);
        pref.Recent=pref.Recent.Take(12).ToList();SavePreferences();Changed();
    }
    void ToggleAudio(){pref.Sound=!pref.Sound;SavePreferences();if(pref.Sound)Tones.Play(0);RefreshAll();}
    void TogglePractice(){
        if(S.Locked || importing)return;
        if(S.State==Phase.Completed)S.Reset();
        S.Practice=!S.Practice;Remember();
        Log(S.Practice?L.DryRunEnabled:L.LiveModeEnabled);RefreshAll();
    }
    void UpdateMeter(){
        double frac=P.Items.Count==0?0:Math.Min(1.0,(double)S.Index/P.Items.Count);
        barValue.Width=progressBar.ActualWidth*frac;
        TaskbarItemInfo.ProgressState=S.Busy?TaskbarItemProgressState.Indeterminate:S.State==Phase.Failed?TaskbarItemProgressState.Error:S.State==Phase.Swap?TaskbarItemProgressState.Paused:TaskbarItemProgressState.None;
        TaskbarItemInfo.ProgressValue=frac;
    }
    string Describe(Firmware f){
        if(f==null)return "";
        return (P.Device(f)==""?L.MissingModel:P.Device(f))+(f.Binary?"   ·   "+db.Address(P,f):"")+"   ·   "+f.Name;
    }
    void UpdateStatus(){
        var f=S.Current;
        string title=L.AwaitingFirmware,note=L.OneFilePerChip+(pref.Sound?L.SwapOnChime:L.SwapOnSuccess);
        string key="chip",color="#6DE5CD",bg="#173B49",btn=S.Practice?L.StartDryRun:L.StartFlash,symbol="play";
        bool enabled=P.Items.Count>0 && !Frozen && !reading;
        if(importing){title=L.Importing;note=L.CopyingFiles;key="download";}
        else if(S.State==Phase.Completed){
            title=S.Practice?L.DryRunComplete:L.BatchComplete;
            note=S.Practice?L.DryRunFinished+P.Items.Count+L.DryRunNoWrites:L.BatchFinished+P.Items.Count+L.RemoveLastChip;
            key="checkCircle";btn=L.AnotherBatch;symbol="refresh";bg="#103F40";
        }else if(f!=null){
            string which=String.Format(L.ChipNumber,S.Index+1);
            string issue=db.Issue(P,f,S.Practice);
            note=Describe(f);
            if(S.Busy){
                key="bolt";title=(S.Practice?L.RunningDry:L.Flashing)+" · "+which;
                note=(S.Practice?L.NoWrite:L.KeepConnected)+note;symbol="wait";btn=elapsed.Elapsed.ToString(@"mm\:ss")+L.Busy;
            }else if(S.State==Phase.Swap){
                title=(S.Practice?L.DryRunPrefix:"")+L.InsertNext+which;
                key="swap";bg="#123F43";symbol="check";btn=S.Practice?L.ContinueDryRun:L.ConfirmSwap;
                if(issue!=""){note=issue;btn=L.CheckSettings;symbol="config";}
            }else if(S.State==Phase.Failed){
                title=(S.Practice?L.DryRunFailed:L.WriteUnconfirmed)+" · "+which;
                note=S.Error;key="alert";color="#FFAC9F";bg="#502D39";btn=S.Practice?L.RetryDryRun:L.RetryChip;symbol="refresh";
            }else if(issue!=""){
                title=P.Device(f)==""?L.ChooseChipModel:L.InspectConfig;
                note=P.Device(f)==""?which+"   ·   "+f.Name:issue;
                key="config";btn=P.Device(f)==""?L.PickModel:L.CheckSettings;symbol="config";
            }else{
                title=S.Practice?L.DryRunReady:L.InsertFirst;key="chip";
            }
        }
        if(reading && f!=null && db.Devices.Count==0){title=L.LoadingCatalog;note=L.ReadingDevices;}
        if(S.Practice && !S.Busy && S.State==Phase.Idle && !title.Contains(L.DryRun))title=L.DryRunPrefix+title;
        if(S.Practice && S.State!=Phase.Failed){bg="#453C2D";color="#FFDB92";}
        backdrop.Background=Grad(bg,S.Practice?"#39352D":S.State==Phase.Failed?"#392C37":"#142D3E",12);
        statusTitle.Text=title;statusTitle.ToolTip=title;statusNote.Text=note;statusNote.ToolTip=note;
        stateIcon.Background=B("#16FFFFFF");stateIcon.Child=I(key,30,color,1.65);
        progressNumber.Text=S.Index.ToString();progressTotal.Text="/ "+P.Items.Count;
        go.Content=H(MarginOf(I(symbol,18,"#0B3438",2),0,0,8,0),T(btn,15,"#0B3438",true));
        AutomationProperties.SetName(go,btn);
        go.Background=B(S.Practice?"#FFDA92":"#5AE1C5");go.IsEnabled=enabled && DateTime.UtcNow>=nextAllowed;
        endRound.Visibility=S.Locked && !S.Busy?On:Off;
        UpdateMeter();
    }
    void ActionButton(){
        if(!go.IsEnabled || Frozen || reading || nativeOpen || cover.Visibility==On || DateTime.UtcNow<nextAllowed)return;
        if(S.State==Phase.Completed){S.Reset();Remember();RefreshAll();return;}
        if(S.Current==null)return;
        string problem=db.Issue(P,S.Current,S.Practice);
        if(problem!=""){
            S.Selected=S.Index;RefreshAll();
            if(P.Device(S.Current)=="" || db.Lookup(P.Device(S.Current))==null)DeviceDialog();
            else{address.Focus();address.SelectAll();Log(problem);}
            return;
        }
        if(!S.Practice && db.Choose(PreferredSerial)==null){
            Scan(false,()=>{
                if(db.Choose(PreferredSerial)==null)Notice(L.NoUsableProbe,db.Warning!=""?db.Warning:
                    db.Probes.Count>1?L.SelectSerial:L.CheckUsb);
                else Log(L.ProbeReady);
            });return;
        }
        if(S.State==Phase.Swap){WriteCurrent();return;}
        if(S.Practice){WriteCurrent();return;}
        ConfirmWrite();
    }
    async void WriteCurrent(){
        if(Frozen || reading || S.Current==null || S.State==Phase.Completed)return;
        if(!S.Practice){
            var probeNow=db.Choose(PreferredSerial);if(probeNow==null){Log(L.ProbeChanged);return;}
            S.Serial=probeNow.Serial;
        }
        var f=S.Current;S.Start();
        if(!Remember()){
            S.Finish(false,L.CannotCheckpoint);RefreshAll();return;
        }
        var mode=S.Practice?L.DryRun:L.Flash;int num=S.Index+1;
        Log(mode+L.StartedChip+num+L.ChipSeparator+Describe(f),(P.Name==""?L.NewWorkflow:P.Name)+"  "+(S.Practice?L.DryRunTag:"USB "+S.Serial));
        elapsed.Restart();clock.Start();RefreshAll();
        Result result;
        try{result=await Task.Run(()=>engine.Run(db,P,f,S.Serial,pref.Timeout,S.Practice));}
        catch(Exception ex){result=new Result{Message=ex.Message,Raw=ex.ToString()};}
        elapsed.Stop();clock.Stop();
        S.Finish(result.Ok,result.Message);
        Log(L.ChipPrefix+num+L.ChipSeparator+result.Message+"   ("+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" s)",result.Raw);
        if(!Remember()){
            Log(L.SaveProgressFailed);
            Notice(L.ProgressErrorTitle,L.ProgressErrorDetail);
        }
        nextAllowed=DateTime.UtcNow.AddMilliseconds(800);
        RefreshAll();Keyboard.ClearFocus();if(pref.Sound)Tones.Play(!result.Ok?1:S.State==Phase.Completed?2:0);
        await Task.Delay(850);if(!S.Busy)UpdateStatus();
    }
    void EndRound(){
        if(!S.Locked || S.Busy)return;
        Ask(L.EndBatchTitle,L.CompletedSoFar+S.Index+" / "+P.Items.Count+L.ResetWarning,L.EndBatch,()=>{
            S.Reset();Remember();Log(L.BatchEnded);RefreshAll();
        });
    }
    void HotKeys(object sender,KeyEventArgs e){
        if(cover.Visibility==On){if(e.Key==Key.Escape){e.Handled=true;HideDialog();}return;}
        if(e.IsRepeat && (e.Key==Key.Space || e.Key==Key.Enter)){e.Handled=true;return;}
        if(Keyboard.Modifiers!=ModifierKeys.Control || importing || nativeOpen)return;
        if(e.Key==Key.L){LogDialog();e.Handled=true;return;}
        if(Frozen)return;
        if(e.Key==Key.S){e.Handled=true;SavePlan(false);return;}
        if(S.Locked)return;
        if(e.Key==Key.N){e.Handled=true;NewPlan();}
        if(e.Key==Key.I){e.Handled=true;ChooseFiles(null);}
        if(e.Key==Key.O){e.Handled=true;LibraryDialog();}
    }
 }

 public static class Tones {
    public static byte[] Wave(int type){
        int[] notes=type==1?new[]{392,294,196}:type==2?new[]{659,830,988,1319}:new[]{784,1175};
        const int hz=24000;int n=type==1?4500:3250;
        var samples=new short[n*notes.Length+2100];
        for(int k=0;k<notes.Length;k++){
            for(int i=0;i<n+2100;i++){
                double t=i/(double)hz,x=2.0*Math.PI*notes[k]*t;
                double gain=Math.Min(1.0,i/140.0)*Math.Min(1.0,(n+2100-i)/950.0)*Math.Exp(-7.4*t);
                samples[k*n+i]+=(short)(gain*(Math.Sin(x)+.16*Math.Sin(2*x))*11500);
            }
        }
        using(var mem=new MemoryStream())
        using(var w=new BinaryWriter(mem)){
            w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+samples.Length*2);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));w.Write(samples.Length*2);foreach(short s in samples)w.Write(s);return mem.ToArray();
        }
    }
    public static void Play(int type){
        Task.Run(()=>{try{using(var stream=new MemoryStream(Wave(type)))using(var player=new SoundPlayer(stream))player.PlaySync();}catch(Exception){SystemSounds.Asterisk.Play();}});
    }
 }
}
