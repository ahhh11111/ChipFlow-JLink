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
    int AttemptSpeed {get{return RetryPolicy.Speed(P,retryNumber);}}
    string RetryLabel {get{return String.Format(L.RetryCount,retryNumber,RetryPolicy.Limit,AttemptSpeed);}}
    void StopRetry(){
        if(!Retrying || retryWait.IsCancellationRequested)return;
        retryWait.Cancel();
        if(!closing){Log(L.RetryStopped);UpdateStatus();}
    }
    async Task<int?> WaitForRetry(Result failure,string serial){
        int supply=failure.SupplyMv;
        var source=retryWait=new CancellationTokenSource();
        var token=source.Token;
        try{
            retrySeconds=RetryPolicy.DelaySeconds(retryNumber,failure.BeforeDownload);
            Keyboard.ClearFocus();Log(RetryLabel);RefreshAll();
            var timer=Stopwatch.StartNew();
            long until=retrySeconds*1000,previous=0,firstSample=0;
            int samples=0,low=0,high=0;
            using(var reader=new ProbeVoltage(store,db.Path,serial)){
                while(true){
                    int mv=await Task.Run(()=>reader.Read(),token);
                    token.ThrowIfCancellationRequested();
                    long now=timer.ElapsedMilliseconds;
                    if(now-previous>SwapDetector.MaxGapMs)throw new IOException(L.SamplingGap);
                    if(!SwapDetector.Powered(mv,supply))throw new IOException(L.RetryPower);
                    if(supply==0)supply=mv;
                    if(samples++==0){firstSample=now;low=high=mv;}
                    low=Math.Min(low,mv);high=Math.Max(high,mv);
                    if(high-low>SwapDetector.SpreadMv)throw new IOException(L.RetryPower);
                    previous=now;
                    if(now>=until && samples>=4 && now-firstSample>=SwapDetector.OnTimeMs)return supply;
                    retrySeconds=Math.Max(1,(int)((until-now+999)/1000));UpdateStatus();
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
