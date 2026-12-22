using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ChipFlow {
 public partial class MainShell {
    static string shots;
    static readonly string ExampleName=L.AppName=="ChipFlow" ? "Controller assembly" : "控制板 · 整机套件";
    static readonly string BackupName=L.AppName=="ChipFlow" ? "Backup workflow" : "备用流程";
    static int rc=1;
    [STAThread] public static int Main(string[] args){
        shots=Path.GetFullPath(args[0]);
        try{
            var path=Path.Combine(shots,"ViewTest-"+Guid.NewGuid().ToString("N"));
            var app=new Application();LoadStyles(app);
            var ui=new MainShell(new Store(path));
            ui.WindowStartupLocation=WindowStartupLocation.Manual;ui.Left=-16000;ui.Top=-16000;
            ui.ShowActivated=false;ui.ShowInTaskbar=false;
            app.DispatcherUnhandledException+=(s,e)=>{Console.Error.WriteLine(e.Exception);rc=1;e.Handled=true;app.Shutdown();};
            ui.ContentRendered+=ui.TestWindow;
            app.Run(ui);
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        return rc;
    }
    void Snap(string name){
        root.UpdateLayout();
        double factor=name=="ready" || name=="empty"?1.5:1.0;
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth*factor),(int)Math.Ceiling(root.ActualHeight*factor),96*factor,96*factor,PixelFormats.Pbgra32);
        bmp.Render(root);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(Path.Combine(shots,name+".png")))encoder.Save(stream);
    }
    static void Require(bool pass,string label){
        if(!pass)throw new Exception("FAIL: "+label);Console.WriteLine("PASS "+label);
    }
    async Task WaitUntil(Func<bool> done){
        for(int i=0;!done();i++){if(i>350)throw new Exception("Window test timed out.");await Task.Delay(60);}
        await Task.Delay(120);
    }
    void Press(Button b){if(!b.IsEnabled)throw new Exception("disabled button");b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    Button LastAction(){
        var frame=(Border)cover.Children[0];var col=(Grid)frame.Child;
        var actions=(StackPanel)col.Children[col.Children.Count-1];return (Button)actions.Children[actions.Children.Count-1];
    }
    async void TestWindow(object sender,EventArgs e){
        ContentRendered-=TestWindow;
        try{
            await WaitUntil(()=>!reading);
            Require(db.Devices.Count>1000,"Commander catalog loaded in WPF");
            // All write requests in this executable must run against the test double.
            string testTool=Path.Combine(store.Root,"JLink.exe");
            File.Copy(Path.Combine(shots,"StubCommander.exe"),testTool);
            db=new Library{Path=testTool,Devices=db.Devices,Version=db.Version,
                Probes=new System.Collections.Generic.List<Probe>{new Probe{Serial="123456789",Product="J-Link"}}};
            Require(footer.ColumnDefinitions.Count==2 && footer.Children.Count==2,"footer contains log and message only");
            pref.Sound=false;RefreshAll();
            Require(!go.IsEnabled && P.Items.Count==0,"empty-state guard");
            pref.Sound=true;RefreshAll();Snap("empty");
            var paths=new[]{"Motor_Control_v2.3.hex","Sensor_Node_01.bin","Display_Driver.elf","Gateway_BLE_v1.2.hex","Relay_Board_02.bin","Power_Control.hex"}.Select(n=>Path.Combine(store.Root,n)).ToArray();
            foreach(var file in paths)File.WriteAllBytes(file,new byte[48310]);
            AddFiles(paths,null);await WaitUntil(()=>!importing);
            Require(P.Items.Count==6 && S.Selected==0,"bulk add");
            Assign("STM32F103C8");Require(P.Device(P.Items[2])=="STM32F103C8","shared model");
            Press(individual);
            string[] chips={"STM32F407VG","STM32F103C8","STM32F407ZG","nRF52832_xxAA","GD32F103C8","STM32F103C8"};
            for(int i=0;i<6;i++){
                queue.SelectedIndex=i;Assign(chips[i]);
                Require(P.Device(P.Items[i])==chips[i] && db.Lookup(chips[i])!=null,"per-device "+i);
            }
            Press(global);Press(individual);Require(P.Device(P.Items[1])==chips[1],"assigned models retained");
            queue.SelectedIndex=1;Require(address.IsEnabled && address.Text=="0x08000000","auto BIN address");
            Move(1,4);Move(4,1);Require(P.Items[1].Name=="Sensor_Node_01.bin","reorder");
            SavePlan(false);
            await Task.Delay(90);
            var name=FindChild<TextBox>(cover);name.Text=ExampleName;Press(LastAction());
            Require(!S.Dirty && Plan.CorrectId(P.Id),"save named flow");
            await Task.Delay(150);Snap("ready");
            QuickDialog();await Task.Delay(100);FindChild<TextBox>(cover).Text="STM32F103C8";await Task.Delay(90);Snap("models");HideDialog();
            SavePlan(true);await Task.Delay(90);FindChild<TextBox>(cover).Text=BackupName;Press(LastAction());
            LibraryDialog();await Task.Delay(100);Snap("flows");
            var libraryList=FindChild<ListBox>(cover);Require(libraryList.Items.Count==2,"saved projects in library");libraryList.SelectedIndex=1;Press(LastAction());
            Require(P.Name==ExampleName,"switch saved flow");
            SettingsDialog();await Task.Delay(100);Snap("settings");HideDialog();
            Require(db.Path==testTool && S.State==Phase.Idle,"isolated test probe, no automatic write");
            Press(go);
            Require(cover.Visibility==On && !S.Busy,"first chip requires explicit confirmation");
            await Task.Delay(100);Snap("confirmation");HideDialog();
            Require(S.State==Phase.Idle && S.Index==0,"closing confirmation does not write");
            pref.Sound=false;Press(go);Press(LastAction());
            Require(S.Busy,"test subprocess in flight");await WaitUntil(()=>!S.Busy && go.IsEnabled);
            Require(S.State==Phase.Swap && S.Index==1 && !addFiles.IsEnabled,"one file and wait");
            pref.Sound=true;RefreshAll();await Task.Delay(100);Snap("waiting");pref.Sound=false;
            Press(go);await WaitUntil(()=>!S.Busy && go.IsEnabled);
            Require(S.State==Phase.Swap && S.Index==2,"manual continue");
            LogDialog();await Task.Delay(100);Snap("logs");HideDialog();
            EndRound();Press(LastAction());Require(S.State==Phase.Idle && S.Index==0,"end round reset");
            pref.Sound=true;
            S.Start();S.Finish(true,"");RefreshAll();await Task.Delay(100);Snap("swap");
            Width=MinWidth;Height=MinHeight;await Task.Delay(200);Snap("small");
            S.Start();S.Finish(false,L.LinkFailed);RefreshAll();await Task.Delay(100);Snap("failed");
            foreach(int k in new[]{0,1,2}){
                using(var wave=new MemoryStream(Tones.Wave(k)))
                using(var player=new System.Media.SoundPlayer(wave)){player.Load();Require(player.IsLoadCompleted,"load PCM sound "+k);}
            }
            Require(Tones.Wave(0).Length>1000 && Tones.Wave(1).Length!=Tones.Wave(2).Length,"three PCM sounds");
            S.Reset();RefreshAll();rc=0;Console.WriteLine("SUCCESS. No target operation.");
        }catch(Exception ex){Console.Error.WriteLine(ex);}
        finally{Application.Current.Shutdown();}
    }
 }
}
