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
        public int Read(){
            var response=Commander.Execute(exe,dir,"-NoGui 1 -AutoConnect 0 -ExitOnError 1 -USB "+serial+" -CommandFile control.jlink",4);
            return Parse(response,serial);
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
        long previous=-1, since;
        int samples, min, max;
        public bool Detached {get; private set;}
        public bool Stabilizing {get{return Detached && samples>0 && !Triggered;}}
        public bool Triggered {get; private set;}
        public static bool Powered(int mv,int expected){
            return mv>=HighMv && mv<=5500 && (expected==0 || Math.Abs(expected-mv)<=SpreadMv);
        }
        public bool Observe(int mv,long milliseconds){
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
            if(!Powered(mv,0)){samples=0;return false;}
            if(samples==0 || mv<max-SpreadMv || mv>min+SpreadMv){
                min=max=mv;samples=1;since=milliseconds;return false;
            }
            min=Math.Min(min,mv);max=Math.Max(max,mv);
            Triggered=++samples>=4 && milliseconds-since>=OnTimeMs;
            return Triggered;
        }
    }
}
