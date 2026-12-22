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
        try{store.Persist(S);return true;}
        catch(Exception ex){
            if(notify){
                Log((S.Dirty?L.SavePlanFailed+" · ":L.SessionNotSaved)+ex.Message);
                if(S.Dirty)Notice(L.SavePlanFailed,ex.Message);
            }
            return false;
        }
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
        flowMenu.IsEnabled=!Frozen;
        openFlow.IsEnabled=newFlow.IsEnabled=flowName.IsEnabled=!S.Locked && !importing;
    }
    void RefreshAll(){
        RefreshTitle();UpdateProbe();RefreshQueue();UpdateConfig();UpdateStatus();
        SetIcon(sound,pref.Sound?"sound":"mute",pref.Sound?Ink:Muted);
        sound.ToolTip=pref.Sound?L.MuteHint:L.UnmuteHint;
        settings.IsEnabled=!Frozen && !reading;probe.IsEnabled=!reading && !Frozen;
        chinese.IsEnabled=english.IsEnabled=!Frozen;
    }
    string DeviceSummary(){
        return db.Warning!=""?L.TranslateMessage(db.Warning):"J-Link "+db.Version+"   ·   "+db.Devices.Count.ToString("N0")+L.DeviceTotal+
            (db.Probes.Count>0?String.Format(L.ProbeCountLabel,db.Probes.Count):L.NoUsbProbe);
    }
    async void Scan(bool full,Action after=null){
        if(reading || Frozen)return;
        // A start request can include a fresh USB scan. Keep that request bound
        // to the exact row and settings shown when the operator clicked.
        if(after!=null)screen.IsEnabled=AllowDrop=false;
        reading=true;UpdateProbe();settings.IsEnabled=probe.IsEnabled=false;UpdateStatus();UpdateConfig();
        try{
            string path=full?pref.Commander:db.Path;
            var info=await Task.Run(()=>engine.Scan(path,full));
            if(!full && db.Devices.Count!=0 && info.Path==db.Path)info.Devices=db.Devices;
            else if(!full && info.Warning=="")info=await Task.Run(()=>engine.Scan(path,true));
            db=info;
            Log(DeviceSummary());
        }catch(Exception ex){Log(L.ScanError+ex.Message);}
        finally{
            reading=false;
            if(after!=null)screen.IsEnabled=AllowDrop=true;
            RefreshAll();
        }
        if(after!=null && !closing && cover.Visibility!=On)after();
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
        var label=T(text,14,hint?Muted:Ink,!hint);
        if(icon=="chip"){
            label.TextTrimming=TextTrimming.None;
            At(g,new Viewbox{Child=label,HorizontalAlignment=LeftSide,VerticalAlignment=Centered,
                Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly},1);
        }else At(g,label,1);
        At(g,MarginOf(I("chev",15,Muted),4,0,0,0),2);
        return g;
    }
    void UpdateConfig(){
        bool was=painting;painting=true;
        try{
            UpdateCycles();
            ModeFace(global,!P.Separate,L.SingleModel);ModeFace(individual,P.Separate,L.IndividualModels);
            var f=S.Picked;string name=P.Separate?(f==null?"":f.Chip):P.Chip;
            modelLabel.Text=P.Separate && f!=null?L.ChipPrefix+(S.Selected+1).ToString("00")+L.ModelSuffix:L.ChipModel;
            device.Content=Field(name==""?(P.Separate && f==null?L.AddFilesFirst:L.SelectDevice):name,"chip",name=="");
            device.ToolTip=String.IsNullOrEmpty(name)?L.NativePickerHint:name+L.PickAgain;
            device.IsEnabled=!Frozen && !reading && (!P.Separate || f!=null) && (!S.Locked || P.Separate || S.Done==0);
            quick.IsEnabled=device.IsEnabled;
            port.Content=Field(P.Port);
            port.IsEnabled=speed.IsEnabled=runSwitch.IsEnabled=!Frozen;
            UpdateSpeed();
            var isBin=f!=null && f.Binary;
            address.IsEnabled=isBin && !Frozen;
            addressLabel.Text=isBin?L.BinAddress:L.Address;
            address.FontFamily=isBin?Mono:NormalFont;
            address.FontSize=isBin?14:13;
            if(!address.IsKeyboardFocused){
                address.Text=isBin?db.Address(P,f):f==null?L.BinOnlyNotice:L.AddressFromFile;
            }
            UpdateAddress();
            SwitchFace(runSwitch,P.Run);
            SwitchFace(autoSwitch,pref.AutoSwap);autoSwitch.IsEnabled=!Frozen;
        }finally{painting=was;}
    }
    void UpdateAddress(){
        var f=S.Picked;
        bool isBin=f!=null && f.Binary;
        addrHint.Text=isBin?(f.Address==""?L.AddressAutomatic:L.AddressManual):"";
        resetAddress.Visibility=isBin?On:Off;resetAddress.IsEnabled=isBin && !Frozen && f.Address!="";
        bool warning=isBin && db.Issue(P,f)!="" && P.Device(f)!="";
        address.BorderBrush=B(warning?Red:"#D8E1E7");
        address.ToolTip=warning?db.Issue(P,f):L.BinAddressHint;
    }
    void ShowPorts(){
        PopupMenu(port,Plan.Ports.Select(v=>ButtonText(v,()=>{if(P.Port!=v){P.Port=v;Changed();}},P.Port==v?"check":null,"flat")),port.ActualWidth);
    }
    bool CanTest(Firmware f){
        return f!=null && SwdClock.Supported(P,db.Lookup(P.Device(f)));
    }
    int SavedSpeed(Firmware f){
        var probeNow=db.Choose(PreferredSerial);
        return probeNow==null?0:ClockRecord.Find(pref,P,probeNow.Serial,P.Device(f));
    }
    void ToggleSpeedTest(){
        if(Frozen || reading || !CanTest(S.Picked))return;
        P.AutoSpeed=!P.AutoSpeed;
        if(P.AutoSpeed){
            var selected=db.Choose(PreferredSerial);
            if(selected!=null){
                ClockRecord.Set(pref,P,selected.Serial,P.Device(S.Picked),0);
                SavePreferences();
            }
        }
        Changed();
    }
    void UpdateSpeed(){
        bool available=CanTest(S.Picked),automatic=available && P.AutoSpeed;
        autoRate.Visibility=available?On:Off;
        autoRate.Content=T(L.AutoRate,11.5,automatic?Teal:Sub,true);
        autoRate.Background=B(automatic?Foam:White);autoRate.BorderBrush=B(automatic?"#9FD7CD":Line);
        autoRate.IsEnabled=!Frozen && !reading;
        AutomationProperties.SetName(autoRate,L.AutoRate+" · "+(automatic?L.On:L.Off));
        int saved=automatic?SavedSpeed(S.Picked):P.Speed;
        int rate=runningRate??saved;
        bool reduced=rate>0 && rate<saved;
        string text=rate==0?(runningRate.HasValue?L.RateTesting:L.RatePending):rate.ToString();
        if(reduced){
            var field=G("*,a");
            At(field,T(text,14,Teal,true));
            At(field,I("down",16,Teal,2),1);
            speed.Content=field;
        }else speed.Content=Field(text);
        speed.Background=B(reduced?Foam:White);
        speed.BorderBrush=B(reduced?Green:"#D8E1E7");
        // The live clock must remain readable even while edits are locked.
        speed.Opacity=Frozen && !reduced?0.82:1.0;
        speed.ToolTip=automatic?(rate==0?L.RateTip:String.Format(L.AutoClockHint,rate)):
            reduced?String.Format(L.ReducedSpeed,P.Speed,rate):L.LinkSpeed;
        AutomationProperties.SetName(speed,L.Speed+" · "+text);
    }
    void ShowSpeeds(){
        ChooseList(L.ChooseSpeed,Plan.Speeds.Select(n=>n+" kHz").ToArray(),Array.IndexOf(Plan.Speeds,CanTest(S.Picked) && P.AutoSpeed?SavedSpeed(S.Picked):P.Speed),i=>{
            if(P.Speed!=Plan.Speeds[i] || P.AutoSpeed){P.AutoSpeed=false;P.Speed=Plan.Speeds[i];Changed();}
        });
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
    string CycleLabel {get{return P.RepeatForever?String.Format(L.UnlimitedProgress,S.Cycle):String.Format(L.CycleDisplay,S.Cycle,P.Cycles);}}
    string TotalLabel {get{return S.Total.HasValue?S.Total.ToString():"∞";}}
    void UpdateMeter(){
        // The continuous meter tracks the current pass. Keep a just-completed pass full until the swap.
        int total=S.Total??S.PerCycle;
        long done=P.RepeatForever?S.Index-S.First:S.Done;
        if(P.RepeatForever && done==0 && S.State==Phase.Swap)done=total;
        double frac=total==0?0:Math.Min(1.0,(double)done/total);
        barValue.Width=progressBar.ActualWidth*frac;
        TaskbarItemInfo.ProgressState=S.Busy || Retrying?TaskbarItemProgressState.Indeterminate:S.State==Phase.Failed?TaskbarItemProgressState.Error:S.State==Phase.Swap?TaskbarItemProgressState.Paused:TaskbarItemProgressState.None;
        TaskbarItemInfo.ProgressValue=frac;
    }
    string Describe(Firmware f){
        if(f==null)return "";
        return (P.Device(f)==""?L.MissingModel:P.Device(f))+(f.Binary?"   ·   "+db.Address(P,f):"")+"   ·   "+f.Name;
    }
    void UpdateStatus(){
        var f=S.Current;
        string title=L.AwaitingFirmware,note=L.OneFilePerChip+(pref.Sound?L.SwapOnChime:L.SwapOnSuccess);
        string key="chip",color="#6DE5CD",bg="#173B49",btn=L.StartFlash,symbol="play";
        bool enabled=P.Items.Count>0 && !Frozen && !reading;
        if(importing){title=L.Importing;note=L.CopyingFiles;key="download";}
        else if(S.State==Phase.Completed){
            title=S.First==0?L.BatchComplete:L.PartialComplete;
            note=P.Cycles>1?String.Format(L.CyclesFinished,P.Cycles,S.Done):
                S.First==0?L.BatchFinished+P.Items.Count+L.RemoveLastChip:String.Format(L.PartialCount,S.Done,S.First);
            key="checkCircle";btn=L.AnotherBatch;symbol="refresh";bg="#103F40";
        }else if(f!=null){
            string which=String.Format(L.ChipNumber,S.Index+1);
            string issue=db.Issue(P,f);
            note=Describe(f);
            if(S.Busy){
                key="bolt";title=(runningRate==0?L.TestingTitle:retryNumber>0?RetryLabel:L.Flashing)+" · "+which;
                note=L.KeepConnected+note;symbol="wait";btn=elapsed.Elapsed.ToString(@"mm\:ss")+L.Busy;
            }else if(S.State==Phase.Swap){
                title=L.InsertNext+which;
                key="swap";bg="#123F43";symbol="check";btn=L.ConfirmSwap;
                if(Monitoring){
                    if(!detector.Detached){title=String.Format(L.WaitOff,S.PreviousChip);note=L.NextFile+note;}
                    else if(detector.WaitingReset){title=L.WaitReset;key="wait";}
                    else if(detector.Stabilizing){title=String.Format(L.Settling,S.Index+1);key="bolt";}
                    symbol="pause";btn=monitor.IsCancellationRequested?L.Pausing:L.PauseWatch;
                }else if(issue!=""){note=issue;btn=L.CheckSettings;symbol="config";}
                else if(pref.AutoSwap){title=L.Paused+which;btn=L.ResumeWatch;symbol="play";}
            }else if(Retrying){
                title=String.Format(L.RetryEta,retrySeconds,S.Index+1);
                note=(S.Error==L.CoreNotReady?L.Recovering:S.Error==L.BadClock?L.SpeedFail:S.Error==L.LinkFailed?L.RetryLink:L.RetryWrite)+"   ·   "+RetryLabel;
                if(retryResetLow)title=L.WaitReset+" · "+which;
                key="refresh";color="#FFD684";bg="#484033";btn=retryWait.IsCancellationRequested?L.Pausing:L.CancelRetry;symbol="pause";
            }else if(S.State==Phase.Failed){
                title=L.WriteUnconfirmed+" · "+which;
                note=L.TranslateMessage(S.Error);key="alert";color="#FFAC9F";bg="#502D39";btn=L.RetryChip;symbol="refresh";
            }else if(issue!=""){
                title=P.Device(f)==""?L.ChooseChipModel:L.InspectConfig;
                note=P.Device(f)==""?which+"   ·   "+f.Name:issue;
                key="config";btn=P.Device(f)==""?L.PickModel:L.CheckSettings;symbol="config";
            }else{
                title=L.InsertFirst;key="chip";
            }
        }
        if(reading && f!=null && db.Devices.Count==0){title=L.LoadingCatalog;note=L.ReadingDevices;}
        backdrop.Background=Grad(bg,S.State==Phase.Failed && !Retrying?"#392C37":"#142D3E",12);
        statusTitle.Text=title;statusTitle.ToolTip=title;statusNote.Text=note;statusNote.ToolTip=note;
        stateIcon.Background=B("#16FFFFFF");stateIcon.Child=I(key,30,color,1.65);
        cycleProgress.Visibility=P.Repeats?On:Off;
        cycleProgress.Text=CycleLabel;
        progressNumber.Text=S.Done.ToString();progressTotal.Text="/ "+TotalLabel;
        go.Content=H(MarginOf(I(symbol,18,"#0B3438",2),0,0,8,0),T(btn,15,"#0B3438",true));
        AutomationProperties.SetName(go,btn);
        go.ToolTip=Frozen || S.State==Phase.Completed || f==null || db.Issue(P,f)!=""?null:
            S.State==Phase.Swap && pref.AutoSwap?L.ResumeTip:L.DirectHint;
        go.Background=B(Monitoring || Retrying?"#D8F4EF":"#5AE1C5");
        go.IsEnabled=Retrying?!retryWait.IsCancellationRequested:Monitoring?!monitor.IsCancellationRequested:enabled && DateTime.UtcNow>=nextAllowed;
        endRound.Visibility=S.Locked && !Frozen?On:Off;
        pauseAfter.Visibility=S.Busy && pref.AutoSwap && S.HasNext?On:Off;
        if(pauseAfter.Visibility==On){
            string pauseLabel=pauseAfterChip?L.WillPause:L.PauseAfter;
            pauseAfter.Content=T(pauseLabel,13,pauseAfterChip?"#FFD684":"#DAE7ED",true);
            AutomationProperties.SetName(pauseAfter,pauseLabel);
        }
        UpdateMeter();
    }
    void ActionButton(){
        if(Retrying){StopRetry();return;}
        if(Monitoring){PauseMonitor();return;}
        if(!go.IsEnabled || Frozen || reading || nativeOpen || cover.Visibility==On || DateTime.UtcNow<nextAllowed)return;
        if(S.State==Phase.Completed){S.Reset();Remember();RefreshAll();return;}
        if(S.Current==null)return;
        string problem=db.Issue(P,S.Current);
        if(problem!=""){
            S.Selected=S.Index;RefreshAll();
            if(P.Device(S.Current)=="" || db.Lookup(P.Device(S.Current))==null)DeviceDialog();
            else{address.Focus();address.SelectAll();Log(problem);}
            return;
        }
        if(S.State==Phase.Swap && pref.AutoSwap)WithProbe(BeginMonitoring);
        else WithProbe(()=>WriteCurrent());
    }
    void WithProbe(Action ready){
        if(Frozen || closing || reading || nativeOpen || cover.Visibility==On || DateTime.UtcNow<nextAllowed)return;
        if(db.Choose(PreferredSerial)!=null){ready();return;}
        Scan(false,()=>{
            if(db.Choose(PreferredSerial)==null)Notice(L.NoUsableProbe,db.Warning!=""?db.Warning:
                db.Probes.Count>1?L.SelectSerial:L.CheckUsb);
            else ready();
        });
    }
    async void WriteCurrent(int? from=null,int? detectedMv=null){
        if(Frozen || closing || reading || nativeOpen || cover.Visibility==On)return;
        if(!from.HasValue && (S.Current==null || S.State==Phase.Completed))return;
        int index=from??S.Index;
        if(index<0 || index>=P.Items.Count || db.Issue(P,P.Items[index])!=""){RefreshAll();return;}
        if(detectedMv.HasValue && (!pref.AutoSwap || S.State!=Phase.Swap || from.HasValue))return;
        var probeNow=db.Choose(PreferredSerial);
        if(probeNow==null){Log(L.ProbeChanged);return;}
        S.Serial=probeNow.Serial;
        S.Start(from);var f=S.Current;pauseAfterChip=false;
        bool chain=pref.AutoSwap && S.HasNext;
        int? expectedMv=detectedMv??(chain?(int?)0:null);
        int num=S.Index+1;
        string cycleTag=P.Repeats?CycleLabel+"  ·  ":"";
        bool checkpoint;
        Result result;
        var batch=S;
        var serial=probeNow.Serial;
        bool automatic=P.AutoSpeed && CanTest(f);
        int rate=automatic?SavedSpeed(f):P.Speed;
        int attach=automatic?ClockRecord.FindConnection(pref,P,serial,P.Device(f)):SwdClock.AttachKhz;
        int startRate=rate,startAttach=attach;
        int drops=0;
        var chipTimer=Stopwatch.StartNew();
        for(retryNumber=0;;){
            if(!Remember()){
                S.Finish(false,L.CannotCheckpoint);retryNumber=0;runningRate=null;RefreshAll();return;
            }
            runningRate=rate;
            elapsed.Restart();clock.Start();RefreshAll();
            try{
                result=null;
                if(automatic && rate==0){
                    Log(L.TestingTitle+" · "+P.Device(f));
                    var test=await Task.Run(()=>engine.Measure(db,P,f,serial,expectedMv,attach));
                    if(test.Rate==0)result=test;
                    else{
                        Log(test.Message);rate=test.Rate;expectedMv=test.SupplyMv;
                        runningRate=rate;RefreshAll();
                    }
                }
                if(result==null){
                    var attempt=P.Clone();attempt.Speed=rate;
                    Log(cycleTag+L.Flash+L.StartedChip+num+L.ChipSeparator+Describe(f),(P.Name==""?L.NewWorkflow:P.Name)+"  USB "+serial);
                    result=await Task.Run(()=>engine.Run(db,attempt,f,serial,pref.Timeout,expectedMv,automatic,attach));
                }
            }
            catch(Exception ex){result=new Result{Message=ex.Message,Raw=ex.ToString()};}
            elapsed.Stop();clock.Stop();
            S.Finish(result.Ok,result.Message);
            Log(cycleTag+L.ChipPrefix+num+L.ChipSeparator+result.Message+"   ("+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" s)",result.Raw);
            // A retry is a preview until Commander confirms success. Persist the
            // lower rate and the new cursor together, including on the final row.
            int previousSpeed=P.Speed;
            if(result.Ok && automatic && (rate!=startRate || attach!=startAttach)){
                ClockRecord.Set(pref,P,serial,P.Device(f),rate,attach);
                SavePreferences();Log(String.Format(L.RateConfirmed,rate));
            }else if(result.Ok && !automatic && P.Port=="SWD" && rate<previousSpeed){
                P.Speed=rate;S.Dirty=true;
            }
            checkpoint=Remember();
            if(checkpoint && P.Speed!=previousSpeed)
                Log(String.Format(L.SpeedRetained,previousSpeed,P.Speed));
            if(!checkpoint || result.Ok || !result.CanRetry || pauseAfterChip || closing || cover.Visibility==On)break;
            if(retryNumber>=RetryPolicy.Limit){Log(L.RetryLimit);break;}
            // A powered debug port with an unavailable core needs reset recovery,
            // not a slower data clock. Preserve the previous qualified speed.
            if(!result.CoreNotReady){
                if(automatic && (!result.BeforeDownload || result.GuardFailed)){
                    int lower=SwdClock.Lower(rate);
                    if(lower==0)break;
                    rate=lower;
                }else if(automatic){
                    // An ordinary failure before the clock change concerns the
                    // initial connection. Keep the proven transfer rate intact.
                    int lower=SwdClock.Lower(rate>0?Math.Min(attach,rate):attach);
                    if(lower==0)break;
                    attach=lower;Log(String.Format(L.AttachFallback,attach));
                }else rate=RetryPolicy.Speed(P,++drops);
            }
            retryNumber++;runningRate=rate;
            expectedMv=await WaitForRetry(result,serial);
            if(closing)return;
            if(!expectedMv.HasValue || pauseAfterChip || cover.Visibility==On || reading || nativeOpen || Frozen ||
               S!=batch || S.Current!=f || S.State!=Phase.Failed || S.Serial!=serial || db.Choose(PreferredSerial)!=probeNow)break;
            S.Start();
        }
        if(retryNumber>0)Log(String.Format(L.TotalChipTime,chipTimer.Elapsed.TotalSeconds));
        retryNumber=0;runningRate=null;
        if(!checkpoint){
            Log(L.SaveProgressFailed);
            Notice(L.ProgressErrorTitle,L.ProgressErrorDetail);
        }
        nextAllowed=DateTime.UtcNow.AddMilliseconds(800);
        Keyboard.ClearFocus();
        if(checkpoint && result.Ok && chain && !pauseAfterChip && S.State==Phase.Swap && !closing && cover.Visibility!=On &&
            db.Issue(P,S.Current)=="")BeginMonitoring();
        else RefreshAll();
        if(pref.Sound)Tones.Play(!result.Ok?1:S.State==Phase.Completed?2:0);
        await Task.Delay(850);if(!S.Busy && !closing){UpdateQueueTools();UpdateStatus();}
    }
    void EndRound(){
        if(!S.Locked || Frozen)return;
        Ask(L.EndBatchTitle,L.CompletedSoFar+S.Done+" / "+TotalLabel+L.ResetWarning,L.EndBatch,()=>{
            S.Reset();Remember();Log(L.BatchEnded);RefreshAll();
        });
    }
    void HotKeys(object sender,KeyEventArgs e){
        if(!screen.IsEnabled)return;
        if(cover.Visibility==On){if(e.Key==Key.Escape){e.Handled=true;HideDialog();}return;}
        if(e.IsRepeat && (e.Key==Key.Space || e.Key==Key.Enter)){e.Handled=true;return;}
        if(Keyboard.Modifiers!=ModifierKeys.Control || importing || nativeOpen)return;
        if(e.Key==Key.L){LogDialog();e.Handled=true;return;}
        if(Frozen)return;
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
