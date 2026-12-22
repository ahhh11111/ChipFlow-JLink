using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Globalization;

namespace ChipFlow {
    // Read-only calibration uses the Cortex-M CPUID register, not a unique chip ID.
    // No firmware or target memory writes are issued by the calibration command file.
    public static class SwdClock {
        public const int Checks=32, GuardChecks=8, AttachKhz=1000;
        const string Register="0xE000ED00";
        const string Save="SaveBin reference.bin "+Register+" 4\r\n";
        const string Verify="VerifyBin reference.bin "+Register+"\r\n";
        public static bool Supported(Plan plan,DeviceInfo device){
            return plan.Port=="SWD" && device!=null && (device.Core??"").StartsWith("Cortex-M",StringComparison.OrdinalIgnoreCase);
        }
        public static int Lower(int rate){
            return Plan.Speeds.LastOrDefault(n=>n<rate);
        }
        static string Step(int rate,int checks){
            return "Speed "+rate+"\r\n"+String.Concat(Enumerable.Repeat(Verify,checks));
        }
        public static int Connection(int khz){
            if(khz<=0 || khz>AttachKhz || !Plan.Speeds.Contains(khz))throw new InvalidDataException(L.InvalidArguments);
            return khz;
        }
        public static string Sweep(int attach=AttachKhz){
            var b=new StringBuilder("Connect\r\nMem32 "+Register+" 1\r\n"+Save);
            foreach(int rate in Plan.Speeds)b.Append(Step(rate,Checks));
            return b.Append("Speed "+Connection(attach)+"\r\nExit\r\n").ToString();
        }
        public static string Guard(int rate,int attach,string script){
            // Once halted, compare the register at the new speed before LoadFile.
            int offset=script.IndexOf("LoadFile ",StringComparison.Ordinal);
            int end=script.IndexOf("\r\n",offset,StringComparison.Ordinal);
            return script.Substring(0,offset)+Save+Step(rate,GuardChecks)+script.Substring(offset,end-offset)+
                "\r\nSpeed "+attach+script.Substring(end);
        }
        static bool Verified(string block,int rate,int checks){
            if(!block.StartsWith(rate+"\n",StringComparison.Ordinal) ||
                !block.Contains("Selecting "+rate+" kHz as target interface speed") ||
                Regex.IsMatch(block,@"(?im)^(?:Error|Failed|Verify failed)\b"))return false;
            var replies=Regex.Split(block,@"(?im)^J-Link>VerifyBin reference\.bin 0xE000ED00[ \t]*\n");
            return replies.Length==checks+1 && replies.Skip(1).All(reply=>
                Regex.Matches(reply,@"(?im)^Verify successful\.[ \t]*$").Count==1);
        }
        public static bool GuardConfirmed(string raw,int rate){
            string text=raw.Replace("\r","");
            int load=text.IndexOf("J-Link>LoadFile ",StringComparison.Ordinal);
            if(load<0)return false;
            var parts=Regex.Split(text.Substring(0,load),@"(?im)^J-Link>Speed ");
            return parts.Length==2 && Verified(parts[1],rate,GuardChecks);
        }
        public static bool GuardRejected(string output){
            return Regex.IsMatch(output,@"(?im)^J-Link>VerifyBin reference\.bin 0xE000ED00\s*$") &&
                Regex.IsMatch(output,@"(?im)^(?:ERROR:\s*)?Verify failed\b") &&
                !Regex.IsMatch(output,@"(?im)^J-Link>LoadFile\b|Downloading file|Flash download");
        }
        // ExitOnError stops the ladder at its first mismatch. Accept only complete
        // preceding steps on the same probe, with an intact reference register.
        public static int Select(CmdResult cmd,string serial,byte[] reference){
            string text=cmd.Output.Replace("\r","");
            if(cmd.TimedOut || reference==null || reference.Length!=4 ||
                !Regex.IsMatch(serial??"", @"\A\d{1,10}\z") ||
                Regex.Matches(text,@"(?im)^S/N:").Count!=1 ||
                !Regex.IsMatch(text,@"(?im)^S/N:\s*"+serial+@"[ \t]*$") ||
                !Regex.IsMatch(text,@"(?im)^Script processing completed\.") ||
                Regex.IsMatch(text,@"(?i)unknown command|\b(?:protected|protection|locked|secured|unlock|denied|timeout)\b|timed out|connection lost|could not connect|unable to connect|LoadFile|failed to connect|voltage too low"))return 0;
            uint cpu=BitConverter.ToUInt32(reference,0);
            string hex=cpu.ToString("X8",CultureInfo.InvariantCulture);
            if((cpu>>24)!=0x41 || !Regex.IsMatch(text,@"(?im)^E000ED00 = "+hex+@"[ \t]*$") ||
               !Regex.IsMatch(text,@"(?im)^CPUID register:\s*0x"+hex+@"\b"))return 0;
            var parts=Regex.Split(text,@"(?im)^J-Link>Speed ");
            int best=0;
            for(int i=0;i<Plan.Speeds.Length;i++){
                int rate=Plan.Speeds[i];
                if(i+1>=parts.Length)return 0;
                string part=parts[i+1];
                if(!part.StartsWith(rate+"\n",StringComparison.Ordinal) ||
                   !part.Contains("Selecting "+rate+" kHz as target interface speed"))return 0;
                if(cmd.Exit!=0 && i+2==parts.Length && GuardRejected(part))return best;
                if(!Verified(part,rate,Checks))return 0;
                best=rate;
            }
            return cmd.Exit==0 && text.Contains("J-Link>Exit")?best:0;
        }
    }

