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
        if(lines.Length!=6 || lines[0]!="r" || lines[1]!="h" || lines[3]!="r" || lines[5]!="Exit" ||
            !command.Contains("-NoGui 1 -ExitOnError 1") || !command.Contains("-USB 123456789 -Device "))return 12;
        bool ui=command.Contains("-If SWD -Speed 4000 -AutoConnect 1") && lines[4]=="g";
        if(ui){
            bool first=command.Contains("-Device STM32F407VG ") && lines[2]=="LoadFile image.hex";
            bool second=command.Contains("-Device STM32F103C8 ") && lines[2]=="LoadFile image.bin 0x08000000";
            if(!first && !second)return 14;
        }else if(lines[4]!="h" || !command.Contains("-Device STM32F103C8 -If JTAG -Speed 4000 -JTAGConf -1,-1 -AutoConnect 1"))return 15;
        bool bin=lines[2]==(ui?"LoadFile image.bin 0x08000000":"LoadFile image.bin 0x08002000");
        string image=bin?"image.bin":"image.hex";
        if(!File.Exists(image) || File.ReadAllBytes(image).Length==0)return 13;
        foreach(string line in lines){
            Console.WriteLine("J-Link>"+line);
            if(line.StartsWith("LoadFile")){
                Console.WriteLine("Downloading file ["+image+"]...");
                if(!bin && !ui){Console.Error.WriteLine("Error: verification failed");return 1;}
                Console.WriteLine("O.K.");
            }
        }
        Console.WriteLine("Script processing completed.");
        return 0;
    }
}
