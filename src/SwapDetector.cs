using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ChipFlow {
    // No target connect, reset, power control or memory access. Each read must come
    // from the probe that performed the write, even if another probe appears.
    public sealed class ProbeVoltage : IDisposable {
        const string Command="ShowHWStatus\r\nExit\r\n";
        readonly string exe, dir, serial;
        public ProbeVoltage(Store store,string exe,string serial){
            if(!Commander.Executable(exe) || !ValidSerial(serial))throw new IOException(L.ProbeChanged);
            this.exe=exe;this.serial=serial;
            dir=Path.Combine(store.Work,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{File.WriteAllText(Path.Combine(dir,"control.jlink"),Command,Encoding.ASCII);}
            catch{Dispose();throw;}
        }
        static bool ValidSerial(string text){
            return text!=null && Regex.IsMatch(text,@"\A[0-9]{1,10}\z") && text.Trim('0')!="";
        }
        public bool ResetLow {get; private set;}
        public int Read(){
            var response=Commander.Execute(exe,dir,"-NoGui 1 -AutoConnect 0 -ExitOnError 1 -USB "+serial+" -CommandFile control.jlink",4);
            int mv=Parse(response,serial);
            ResetLow=ReportsReset(response.Output);
            return mv;
        }
        public static bool ReportsReset(string output){
            var samples=Regex.Matches(output,@"(?im)\b(?:TRES|nRESET)[ \t]*=[ \t]*([01])\b");
            return samples.Count>0 && samples[samples.Count-1].Groups[1].Value=="0";
        }
        public static int Parse(CmdResult response,string serial){
            var text=response.Output.Replace("\r","");
            if(response.TimedOut || response.Exit!=0 || !ValidSerial(serial) ||
                Regex.IsMatch(text,@"(?im)^\s*(?:\*+\s*)?(?:J-Link:\s*)?(?:Error|Failed)\b|unknown command|cannot connect|could not connect|connection lost|communication timed out"))
                throw new IOException(L.VoltageUnavailable);
            var ids=Regex.Matches(text,@"(?im)^[ \t]*S/N:[ \t]*(\d+)[ \t]*$");
            if(ids.Count!=1 || ids[0].Groups[1].Value!=serial)throw new IOException(L.MissingPinnedProbe);
            var block=Regex.Match(text,@"(?ims)^J-Link>[ \t]*ShowHWStatus[ \t]*\n(.*?)^J-Link>[ \t]*Exit\s+Script processing completed\.");
            if(!block.Success)throw new IOException(L.VoltageUnavailable);
            // The USB connection banner may also show VTref. Only the status
            // reading at the end of this command is relevant.
            var readings=Regex.Matches(block.Groups[1].Value,@"(?im)^[ \t]*VTref[ \t]*=[ \t]*(\d{1,2}(?:\.\d{1,4})?)[ \t]*V[ \t]*$");
            if(readings.Count==0 || readings.Count!=Regex.Matches(block.Groups[1].Value,@"(?im)^[ \t]*VTref\b").Count ||
                (readings.Count==1 && !Regex.IsMatch(block.Groups[1].Value,@"(?im)^[ \t]*(?:ITarget|TCK)[ \t]*=")))
                throw new IOException(L.VoltageUnavailable);
            double voltage=Double.Parse(readings[readings.Count-1].Groups[1].Value,CultureInfo.InvariantCulture);
            if(voltage>5.5)throw new IOException(L.VoltageUnavailable);
            return (int)Math.Round(voltage*1000);
        }
        public void Dispose(){
            Disk.Delete(Path.Combine(dir,"control.jlink"));
            try{Directory.Delete(dir,false);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }

    // One detector per completed chip. An error is never a zero-volt sample.
    // A new detector always starts by requiring a sustained low, including on resume.
    public sealed class SwapDetector {
        public const int LowMv=300, HighMv=1200, SpreadMv=120;
        public const int OffTimeMs=450, OnTimeMs=900, MaxGapMs=1500;
        public const int RecoveryMs=3500, MaxResetMs=12000;
        long previous=-1, since, resetSince=-1;
        bool resetSeen;
        public bool WaitingReset {get{return Detached && resetSince>=0;}}
        int samples, min, max;
        public bool Detached {get; private set;}
        public bool Stabilizing {get{return Detached && samples>0 && !Triggered;}}
        public bool Triggered {get; private set;}
        public static bool Powered(int mv,int expected){
            return mv>=HighMv && mv<=5500 && (expected==0 || Math.Abs(expected-mv)<=SpreadMv);
        }
        public bool Observe(int mv,long milliseconds,bool resetLow=false){
            if(Triggered)return false;
            if(mv<0 || mv>5500 || milliseconds<0 || (previous>=0 && (milliseconds<=previous || milliseconds-previous>MaxGapMs)))
                throw new IOException(L.SamplingGap);
            previous=milliseconds;
            if(!Detached){
                if(mv>LowMv){samples=0;return false;}
                if(samples++==0)since=milliseconds;
                if(samples>=3 && milliseconds-since>=OffTimeMs){Detached=true;samples=0;}
                return false;
            }
            if(!Powered(mv,0)){samples=0;resetSince=-1;resetSeen=false;return false;}
            if(resetLow){
                if(resetSince<0)resetSince=milliseconds;
                if(milliseconds-resetSince>=MaxResetMs)throw new IOException(L.ResetHeld);
                resetSeen=true;samples=0;return false;
            }
            resetSince=-1;
            if(samples==0 || mv<max-SpreadMv || mv>min+SpreadMv){
                min=max=mv;samples=1;since=milliseconds;return false;
            }
            min=Math.Min(min,mv);max=Math.Max(max,mv);
            Triggered=++samples>=4 && milliseconds-since>=(resetSeen?RecoveryMs:OnTimeMs);
            return Triggered;
        }
    }

    // Retry only on the same continuously powered target. A missing core after
    // SW-DP discovery can outlast the observed low pulse on the reset pin.
    public sealed class RetryGate {
        long previous=-1,firstHigh=-1,until;
        int samples,min,max;
        bool recovering;
        public int Remaining {get;private set;}
        public int Supply {get;private set;}
        public RetryGate(Result failure,int retry){
            Supply=failure.SupplyMv;
            recovering=failure.CoreNotReady;
            Remaining=recovering?5:RetryPolicy.DelaySeconds(retry,failure.BeforeDownload);
            until=Remaining*1000;
        }
        public bool Observe(int mv,bool resetLow,long now){
            if(now<0 || (previous>=0 && now<=previous) || now-Math.Max(0,previous)>SwapDetector.MaxGapMs)
                throw new IOException(L.SamplingGap);
            previous=now;
            if(!SwapDetector.Powered(mv,Supply))throw new IOException(L.RetryPower);
            if(Supply==0)Supply=mv;
            if(max==0)min=max=mv;
            min=Math.Min(min,mv);max=Math.Max(max,mv);
            if(max-min>SwapDetector.SpreadMv)throw new IOException(L.RetryPower);
            if(resetLow){
                if(now>=SwapDetector.MaxResetMs)throw new IOException(L.ResetHeld);
                recovering=true;firstHigh=-1;samples=0;
                return false;
            }
            if(firstHigh<0){
                firstHigh=now;
                until=Math.Max(until,now+(recovering?SwapDetector.RecoveryMs:SwapDetector.OnTimeMs));
            }
            Remaining=Math.Max(1,(int)((until-now+999)/1000));
            return ++samples>=4 && now>=until;
        }
    }
}