    // This cache is local to the computer. Exported workflows never contain USB serials.
    public sealed class ClockRecord {
        public string Workflow="",Serial="",Model="";
        public int Khz, ConnectKhz=SwdClock.AttachKhz;
        static ClockRecord Lookup(Preferences pref,Plan plan,string serial,string model){
            return (pref.Clocks??new List<ClockRecord>()).FirstOrDefault(v=>v!=null && v.Workflow==plan.Id &&
                v.Serial==serial && v.Model==model && Plan.Speeds.Contains(v.Khz));
        }
        public static int Find(Preferences pref,Plan plan,string serial,string model){
            var entry=Lookup(pref,plan,serial,model);
            return entry==null?0:entry.Khz;
        }
        public static int FindConnection(Preferences pref,Plan plan,string serial,string model){
            var entry=Lookup(pref,plan,serial,model);
            return entry!=null && entry.ConnectKhz<=SwdClock.AttachKhz && Plan.Speeds.Contains(entry.ConnectKhz)?
                Math.Min(entry.ConnectKhz,entry.Khz):SwdClock.AttachKhz;
        }
        public static void Set(Preferences pref,Plan plan,string serial,string model,int rate,int attach=SwdClock.AttachKhz){
            if(pref.Clocks==null)pref.Clocks=new List<ClockRecord>();
            pref.Clocks.RemoveAll(v=>v==null || (v.Workflow==plan.Id && v.Serial==serial && v.Model==model));
            if(Plan.Speeds.Contains(rate) && Plan.CorrectId(plan.Id) && !String.IsNullOrEmpty(serial))
                pref.Clocks.Insert(0,new ClockRecord{Workflow=plan.Id,Serial=serial,Model=model,Khz=rate,ConnectKhz=Math.Min(rate,SwdClock.Connection(attach))});
            if(pref.Clocks.Count>1000)pref.Clocks.RemoveRange(1000,pref.Clocks.Count-1000);
        }
    }

    public sealed partial class Commander {
        public Result Measure(Library db,Plan plan,Firmware f,string serial,int? expectedMv,int attach=SwdClock.AttachKhz){
            if(!SwdClock.Supported(plan,db.Lookup(plan.Device(f))) || db.Issue(plan,f)!="")throw new InvalidDataException(L.InvalidArguments);
            if(!Executable(db.Path) || db.Choose(serial)==null)throw new IOException(L.MissingPinnedProbe);
            var link=plan.Clone();link.Speed=SwdClock.Connection(attach);
            var args=Arguments(link,f,serial).Replace("-AutoConnect 1","-AutoConnect 0");
            var dir=NewFolder(store);
            try{
                File.WriteAllText(Path.Combine(dir,"control.jlink"),SwdClock.Sweep(attach),Encoding.ASCII);
                int supply=CheckSupply(db.Path,serial,expectedMv??0);
                var response=Execute(db.Path,dir,args,18);
                string file=Path.Combine(dir,"reference.bin");
                byte[] reference=File.Exists(file) && new FileInfo(file).Length==4?File.ReadAllBytes(file):null;
                int best=SwdClock.Select(response,serial,reference);
                // A measurement never counts as a successful flash.
                if(best>0)return new Result{Rate=best,Serial=serial,SupplyMv=supply,Message=String.Format(L.ClockFound,best)};
                var failed=Interpret(response);
                failed.Ok=false;failed.SupplyMv=supply;failed.Serial=serial;
                if(!failed.BeforeDownload || failed.GuardFailed){
                    failed.CanRetry=false;failed.Message=L.NoClock;
                }
                return failed;
            }catch(ResetPending reset){return reset.Failure;}
            finally{Cleanup(dir,"reference.bin");}
        }
        sealed class ResetPending:IOException {
            public readonly Result Failure;
            public ResetPending(int mv){
                Failure=new Result{SupplyMv=mv,CoreNotReady=true,CanRetry=true,BeforeDownload=true,Message=L.CoreNotReady};
            }
        }
        int CheckSupply(string path,string serial,int expected){
            using(var meter=new ProbeVoltage(store,path,serial)){
                int mv=meter.Read();
                if(!SwapDetector.Powered(mv,expected))throw new IOException(L.VoltageChanged);
                if(meter.ResetLow)throw new ResetPending(mv);
                return mv;
            }
        }
    }
}
