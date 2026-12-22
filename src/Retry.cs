using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ChipFlow {
 public partial class MainShell {
    // Only live UI actions can start retries. The saved session stays at Failed
    // throughout the countdown, so a restart cannot resume a write on its own.
    CancellationTokenSource retryWait;
    bool Retrying {get{return retryWait!=null;}}
    int retrySeconds,retryNumber;
    string RetryLabel {get{return String.Format(L.RetryCount,retryNumber,RetryPolicy.Limit,RetryPolicy.Speed(P,retryNumber));}}
    void StopRetry(){
        if(!Retrying || retryWait.IsCancellationRequested)return;
        retryWait.Cancel();
        if(!closing){Log(L.RetryStopped);UpdateStatus();}
    }
    async Task<int?> WaitForRetry(int supply,string serial){
        var source=retryWait=new CancellationTokenSource();
        var token=source.Token;
        try{
            retrySeconds=1+retryNumber;
            Keyboard.ClearFocus();Log(RetryLabel);RefreshAll();
            var timer=Stopwatch.StartNew();
            long until=retrySeconds*1000,previous=0;
            using(var reader=new ProbeVoltage(store,db.Path,serial)){
                while(true){
                    int mv=await Task.Run(()=>reader.Read(),token);
                    token.ThrowIfCancellationRequested();
                    long now=timer.ElapsedMilliseconds;
                    if(now-previous>SwapDetector.MaxGapMs)throw new IOException(L.SamplingGap);
                    if(!SwapDetector.Powered(mv,supply))throw new IOException(L.RetryPower);
                    if(supply==0)supply=mv;
                    previous=now;
                    if(now>=until)return supply;
                    retrySeconds=(int)((until-now+999)/1000);UpdateStatus();
                    await Task.Delay(180,token);
                }
            }
        }catch(OperationCanceledException){}
        catch(Exception ex){
            if(!token.IsCancellationRequested){
                S.Error=ex.Message;Log(L.RetryStopped+" · "+ex.Message);Remember(false);
            }
        }finally{
            retryWait=null;source.Dispose();
        }
        return null;
    }
 }
}
