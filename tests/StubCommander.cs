using System;
using System.IO;
using System.Linq;
// Test double only. It validates the generated batch and never opens any USB interface.
class StubCommander {
    public static int Main(string[] args){
        var command=String.Join(" ",args);
        var lines=File.ReadAllLines("control.jlink");
        Console.WriteLine("SEGGER J-Link Commander V9.92 (test double)");
        if(lines.Length==2 && lines[0]=="ShowEmuList USB" && lines[1]=="Exit" && command.Contains("-AutoConnect 0")){
            Console.WriteLine("J-Link[0]: Connection: USB, Serial number: 123456789, ProductName: Virtual test, Nickname: <not set>");
            return 0;
        }
        var root=AppDomain.CurrentDomain.BaseDirectory;
        if(lines.Length==2 && lines[0]=="ShowHWStatus" && lines[1]=="Exit"){
            if(command!="-NoGui 1 -AutoConnect 0 -ExitOnError 1 -USB 123456789 -CommandFile control.jlink")return 18;
            if(File.Exists(Path.Combine(root,"probe-lost"))){Console.WriteLine("Cannot connect to J-Link");return 1;}
            var level=File.Exists(Path.Combine(root,"power-off"))?"0.000":File.Exists(Path.Combine(root,"low-rail"))?"1.800":"3.300";
            Console.WriteLine("J-Link>ShowHWStatus");
            Console.WriteLine("S/N: 123456789");
            Console.WriteLine("VTref=3.301V");
            Console.WriteLine("VTref="+level+"V");
            Console.WriteLine("ITarget=0mA");
            Console.WriteLine("J-Link>Exit");
            Console.WriteLine("Script processing completed.");
            return 0;
        }
        if(lines.Length!=6 || lines[0]!="r" || lines[1]!="h" || lines[3]!="r" || lines[5]!="Exit" ||
            !command.Contains("-NoGui 1 -ExitOnError 1") || !command.Contains("-USB 123456789 -Device "))return 12;
        bool ui=(command.Contains("-If SWD -Speed 4000 -AutoConnect 1") ||
            command.Contains("-If SWD -Speed 500 -AutoConnect 1") ||
            command.Contains("-If SWD -Speed 1000 -AutoConnect 1") ||
            command.Contains("-If SWD -Speed 8000 -AutoConnect 1")) && lines[4]=="g";
        if(ui){
            bool first=command.Contains("-Device STM32F407VG ") && lines[2]=="LoadFile image.hex";
            bool second=command.Contains("-Device STM32F103C8 ") && lines[2]=="LoadFile image.bin 0x08000000";
            bool third=command.Contains("-Device STM32F407ZG ") && lines[2]=="LoadFile image.elf";
            bool last=command.Contains("-Device STM32F103C8 ") && lines[2]=="LoadFile image.hex";
            bool fifth=command.Contains("-Device GD32F103C8 ") && lines[2]=="LoadFile image.bin 0x08000000";
            if(!first && !second && !third && !last && !fifth)return 14;
        }else if(lines[4]!="h" || !command.Contains("-Device STM32F103C8 -If JTAG -Speed 4000 -JTAGConf -1,-1 -AutoConnect 1"))return 15;
        bool bin=lines[2]==(ui?"LoadFile image.bin 0x08000000":"LoadFile image.bin 0x08002000");
        string image=lines[2].Split(' ')[1];
        if(!File.Exists(image) || File.ReadAllBytes(image).Length==0)return 13;
        string transient=Path.Combine(root,"fail-connect");
        File.AppendAllText(Path.Combine(root,"attempts.txt"),command+" "+lines[2]+Environment.NewLine);
        if(File.Exists(transient)){
            int remaining=Int32.Parse(File.ReadAllText(transient));
            if(remaining<=1)File.Delete(transient);
            else File.WriteAllText(transient,(remaining-1).ToString());
            Console.WriteLine("Error occurred: Could not connect to the target device.");
            Console.WriteLine("Script processing completed.");
            return 1;
        }
        File.AppendAllText(Path.Combine(root,"writes.txt"),lines[2]+Environment.NewLine);
        foreach(string line in lines){
            Console.WriteLine("J-Link>"+line);
            if(line.StartsWith("LoadFile")){
                Console.WriteLine("Downloading file ["+image+"]...");
                if(!bin && !ui){Console.Error.WriteLine("Error: verification failed");return 1;}
                string verifyOnce=Path.Combine(root,"fail-verify");
                if(File.Exists(verifyOnce)){
                    File.Delete(verifyOnce);
                    Console.WriteLine("Error: verification failed");
                    Console.WriteLine("Script processing completed.");
                    return 1;
                }
                if(File.Exists(Path.Combine(root,"uncertain")))return 1;
                if(File.Exists(Path.Combine(root,"unchanged"))){
                    Console.WriteLine("J-Link: Flash download: Bank 0 skipped. Contents already match");
                }
                Console.WriteLine("O.K.");
            }
        }
        Console.WriteLine("Script processing completed.");
        return 0;
    }
}
