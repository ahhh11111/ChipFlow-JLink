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
    int? runningRate;
    bool retryResetLow;
    string RetryLabel {get{return runningRate==0?String.Format(L.RescanRetry,retryNumber,RetryPolicy.Limit):
        String.Format(L.RetryCount,retryNumber,RetryPolicy.Limit,runningRate??P.Speed);}}
    void StopRetry(){
        if(!Retrying || retryWait.IsCancellationRequested)return;
        retryWait.Cancel();
        if(!closing){Log(L.RetryStopped);UpdateStatus();}
    }
    async Task<int?> WaitForRetry(Result failure,string serial){
        var gate=new RetryGate(failure,retryNumber);
        var source=retryWait=new CancellationTokenSource();
        var token=source.Token;
        try{
            retrySeconds=gate.Remaining;
            Keyboard.ClearFocus();Log(RetryLabel);RefreshAll();
            var timer=Stopwatch.StartNew();
            using(var reader=new ProbeVoltage(store,db.Path,serial)){
                while(true){
                    int mv=await Task.Run(()=>reader.Read(),token);
                    token.ThrowIfCancellationRequested();
                    retryResetLow=reader.ResetLow;
                    if(gate.Observe(mv,retryResetLow,timer.ElapsedMilliseconds))return gate.Supply;
                    retrySeconds=gate.Remaining;UpdateStatus();
                    await Task.Delay(180,token);
                }
            }
        }catch(OperationCanceledException){}
        catch(Exception ex){
            if(!token.IsCancellationRequested){
                S.Error=ex.Message;Log(L.RetryStopped+" · "+ex.Message);Remember(false);
            }
        }finally{
            retryResetLow=false;retryWait=null;source.Dispose();
        }
        return null;
    }
 }
}
