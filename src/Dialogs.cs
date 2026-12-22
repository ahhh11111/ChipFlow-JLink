using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Automation;
using Microsoft.Win32;

namespace ChipFlow {
 public partial class MainShell {
    void Dialog(string title,FrameworkElement body,double width,params Button[] actions){
        if(Monitoring)PauseMonitor();
        cover.Children.Clear();cover.Visibility=On;cover.Background=B("#68112632");
        screen.IsHitTestVisible=false;
        var frame=G("*","a,a,a");frame.Margin=new Thickness(24,18,24,22);
        var head=At(frame,G("*,a"));At(head,T(title,19,Ink,true));
        At(head,IconButton("close",L.CloseDialog,HideDialog,31,17),1);
        body.Margin=new Thickness(0,18,0,0);At(frame,body,0,1);
        var foot=At(frame,H(),0,2);foot.HorizontalAlignment=RightSide;
        if(actions.Length>0)foot.Margin=new Thickness(0,23,0,0);
        foreach(var b in actions){
            if(b==null)continue;
            b.Height=39;b.MinWidth=84;b.Margin=new Thickness(9,0,0,0);foot.Children.Add(b);
        }
        var panel=At(cover,Box(frame,White,16));
        panel.Width=width;panel.HorizontalAlignment=Mid;panel.VerticalAlignment=Centered;
        panel.Effect=new DropShadowEffect{BlurRadius=46,Direction=270,ShadowDepth=12,Opacity=.2,Color=B(Ink).Color};
        KeyboardNavigation.SetTabNavigation(cover,KeyboardNavigationMode.Cycle);
        cover.Focusable=true;cover.Focus();
    }
    void HideDialog(){
        visibleLog=null;cover.Visibility=Off;cover.Children.Clear();screen.IsHitTestVisible=true;Keyboard.ClearFocus();
    }
    Button Cancel(){return ButtonText(L.Cancel,HideDialog);}
    void Notice(string title,string text){
        Dialog(title,Para(text,14),436,ButtonText(L.GotIt,HideDialog,null,"main"));
    }
    void Ask(string title,string text,string action,Action yes){
        Dialog(title,Para(text,14),442,Cancel(),ButtonText(action,()=>{HideDialog();yes();},null,"main"));
    }
    void ConfirmWrite(int? from=null,bool resume=false){
        int row=from??S.Index;
        var f=P.Items[row];var p=db.Choose(PreferredSerial);
        if(f==null || p==null || S.Busy)return;
        var info=G("94,*","36,34,34,34,34");
        string[] labels={L.Firmware,L.ChipModel,L.TargetAddress,L.LinkSpeed,L.UsbProbe};
        string[] values={f.Name,P.Device(f),f.Binary?db.Address(P,f):L.FromFile,P.Port+"   ·   "+P.Speed+" kHz",p.ToString()};
        for(int i=0;i<5;i++){
            At(info,T(labels[i],13,Muted),0,i);
            var value=At(info,T(values[i],14,Ink,true),1,i);value.ToolTip=values[i];
        }
        var preview=Box(info,"#F3F7F8",10);preview.Padding=M(15,10);
        string note=resume?L.ResumeHint:L.ConfirmChecklist+(P.Run?L.ResetAndRun:L.ResetAndHalt)+L.StayConnected;
        int first=from??S.First;
        var body=V(preview);
        if(P.Cycles>1){
            string range=(first+1).ToString("00");
            if(first+1<P.Items.Count)range+="–"+P.Items.Count.ToString("00");
            string cycles=String.Format(L.CycleSummary,range,P.Cycles,(P.Items.Count-first)*P.Cycles);
            if(!from.HasValue && S.Locked)cycles=String.Format(L.CycleDisplay,S.Cycle,P.Cycles)+"  ·  "+cycles;
            var detail=Para(cycles,13.5,Teal);detail.FontWeight=FontWeights.SemiBold;
            body.Children.Add(MarginOf(detail,0,12,0,0));
        }else if(from.HasValue && (row>0 || S.Locked)){
            note=String.Format(L.StartAtNotice,row+1,row,P.Items.Count-row)+"\n"+note;
        }
        if(pref.AutoSwap && (resume || (from.HasValue?P.Cycles>1 || row+1<P.Items.Count:S.HasNext)))note+="\n"+L.AutoNotice;
        string title=resume?String.Format(L.ResumeTitle,row+1):!from.HasValue && S.State==Phase.Failed?
            String.Format(L.RetryNumber,row+1):first>0 || P.Cycles>1?String.Format(L.ConfirmChip,row+1):
            String.Format(L.ConfirmNumber,row+1,P.Items.Count);
        var watch=resume?ButtonText(L.ResumeWatch,()=>{HideDialog();BeginMonitoring();},"swap","accent"):null;
        body.Children.Add(MarginOf(Para(note,14,Sub),0,12,0,0));
        Dialog(title,body,538,Cancel(),watch,
            ButtonText(resume?L.FlashSwapped:L.ConfirmWrite,()=>{HideDialog();WriteCurrent(from);},"play","main"));
    }
    void ChooseList(string title,string[] items,int current,Action<int> accept){
        var list=new ListBox{Height=Math.Min(384,items.Length*41+1)};
        for(int i=0;i<items.Length;i++){
            var t=T(items[i],14,Ink);t.Margin=M(14);var item=Box(t,Clear,0);item.Height=40;list.Items.Add(item);
        }
        list.SelectedIndex=current;
        if(current>=0)list.ScrollIntoView(list.SelectedItem);
        Action choose=()=>{int selected=list.SelectedIndex;if(selected<0)return;HideDialog();accept(selected);};
        list.MouseDoubleClick+=(s,e)=>choose();
        list.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;choose();}};
        Dialog(title,Box(list,White,9,Line,3),342,Cancel(),ButtonText(L.Confirm,choose,null,"main"));
        list.Focus();
    }
    void QuickDialog(){
        if(Frozen || reading || (!device.IsEnabled && cover.Visibility!=On))return;
        if(db.Devices.Count==0){
            Notice(L.MissingCatalog,L.SpecifyCommander);return;
        }
        var query=Input("",100);var note=T("",12,Muted);
        var list=new ListBox{Height=315};
        var help=T(L.SearchHint,13,Muted);help.IsHitTestVisible=false;help.Margin=M(13);
        var search=G();At(search,query);At(search,help);
        var names=new List<string>();
        Action choose=()=>{
            int i=list.SelectedIndex;if(i<0 || i>=names.Count)return;
            HideDialog();Assign(names[i]);
        };
        Action filter=()=>{
            string q=query.Text.Trim();help.Visibility=q==""?On:Off;
            names.Clear();list.Items.Clear();
            Func<string,string,bool> matches=(a,b)=>a.IndexOf(b,StringComparison.OrdinalIgnoreCase)>=0;
            if(q==""){
                foreach(string name in pref.Recent)if(db.Lookup(name)!=null && !names.Contains(name))names.Add(name);
            }
            string[] words=q.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
            var found=db.Devices.Values.Where(d=>words.All(w=>matches(d.Name,w) || matches(d.Vendor,w) || matches(d.Core,w)));
            if(q!="")found=found.OrderBy(d=>d.Name.Equals(q,StringComparison.OrdinalIgnoreCase)?0:d.Name.StartsWith(q,StringComparison.OrdinalIgnoreCase)?1:2).ThenBy(d=>d.Name.Length);
            int recent=names.Count;
            foreach(var d in found.Take(120))if(!names.Contains(d.Name))names.Add(d.Name);
            foreach(string name in names){
                var d=db.Lookup(name);var row=G("*,155");row.Height=51;row.Margin=M(14);
                var n=T(name,14,Ink,true);n.ToolTip=name;
                At(row,V(n,T(d.Vendor,12,Muted)));
                var core=T(d.Core,12,Muted);core.HorizontalAlignment=RightSide;At(row,core,1);list.Items.Add(row);
            }
            if(names.Count>0)list.SelectedIndex=0;
            note.Text=names.Count==0?L.NoDevices:q==""?(recent>0?L.RecentFirst:"")+"J-Link "+db.Version+"   ·   "+db.Devices.Count.ToString("N0")+L.DevicesAndAliases:
                names.Count>=120?L.ResultLimit:String.Format(L.MatchCount,names.Count);
        };
        query.TextChanged+=(s,e)=>filter();filter();
        query.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Enter){choose();e.Handled=true;}
            else if(e.Key==Key.Down || e.Key==Key.Up){
                int i=list.SelectedIndex+(e.Key==Key.Down?1:-1);
                if(i>=0 && i<names.Count){list.SelectedIndex=i;list.ScrollIntoView(list.SelectedItem);}
                e.Handled=true;
            }
        };
        list.MouseDoubleClick+=(s,e)=>{if(ParentOf<ListBoxItem>(e.OriginalSource as DependencyObject)!=null)choose();};
        Dialog(L.DeviceSearch,V(search,MarginOf(note,2,11,0,9),Box(list,White,9,Line,4)),555,
            ButtonText(L.NativeDialog,()=>{HideDialog();DeviceDialog();},"launch","flat"),Cancel(),ButtonText(L.UseModel,choose,null,"main"));
        FocusText(query);
    }
    void SettingsDialog(){
        if(Frozen || reading)return;
        var path=Input(db.Path,1024);path.FontSize=13;
        var browse=ButtonText(L.Browse,()=>{
            var picker=new OpenFileDialog{Title=L.BrowseCommander,Filter="J-Link Commander|JLink.exe",CheckFileExists=true};
            if(picker.ShowDialog(this)==true)path.Text=picker.FileName;
        });
        var pg=G("*,a");At(pg,path);At(pg,MarginOf(browse,8,0,0,0),1);
        var timeout=Input(pref.Timeout.ToString(),4);
        var list=new ListBox{Height=98};
        string selected=PreferredSerial??"";
        var serials=new List<string>{""};
        var labels=new List<string>{L.AutoProbe};
        foreach(var probeItem in db.Probes){serials.Add(probeItem.Serial);labels.Add(probeItem.ToString());}
        if(!serials.Contains(selected)){serials.Add(selected);labels.Add(selected+L.Disconnected);}
        foreach(var name in labels){var label=T(name,13);label.Margin=M(12);var item=Box(label,Clear,0);item.Height=32;list.Items.Add(item);}
        list.SelectedIndex=serials.IndexOf(selected);list.ScrollIntoView(list.SelectedItem);
        var row=G("*,126");At(row,Para(L.DeviceTimeout,13,Sub));
        At(row,timeout,1);
        var soundTests=H(ButtonText(L.ChipDone,()=>Tones.Play(0),"sound"),
            MarginOf(ButtonText(L.BatchDone,()=>Tones.Play(2),"sound"),9,0,9,0),ButtonText(L.Failed,()=>Tones.Play(1),"sound"));
        var warn=Para("",12,Red);warn.Visibility=Off;
        var heading=G("*,a");
        At(heading,T("J-Link Commander   "+db.Version,13,Sub,true));At(heading,ButtonText(L.FindAutomatically,()=>path.Text=Commander.Find(),null,"flat",26),1);
        var body=V(heading,MarginOf(pg,0,6,0,0),MarginOf(T(L.UsbProbe,13,Sub,true),0,17,0,7),Box(list,White,8,Line,3),
            MarginOf(row,0,15,0,0),MarginOf(T(L.TestSound,13,Sub,true),0,16,0,9),soundTests,MarginOf(warn,0,9,0,0));
        Dialog(L.Settings,body,572,Cancel(),ButtonText(L.SaveSettings,()=>{
            int t;
            if(path.Text.Trim()!="" && !Commander.Executable(path.Text.Trim())){warn.Text=L.InvalidCommander;warn.Visibility=On;return;}
            if(!Int32.TryParse(timeout.Text,out t) || t<30 || t>1800){warn.Text=L.InvalidTimeout;warn.Visibility=On;return;}
            pref.Timeout=t;pref.Commander=path.Text.Trim();pref.Serial=serials[Math.Max(0,list.SelectedIndex)];
            if(S.Locked && (pref.Serial!="" || selected!=pref.Serial)){S.Serial=pref.Serial;Remember();}
            SavePreferences();HideDialog();Scan(true);
        },null,"main"));
    }
    void LogDialog(){
        var output=new TextBox{Text=buffer.ToString(),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=Mono,FontSize=13,Background=B("#142B39"),Foreground=B("#DEEEF2"),
            Height=390,Padding=new Thickness(13),VerticalContentAlignment=VerticalAlignment.Top};
        visibleLog=output;
        var label=T(L.LogCaption,13,Muted);
        Button copy=null;
        copy=ButtonText(L.CopyLog,()=>{
            try{Clipboard.SetText(output.Text);label.Text=L.Copied;}catch(Exception){label.Text=L.ClipboardBusy;}
        },"copy");
        var body=V(MarginOf(label,0,0,0,10),output);
        Dialog(L.FlashLog,body,778,ButtonText(L.OpenLogFolder,()=>System.Diagnostics.Process.Start("explorer.exe","\""+store.Logs+"\""),"folder"),copy,ButtonText(L.Close,HideDialog,null,"main"));
        output.Loaded+=(s,e)=>output.ScrollToEnd();
    }
 }
}
