using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;

namespace ChipFlow {
    public class Bank {
        public ulong Start, End;
    }
    public class DeviceInfo {
        public string Name, Vendor, Core;
        public List<Bank> Banks=new List<Bank>();
        public static bool ValidOrEmpty(string s){return s!=null && s.Length<=160 && (s=="" || Regex.IsMatch(s,@"\A[a-zA-Z0-9_][a-zA-Z0-9_ ./()+\-]*\z"));}
        public string Default {get{return Banks.Count>0 ? "0x"+Banks[0].Start.ToString("X8") : "";}}
        public static bool TryAddress(string s,out uint value){
            value=0; if(String.IsNullOrWhiteSpace(s))return false;
            string t=s.Trim(); if(t.StartsWith("0x",StringComparison.OrdinalIgnoreCase)) t=t.Substring(2);
            return t.Length>0 && t.Length<=8 && UInt32.TryParse(t,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out value);
        }
        public static string Normal(string raw){uint n;return TryAddress(raw,out n) ? "0x"+n.ToString("X8") : (raw??"").Trim();}
        public bool Fits(uint start,long length){
            ulong pos=start, end=pos+(ulong)length;
            if(end>0x100000000UL)return false;
            if(Banks.Count==0)return true;
            foreach(var bank in Banks.OrderBy(b=>b.Start)){
                if(bank.Start>pos)break;
                if(bank.End>pos)pos=bank.End;
                if(pos>=end)return true;
            }
            return false;
        }
    }
    public class Probe {
        public string Serial, Product;
        public override string ToString(){return Product+"   ·   "+Serial;}
    }
    public class Library {
        public string Path="", Version="", Warning="";
        public List<Probe> Probes=new List<Probe>();
        public Dictionary<string,DeviceInfo> Devices=new Dictionary<string,DeviceInfo>(StringComparer.OrdinalIgnoreCase);
        public DeviceInfo Lookup(string name){DeviceInfo d; return name!=null && Devices.TryGetValue(name,out d) ? d : null;}
        public string Address(Plan p, Firmware f){
            if(!f.Binary)return "";
            var d=Lookup(p.Device(f));
            return String.IsNullOrWhiteSpace(f.Address)? (d==null?"":d.Default) : DeviceInfo.Normal(f.Address);
        }
        public string Issue(Plan plan,Firmware f){
            if(f==null)return L.AddFirmwareHint;
            var name=plan.Device(f);
            if(String.IsNullOrWhiteSpace(name))return L.ChooseModelHint;
            var d=Lookup(name);
            if(d==null)return L.MissingModelInDb;
            if(f.Binary){
                uint a;
                if(!DeviceInfo.TryAddress(Address(plan,f),out a))return L.EnterHexAddress;
                if(d!=null && !d.Fits(a,f.Length))return L.OutsideFlash;
                if((ulong)a+(ulong)f.Length>0x100000000UL)return L.AddressOverflow;
            }
            return "";
        }
        public Probe Choose(string serial){
            if(!String.IsNullOrEmpty(serial))return Probes.FirstOrDefault(p=>p.Serial==serial);
            return Probes.Count==1 ? Probes[0] : null;
        }
        public void ReadDevices(string file){
            using(var reader=XmlReader.Create(file,new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=64000000})){
                var root=XElement.Load(reader);
                foreach(var v in root.Elements("VendorInfo")){
                    foreach(var item in v.Elements("DeviceInfo")){
                        var banks=new List<Bank>();
                        foreach(var b in item.Elements("FlashBankInfo")){
                            uint start,size;
                            if(DeviceInfo.TryAddress((string)b.Attribute("StartAddr"),out start) && DeviceInfo.TryAddress((string)b.Attribute("Size"),out size) && size>0)
                                banks.Add(new Bank{Start=start,End=(ulong)start+size});
                        }
                        foreach(var n in new[]{item}.Concat(item.Elements("AliasInfo"))){
                            string name=(string)n.Attribute("Name");
                            if(!DeviceInfo.ValidOrEmpty(name) || String.IsNullOrWhiteSpace(name))continue;
                            if(Devices.ContainsKey(name) && n!=item)continue;
                            Devices[name]=new DeviceInfo{Name=name,Core=(string)item.Attribute("Core")??"",Vendor=(string)v.Attribute("Name")??"",Banks=banks};
                        }
                    }
                }
            }
        }
    }

    public class CmdResult {public int Exit;public string Output="";public bool TimedOut;}
    public class Result {
        public bool Ok, CanRetry, BeforeDownload, CoreNotReady, GuardFailed;
        public int Rate;
        public int SupplyMv;
        public string Message="",Raw="",Serial="";
    }
    public static class RetryPolicy {
        public const int Limit=2;
        // Keep 2000 kHz between 4000 and 1000 for manual SWD retries.
        static readonly int[] SwdFallback={4000,2000,1000,500,200,100};
        public static int Speed(Plan plan,int retry){
            int speed=plan.Speed;
            if(plan.Port!="SWD" || retry<=0)return speed;
            foreach(int candidate in SwdFallback){
                if(candidate>=speed)continue;
                speed=candidate;
                if(--retry==0)break;
            }
            return speed;
        }
        public static int DelaySeconds(int retry,bool beforeDownload){
            return beforeDownload?retry:retry+1;
        }
    }

    public sealed partial class Commander {
        readonly Store store;
        public Commander(Store store){this.store=store;}
        public static string Find(){
            var paths=new List<string>();
            foreach(string pf in new[]{Environment.GetEnvironmentVariable("ProgramW6432"),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}){
                if(String.IsNullOrEmpty(pf))continue;
                string root=Path.Combine(pf,"SEGGER");
                try{if(Directory.Exists(root))paths.AddRange(Directory.GetDirectories(root,"JLink*").Select(dir=>Path.Combine(dir,"JLink.exe")));}catch(Exception){}
            }
            foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
                try{
                    using(var baseKey=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
                    using(var key=baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
                        if(key==null)continue;
                        foreach(string id in key.GetSubKeyNames()){
                            using(var app=key.OpenSubKey(id)){
                                if(app==null || !Convert.ToString(app.GetValue("DisplayName")).StartsWith("J-Link ",StringComparison.OrdinalIgnoreCase)) continue;
                                var dir=Convert.ToString(app.GetValue("InstallLocation"));if(!String.IsNullOrEmpty(dir)) paths.Add(Path.Combine(dir,"JLink.exe"));
                            }
                        }
                    }
                }catch(Exception){}
            }
            return paths.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()??"";
        }
        public static bool Executable(string exe){
            return !String.IsNullOrWhiteSpace(exe) && Path.IsPathRooted(exe) && File.Exists(exe) && Path.GetFileName(exe).Equals("JLink.exe",StringComparison.OrdinalIgnoreCase);
        }
        public static CmdResult Execute(string exe,string dir,string args,int seconds){
            using(var p=new Process()){
                p.StartInfo=new ProcessStartInfo{FileName=exe,WorkingDirectory=dir,Arguments=args,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
                var text=new StringBuilder();
                DataReceivedEventHandler receive=(s,e)=>{if(!String.IsNullOrWhiteSpace(e.Data))lock(text){if(text.Length<2000000) text.AppendLine(e.Data);}};
                p.OutputDataReceived+=receive;p.ErrorDataReceived+=receive;
                if(!p.Start())throw new IOException(L.LaunchFailed);
                p.BeginOutputReadLine();p.BeginErrorReadLine();p.StandardInput.Close();
                bool timeout=!p.WaitForExit(seconds*1000);
                if(timeout){
                    try{p.Kill();}catch(InvalidOperationException){}
                }
                p.WaitForExit();
                return new CmdResult{Exit=p.ExitCode,Output=text.ToString(),TimedOut=timeout};
            }
        }
        static string NewFolder(Store s){
            string path=Path.Combine(s.Work,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);return path;
        }
        static void Cleanup(string directory,string image){
            foreach(var name in new[]{"control.jlink","catalog.xml",image})if(name!=null)Disk.Delete(Path.Combine(directory,name));
            try{Directory.Delete(directory,false);}catch(Exception){}
        }
        public static List<Probe> ParseProbes(string text){
            var found=new List<Probe>();
            foreach(Match m in Regex.Matches(text,@"Connection:\s*USB,\s*Serial number:\s*(\d{1,10}),\s*ProductName:\s*([^,\r\n]+)",RegexOptions.IgnoreCase)){
                found.Add(new Probe{Serial=m.Groups[1].Value,Product=m.Groups[2].Value.Trim()});
            }
            return found;
        }
        // These host-only commands never issue Connect, reset or memory accesses.
        public Library Scan(string configured,bool catalog){
            var lib=new Library{Path=String.IsNullOrWhiteSpace(configured)?Find():configured};
            if(!Executable(lib.Path)){lib.Warning=L.LocateCommander;return lib;}
            string dir=NewFolder(store);
            try{
                string xml=Path.Combine(dir,"catalog.xml");
                File.WriteAllText(Path.Combine(dir,"control.jlink"),(catalog?"ExpDevListXML catalog.xml\r\n":"")+"ShowEmuList USB\r\nExit\r\n",Encoding.ASCII);
                var r=Execute(lib.Path,dir,"-NoGui 1 -AutoConnect 0 -IP 127.0.0.1:1 -ExitOnError 1 -CommandFile control.jlink",15);
                if(r.TimedOut || r.Exit!=0)throw new IOException(L.ScanFailed);
                lib.Version=Regex.Match(r.Output,@"Commander\s+(V[\d.]+[a-z]?)",RegexOptions.IgnoreCase).Groups[1].Value;
                lib.Probes=ParseProbes(r.Output);
                if(catalog){
                    if(File.Exists(xml))lib.ReadDevices(xml);
                    if(lib.Devices.Count==0)lib.Warning=L.CatalogFailed;
                }
            }catch(Exception ex){lib.Warning=ex.Message;}
            finally{Cleanup(dir,null);}
            return lib;
        }
        public static string Script(Plan plan,Firmware f,string address){
            if(!Firmware.Supported(f.Name))throw new InvalidDataException(L.UnsupportedFormat);
            uint addr;
            if(f.Binary && !DeviceInfo.TryAddress(address,out addr))throw new InvalidDataException(L.InvalidBinAddress);
            string file="image"+f.Extension;
            string load="LoadFile "+file+(f.Binary?" "+DeviceInfo.Normal(address):"");
            return "r\r\nh\r\n"+load+"\r\nr\r\n"+(plan.Run?"g":"h")+"\r\nExit\r\n";
        }
        public static string Arguments(Plan plan,Firmware f,string serial){
            string dev=plan.Device(f);
            if(String.IsNullOrWhiteSpace(dev) || !DeviceInfo.ValidOrEmpty(dev) || !Plan.Speeds.Contains(plan.Speed) ||
               !Plan.Ports.Contains(plan.Port) || !Regex.IsMatch(serial??"", @"\A[0-9]{1,10}\z") || serial.Trim('0')=="")
                throw new InvalidDataException(L.InvalidArguments);
            return "-NoGui 1 -ExitOnError 1 -USB "+serial+" -Device \""+dev+"\" -If "+plan.Port+" -Speed "+plan.Speed+
                (plan.Port=="JTAG" ? " -JTAGConf -1,-1":"")+" -AutoConnect 1 -CommandFile control.jlink";
        }
        public static Result Interpret(CmdResult r){
            string output=r.Output.Replace("\r","");
            var result=new Result{Raw=output.Trim()+"\nExit code = "+r.Exit};
            if(r.TimedOut){ result.Message=L.Timeout;return result;}
            // Some probes print a cache-support disclaimer even for a verified write.
            // Exclude that sentence only. Warnings can still contain real flash errors.
            string diagnostics=Regex.Replace(output,@"(?im)^([ \t]*WARNING:[^\n]*\bI/D-cache correctly\.) Proper debugging functionality cannot be guaranteed if cache is enabled\.?[ \t]*$","$1");
            bool link=Regex.IsMatch(diagnostics,@"(?i)\b(?:(?:cannot|could not|failed to|unable to) connect|no device found|could not find core in coresight setup)\b");
            bool verify=Regex.IsMatch(diagnostics,@"(?i)\b(?:(?:verification|verify|compare|programming|download)(?: has)? failed|failed to (?:verify|program|download)|does not match|verification error)\b");
            bool low=Regex.IsMatch(diagnostics,@"(?i)(?:VTref\s*=\s*0\.0{1,3}V|voltage too low|target voltage.*low)");
            bool error=Regex.IsMatch(diagnostics,@"(?im)(^[ \t]*(?:\*+[ \t]*)?(?:J-Link:[ \t]*)?(?:Error\b|Failed\b)|\b(?:cannot |could not |unable to |unspecified error|unknown command|failed to |not found|connection lost|flash download has failed))");
            var segment=Regex.Match(output,@"(?ims)^J-Link>[ \t]*LoadFile[ \t]+image\.[a-z0-9]+[^\n]*\n(.*?)(?=^J-Link>|\z)");
            string load=segment.Groups[1].Value;
            var download=Regex.Match(load,@"(?im)^[ \t]*Downloading file\b");
            bool ok=Regex.IsMatch(load.Substring(download.Index+download.Length),@"(?im)^[ \t]*O\.K\.[ \t]*$");
            if(r.Exit!=0 || low || link || verify || error){
                result.Message=low?L.LowVoltage:verify?L.VerifyFailed:link?L.LinkFailed:L.CommanderError;
                // Never repeat an interrupted command, a protected operation, or a
                // successful LoadFile whose post-reset or exit status is uncertain.
                result.BeforeDownload=link && !Regex.IsMatch(output,@"(?i)\b(?:LoadFile|Downloading file|Flash download|program & verify)\b");
                bool rejected=download.Success && !ok && Regex.IsMatch(load,@"(?i)\b(?:verification failed|verify failed|programming failed|failed to verify)\b");
                bool unsafeState=Regex.IsMatch(output,@"(?i)\b(?:protected|protection|locked|unlock|secured|denied|timed out|timeout|connection lost|erase failed|invalid address|out of range)\b");
                result.CanRetry=r.Exit!=0 && !low && !unsafeState && (result.BeforeDownload || rejected) &&
                    Regex.IsMatch(output,@"(?im)^Script processing completed\b");
                result.CoreNotReady=result.CanRetry && result.BeforeDownload &&
                    Regex.IsMatch(output,@"(?i)Found SW-DP|DAP initialized successfully") &&
                    Regex.IsMatch(output,@"(?i)Invalid implementer code read from CPUIDVal.*0x00|Could not find core in Coresight setup");
                if(result.CoreNotReady)result.Message=L.CoreNotReady;
                if(r.Exit!=0 && !low && !unsafeState && SwdClock.GuardRejected(output) &&
                    Regex.IsMatch(output,@"(?im)^Script processing completed\b")){
                    result.BeforeDownload=result.CanRetry=result.GuardFailed=true;result.Message=L.BadClock;
                }
                return result;
            }
            if(!download.Success || !ok ||
                !Regex.IsMatch(output.Substring(segment.Index+segment.Length),@"(?ims)^J-Link>[ \t]*Exit[ \t]*\n\s*Script processing completed\b")){
                result.Message=L.NoSuccessReceipt;return result;
            }
            var banks=Regex.Matches(load,@"(?im)^[ \t]*J-Link: Flash download: Bank\b[^\n]*");
            bool matched=banks.Count>0 && banks.Cast<Match>().All(b=>Regex.IsMatch(b.Value,@"(?i)Skipped\.\s*Contents already match\b"));
            result.Ok=true;result.Message=matched?L.AlreadyMatches:L.WriteSuccess;return result;
        }
        public Result Run(Library db,Plan plan,Firmware f,string serial,int timeout,int? expectedMv=null,bool testedClock=false,int attach=SwdClock.AttachKhz){
            string issue=db.Issue(plan,f);
            if(issue!="")throw new InvalidDataException(issue);
            string addr=db.Address(plan,f),script=Script(plan,f,addr);
            string summary=plan.Device(f)+"  ·  "+plan.Port+"  ·  "+plan.Speed+" kHz\n"+f.Name+"  ·  SHA-256 "+f.Hash;
            if(!Executable(db.Path))throw new FileNotFoundException(L.CheckPath);
            if(String.IsNullOrEmpty(serial))throw new InvalidOperationException(L.SelectProbeHint);
            var live=Scan(db.Path,false);
            if(live.Warning!="")throw new IOException(live.Warning);
            var probe=live.Choose(serial);
            if(probe==null)throw new IOException(L.MissingPinnedProbe);
            var connect=plan;
            if(testedClock){
                if(!SwdClock.Supported(plan,db.Lookup(plan.Device(f))) || !Plan.Speeds.Contains(plan.Speed))
                    throw new InvalidDataException(L.InvalidArguments);
                connect=plan.Clone();connect.Speed=Math.Min(SwdClock.Connection(attach),plan.Speed);
                script=SwdClock.Guard(plan.Speed,connect.Speed,script);
            }
            string args=Arguments(connect,f,probe.Serial);
            string dir=NewFolder(store), image="image"+f.Extension;
            try{
                string copy=Path.Combine(dir,image);
                File.Copy(store.Blob(f),copy);
                File.WriteAllText(Path.Combine(dir,"control.jlink"),script,Encoding.ASCII);
                using(var locked=File.Open(copy,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    if(locked.Length!=f.Length || Disk.Digest(locked)!=f.Hash)throw new InvalidDataException(L.ChangedDigest);
                    // Check again after file staging so a stale voltage sample cannot trigger a write.
                    int supply=expectedMv.HasValue || testedClock?CheckSupply(db.Path,probe.Serial,expectedMv??0):0;
                    var r=Interpret(Execute(db.Path,dir,args,Math.Max(30,Math.Min(timeout,1800))));
                    // A successful LoadFile cannot establish which speed was used on its own.
                    if(testedClock && r.Ok && !SwdClock.GuardConfirmed(r.Raw,plan.Speed)){
                        r.Ok=false;r.CanRetry=false;r.Message=L.NoSuccessReceipt;
                    }
                    r.Raw=summary+"\n"+args+"\n"+r.Raw;r.Serial=probe.Serial;r.SupplyMv=supply;
                    return r;
                }
            }catch(ResetPending reset){return reset.Failure;}
            finally{Disk.Delete(Path.Combine(dir,"reference.bin"));Cleanup(dir,image);}
        }
    }
}
