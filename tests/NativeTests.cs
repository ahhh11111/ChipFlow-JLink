using System;
using ChipFlow;

// Optional interactive check using the installed SEGGER picker. No probe connection.
class NativeTests {
    [STAThread] static int Main(string[] args){
        var api=DevicePicker.For(args.Length==0?Commander.Find():args[0]);
        string name=api.NameAt(api.IndexOf("STM32F103C8"));
        if(name!="STM32F103C8")throw new InvalidOperationException("Device lookup failed.");
        Console.WriteLine("PASS: native device lookup. Please select a chip or cancel the dialog.");
        Console.WriteLine("Selection: "+(api.Pick(IntPtr.Zero)??"<cancelled>"));
        return 0;
    }
}
