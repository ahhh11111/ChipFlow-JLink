using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace ChipFlow {
 public partial class MainShell {
    // Arming is deliberately not persisted. A restart only restores the queue cursor.
    CancellationTokenSource monitor;
    bool Monitoring {get{return monitor!=null;}}
    bool pauseAfterChip,closing;
    SwapDetector detector;
    int? voltage;
    void ToggleAuto(){
        if(Frozen)return;
        pref.AutoSwap=!pref.AutoSwap;SavePreferences();RefreshAll();
    }
    void PauseMonitor(){
        if(!Monitoring || monitor.IsCancellationRequested)return;
        monitor.Cancel();
        if(!closing){Log(L.MonitorOff);UpdateStatus();}
    }
    void TogglePauseAfter(){
        if(!S.Busy || !pref.AutoSwap || !S.HasNext)return;
        pauseAfterChip=!pauseAfterChip;
        UpdateStatus();
    }
    string VoltageStatus(){
        string value=voltage.HasValue?(voltage.Value/1000.0).ToString("0.00")+" V":"—";
        return "VTref  "+value+"   ·   "+(detector.Stabilizing?L.StableCheck:detector.Detached?L.AwaitInsert:L.AwaitRemoval);
    }
    async void BeginMonitoring(){
        if(!pref.AutoSwap || closing || Frozen || reading || nativeOpen || cover.Visibility==On || S.State!=Phase.Swap)return;
        if(db.Issue(P,S.Current)!=""){RefreshAll();return;}
        var probeNow=db.Choose(PreferredSerial);
        if(probeNow==null || (S.Serial!="" && S.Serial!=probeNow.Serial)){Notice(L.MonitorFault,L.MissingPinnedProbe);return;}
        var original=S;int index=S.Index,cycle=S.Cycle;var chip=S.Current;
        string exe=db.Path, serial=probeNow.Serial;
        var source=monitor=new CancellationTokenSource();
        var token=source.Token;
        detector=new SwapDetector();voltage=null;
        var timer=Stopwatch.StartNew();
        string failure=null;int? ready=null;
        try{
            Keyboard.ClearFocus();Log(L.MonitorOn);RefreshAll();
            using(var reader=new ProbeVoltage(store,exe,serial)){
                while(!token.IsCancellationRequested){
                    int mv=await Task.Run(()=>reader.Read(),token);
                    if(token.IsCancellationRequested)break;
                    if(timer.ElapsedMilliseconds>SwapDetector.MaxGapMs && !voltage.HasValue)throw new IOException(L.SamplingGap);
                    bool detached=detector.Detached;
                    voltage=mv;
                    if(detector.Observe(mv,timer.ElapsedMilliseconds)){
                        ready=mv;break;
                    }
                    if(!detached && detector.Detached)Log(L.DetachedLog);
                    UpdateQueueTools();UpdateStatus();
                    await Task.Delay(165,token);
                }
            }
        }catch(OperationCanceledException){}
        catch(Exception ex){failure=ex.Message;}
        finally{
            if(monitor==source){monitor=null;detector=null;voltage=null;}
            source.Dispose();
        }
        if(closing)return;
        var currentProbe=db.Choose(PreferredSerial);
        if(!token.IsCancellationRequested && failure==null && ready.HasValue && S==original && S.State==Phase.Swap &&
            S.Cycle==cycle && S.Index==index && S.Current==chip && !Frozen && !reading && !nativeOpen && cover.Visibility!=On &&
            pref.AutoSwap && db.Path==exe && currentProbe!=null && currentProbe.Serial==serial){
            Log(String.Format(L.AutoReady,index+1));
            WriteCurrent(null,ready.Value);
            return;
        }
        RefreshAll();
        if(failure!=null && !token.IsCancellationRequested){
            Log(L.MonitorFault+" · "+failure);
            if(pref.Sound)Tones.Play(1);
            if(cover.Visibility!=On)Notice(L.MonitorFault,failure);
        }
    }
    void StartAt(int index){
        if(Frozen || reading || nativeOpen || cover.Visibility==On || index<0 || index>=P.Items.Count)return;
        if(!S.Locked){queue.SelectedIndex=index;S.Selected=index;UpdateConfig();}
        string issue=db.Issue(P,P.Items[index]);
        if(issue!=""){Notice(L.InspectConfig,issue);return;}
        if(db.Choose(PreferredSerial)==null){Notice(L.NoUsableProbe,db.Probes.Count>1?L.SelectSerial:L.CheckUsb);return;}
        ConfirmWrite(index);
    }
 }
}
