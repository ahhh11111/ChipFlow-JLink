using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ChipFlow {
 public partial class MainShell {
    ListBox queue;
    TextBlock queueCount,summary;
    Button addFiles,clear,moveUp,moveDown,remove,startHere,flashSwapped;
    Border queueFrame;
    Grid empty,listArea;
    Rectangle dashed;
    const string RowFormat="XinXu.ChipFlow.Row";
    Point dragStart;
    int dragRow=-1;
    static string Filter { get { return L.FileFilter; } }
    void BuildQueue(Grid parent){
        var area=G("*","66,*");
        queueFrame=At(parent,Card(area));
        var head=At(area,G("a,a,*,a,a"));head.Margin=M(21);
        At(head,H(MarginOf(I("queue",20,Teal,2),0,0,9,0),T(L.Queue,16,Ink,true)));
        queueCount=T("0",12,Sub,true);queueCount.TextAlignment=TextAlignment.Center;
        var badge=At(head,Box(queueCount,"#EEF3F6",9),1);badge.Height=21;badge.MinWidth=25;badge.Padding=M(6);badge.Margin=M(9);
        clear=At(head,ButtonText(L.ClearQueue,ClearQueue,null,"flat",32),3);clear.Margin=new Thickness(0,0,6,0);
        addFiles=At(head,ButtonText(L.AddFiles,()=>ChooseFiles(null),"add","main",35),4);addFiles.ToolTip=L.AddHint;
        empty=At(area,G(),0,1);empty.Margin=new Thickness(21,0,21,21);
        empty.Cursor=Cursors.Hand;
        dashed=At(empty,new Rectangle{RadiusX=12,RadiusY=12,Stroke=B("#C9D9DF"),StrokeThickness=1.25,StrokeDashArray=new DoubleCollection{5,5},Fill=B("#FBFDFE")});
        var words=V(Hero(),MarginOf(T(L.DropFiles,18,Ink,true),0,10,0,7),T(L.Formats,13.5,Muted));
        foreach(FrameworkElement el in words.Children)el.HorizontalAlignment=Mid;
        words.Margin=new Thickness(0,0,0,22);
        At(empty,words);
        empty.MouseEnter+=(s,e)=>HighlightDrop(true);
        empty.MouseLeave+=(s,e)=>HighlightDrop(false);
        empty.MouseLeftButtonUp+=(s,e)=>{if(!S.Locked && !importing){e.Handled=true;ChooseFiles(null);}};
        listArea=At(area,G("*","33,*,1,47"),0,1);
        var header=G("57,*,163,75,42");header.Background=B("#F6F8FA");
        At(header,MarginOf(T(L.RowNumber,12,Muted),18,0,0,0));
        At(header,MarginOf(T(L.FileName,12,Muted),8,0,0,0),1);
        At(header,T(L.ChipModel,12,Muted),2);
        At(header,T(L.Status,12,Muted),3);
        At(listArea,header);
        queue=At(listArea,new ListBox{AllowDrop=true},0,1);
        AutomationProperties.SetName(queue,L.Queue);
        queue.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((sender,e)=>{
            var first=queue.Items.Count==0?null:queue.Items[0] as Grid;
            var sv=FindChild<ScrollViewer>(queue);
            double extra=sv!=null && sv.ComputedVerticalScrollBarVisibility==Visibility.Visible ? SystemParameters.VerticalScrollBarWidth : 0;
            if(first!=null && first.ActualWidth>0 && queue.ActualWidth-first.ActualWidth>=0 && queue.ActualWidth-first.ActualWidth<30)
                extra=queue.ActualWidth-first.ActualWidth;
            header.ColumnDefinitions[4].Width=new GridLength(42+extra);
        }));
        queue.SelectionChanged+=(s,e)=>{
            if(painting || queue.SelectedIndex<0)return;
            if(S.Locked && queue.SelectedIndex!=S.Index){queue.SelectedIndex=S.Index;return;}
            S.Selected=queue.SelectedIndex;UpdateConfig();UpdateQueueTools();
        };
        queue.PreviewMouseLeftButtonDown+=(s,e)=>{
            dragRow=-1;
            if(S.Locked || importing || ParentOf<Button>(e.OriginalSource as DependencyObject)!=null)return;
            var row=ParentOf<ListBoxItem>(e.OriginalSource as DependencyObject);
            if(row==null)return;dragRow=queue.ItemContainerGenerator.IndexFromContainer(row);dragStart=e.GetPosition(queue);
        };
        queue.PreviewMouseMove+=(s,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed || dragRow<0 || S.Locked || importing)return;
            if((e.GetPosition(queue)-dragStart).Length<7)return;
            int from=dragRow;dragRow=-1;
            DragDrop.DoDragDrop(queue,new DataObject(RowFormat,from),DragDropEffects.Move);
        };
        queue.DragOver+=(s,e)=>{
            if(!e.Data.GetDataPresent(RowFormat))return;
            var sv=FindChild<ScrollViewer>(queue);
            if(sv!=null){var y=e.GetPosition(queue).Y; if(y<24)sv.LineUp();else if(y>queue.ActualHeight-24)sv.LineDown();}
            e.Effects=DragDropEffects.Move;e.Handled=true;
        };
        queue.Drop+=(s,e)=>{
            if(!e.Data.GetDataPresent(RowFormat) || S.Locked || importing)return;
            var row=ParentOf<ListBoxItem>(e.OriginalSource as DependencyObject);
            int index=row==null?P.Items.Count-1:queue.ItemContainerGenerator.IndexFromContainer(row);
            object data=e.Data.GetData(RowFormat);if(data is int)Move((int)data,index);e.Handled=true;
        };
        queue.PreviewKeyDown+=(s,e)=>{
            if(S.Locked || importing)return;
            if(e.Key==Key.Delete){RemoveAt(S.Selected);e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Alt && (e.SystemKey==Key.Up || e.SystemKey==Key.Down)){
                Move(S.Selected,S.Selected+(e.SystemKey==Key.Up?-1:1));e.Handled=true;
            }
        };
        At(listArea,Rule(),0,2);
        var tools=At(listArea,G("*,a,a,a"),0,3);tools.Margin=M(15);
        summary=At(tools,T(L.DragHint,12,Muted));summary.Margin=M(5);
        startHere=At(tools,ButtonText(L.StartHere,()=>StartAt(S.Selected),"play","accent",32));
        startHere.HorizontalAlignment=LeftSide;
        flashSwapped=At(tools,ButtonText(L.FlashSwapped,()=>{
            if(S.State==Phase.Swap && pref.AutoSwap)WithProbe(()=>WriteCurrent());
        },"play","accent",32));
        flashSwapped.HorizontalAlignment=LeftSide;flashSwapped.ToolTip=L.DirectHint;
        startHere.ToolTip=L.DirectHint;
        moveUp=At(tools,IconButton("up",L.UpHint,()=>Move(S.Selected,S.Selected-1),32,16),1);
        moveDown=At(tools,IconButton("down",L.DownHint,()=>Move(S.Selected,S.Selected+1),32,16),2);
        remove=At(tools,IconButton("remove",L.RemoveHint,()=>RemoveAt(S.Selected),32,16),3);
    }
    static T ParentOf<T>(DependencyObject el) where T:DependencyObject{
        while(el!=null && !(el is T)){
            if(!(el is Visual))return null;
            el=VisualTreeHelper.GetParent(el);
        }return el as T;
    }
    static T FindChild<T>(DependencyObject parent) where T:DependencyObject{
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
            var v=VisualTreeHelper.GetChild(parent,i);if(v is T)return (T)v;
            var nested=FindChild<T>(v);if(nested!=null)return nested;
        }return null;
    }
    void HighlightDrop(bool highlight){
        if(S.Locked || importing)highlight=false;
        dashed.Stroke=B(highlight?"#21AF94":"#C9D9DF");dashed.Fill=B(highlight?"#F0FCF8":"#FBFDFE");
        queueFrame.BorderBrush=B(highlight?"#5CCBB4":Line);
    }
    void DragFiles(object sender,DragEventArgs e){
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        bool ok=!S.Locked && !importing && cover.Visibility!=On;
        HighlightDrop(ok);e.Handled=true;e.Effects=ok?DragDropEffects.Copy:DragDropEffects.None;
    }
    void DropFiles(object sender,DragEventArgs e){
        HighlightDrop(false);if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        e.Handled=true;if(S.Locked || importing || cover.Visibility==On)return;
        string[] paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths==null)return;
        if(paths.Length==1 && paths[0].EndsWith(".xflow",StringComparison.OrdinalIgnoreCase))ImportPlan(paths[0]);
        else AddFiles(paths,null);
    }
    void ChooseFiles(int? replace){
        if(S.Locked || importing)return;
        var picker=new OpenFileDialog{Title=replace.HasValue?L.Replace:L.AddFiles,Filter=Filter,Multiselect=!replace.HasValue,CheckFileExists=true};
        if(picker.ShowDialog(this)==true)AddFiles(picker.FileNames,replace);
    }
    async void AddFiles(string[] paths,int? replace){
        if(importing || S.Locked || paths.Length==0)return;
        if(!replace.HasValue && paths.Length+P.Items.Count>Plan.Limit){Notice(L.QueueFull,L.QueueLimit);return;}
        importing=true;RefreshAll();
        try{
            var files=await System.Threading.Tasks.Task.Run(()=>paths.Select(store.Add).ToList());
            if(replace.HasValue){
                int i=replace.Value;var old=P.Items[i];var next=files[0];next.Chip=old.Chip;
                if(next.Binary && old.Binary)next.Address=old.Address;
                P.Items[i]=next;S.Selected=i;
            }else{
                int start=P.Items.Count;
                P.Items.AddRange(files);
                S.Selected=start;
            }
            Log(replace.HasValue?L.Replaced+files[0].Name:L.Added+files.Count+L.AddedHint);
            Changed(false);
        }catch(Exception ex){Notice(L.AddFailed,ex.Message);}
        finally{importing=false;RefreshAll();}
    }
    void Move(int src,int dst){
        if(S.Locked || importing || src==dst || src<0 || src>=P.Items.Count || dst<0 || dst>=P.Items.Count)return;
        var file=P.Items[src];P.Items.RemoveAt(src);P.Items.Insert(dst,file);S.Selected=dst;Changed();
    }
    void RemoveAt(int i){
        if(S.Locked || importing || i<0 || i>=P.Items.Count)return;
        P.Items.RemoveAt(i);S.Selected=Math.Max(0,Math.Min(i,P.Items.Count-1));Changed();
    }
    void ClearQueue(){
        if(S.Locked || importing || P.Items.Count==0)return;
        Ask(L.ConfirmClear,L.ClearPrompt+P.Items.Count+L.ClearDetail,L.ClearAll,()=>{
            P.Items.Clear();S.Selected=0;Changed();
        });
    }
    void RowMenu(int index,Button owner){
        if(Frozen)return;
        var from=ButtonText(L.StartHere,()=>StartAt(index),"play","flat");from.IsEnabled=!reading;
        if(S.Locked){PopupMenu(owner,new[]{from},196);return;}
        queue.SelectedIndex=index;
        var up=ButtonText(L.Up,()=>Move(index,index-1),"up","flat");up.IsEnabled=index>0;
        var down=ButtonText(L.Down,()=>Move(index,index+1),"down","flat");down.IsEnabled=index+1<P.Items.Count;
        var copy=ButtonText(L.Duplicate,()=>{
            P.Items.Insert(index+1,P.Items[index].Copy());S.Selected=index+1;Changed();
        },"copy","flat");copy.IsEnabled=P.Items.Count<Plan.Limit;
        PopupMenu(owner,new[]{from,null,ButtonText(L.Replace,()=>ChooseFiles(index),"refresh","flat"),copy,up,down,null,
            ButtonText(L.Remove,()=>RemoveAt(index),"remove","danger")},196);
    }
    void UpdateQueueTools(){
        bool ok=!S.Locked && !importing;
        remove.IsEnabled=ok;moveUp.IsEnabled=ok && S.Selected>0;
        moveDown.IsEnabled=ok && S.Selected+1<P.Items.Count;
        bool canStart=ok && S.Selected>0 && S.Selected<P.Items.Count;
        startHere.Visibility=canStart?On:Off;startHere.IsEnabled=canStart && !reading;
        if(canStart){
            string caption=String.Format(L.StartSelected,S.Selected+1);
            startHere.Content=H(MarginOf(I("play",14,Teal),0,0,7,0),T(caption,13,Teal,true));
            AutomationProperties.SetName(startHere,caption);
        }
        bool swapped=S.State==Phase.Swap && pref.AutoSwap && !Frozen && db.Issue(P,S.Current)=="";
        flashSwapped.Visibility=swapped?On:Off;
        flashSwapped.IsEnabled=swapped && !reading && DateTime.UtcNow>=nextAllowed;
        summary.Visibility=canStart || swapped?Off:On;
        summary.Text=Retrying?L.RetryGuard:Monitoring?VoltageStatus():S.Locked?L.OrderLocked:L.OrderHint;
    }
    void RefreshQueue(){
        bool any=P.Items.Count!=0;
        queueCount.Text=P.Items.Count.ToString();
        empty.Visibility=any?Off:On;listArea.Visibility=any?On:Off;
        addFiles.IsEnabled=!S.Locked && !importing;
        clear.Visibility=any?On:Off;clear.IsEnabled=addFiles.IsEnabled;
        HighlightDrop(false);
        var old=painting;painting=true;
        try{
            while(queue.Items.Count>P.Items.Count)queue.Items.RemoveAt(queue.Items.Count-1);
            for(int i=0;i<P.Items.Count;i++){
                if(i>=queue.Items.Count)queue.Items.Add(new Grid());
                UpdateRow(i);
            }
            if(any){
                queue.SelectedIndex=S.Selected;
                if(queue.SelectedItem!=null)queue.ScrollIntoView(queue.SelectedItem);
            }
        }finally{painting=old;}
        UpdateQueueTools();
    }
    void UpdateRow(int i){
        if(i<0 || i>=P.Items.Count || i>=queue.Items.Count)return;
        var outer=(Grid)queue.Items[i];
        var f=P.Items[i];bool current=i==S.Index;
        string model=P.Device(f),addr=db.Address(P,f),issue=db.Issue(P,f);
        string token=String.Join(":",f.Name,f.Hash,model,addr,issue,S.State.ToString(),S.Index.ToString(),S.First.ToString(),S.Cycle.ToString(),P.Separate.ToString(),Frozen.ToString(),i.ToString());
        if((string)outer.Tag==token)return;
        outer.Tag=token;outer.Children.Clear();
        var row=At(outer,G("57,*,163,75,42"));row.Height=63;
        At(row,H(MarginOf(I("drag",14,"#AABAC6"),5,0,3,0),T((i+1).ToString("00"),12,Muted,true)));
        var file=At(row,G("40,*"),1);
        string tint=f.Binary?"#526CA9":f.Extension==".hex"?Teal:"#8056A5";
        var sym=At(file,Box(I("image",20,tint),f.Binary?"#EBF0FB":f.Extension==".hex"?"#DCF3EC":"#F0EAF8",8));sym.Width=33;sym.Height=36;sym.HorizontalAlignment=LeftSide;
        string extra=f.Binary?"  ·  "+(addr==""?L.NeedsAddress:addr):"";
        var title=T(f.Name,14,Ink,true);title.ToolTip=f.Name+"\nSHA-256  "+f.Hash;
        var subtitle=T(Firmware.Size(f.Length)+extra,12,Muted);
        At(file,MarginOf(V(title,MarginOf(subtitle,0,3,0,0)),3,0,11,0),1);
        var modelField=G("*,16");var modelText=At(modelField,T(model==""?L.PickModel:model,13,model==""?Teal:Ink,model==""));
        modelText.ToolTip=model==""?L.ChooseModel:model;
        At(modelField,I("chev",13,Muted),1);
        var pick=At(row,Btn(modelField,()=>{queue.SelectedIndex=i;DeviceDialog();},model==""?L.PickModel:model,Clear,null,34),2);
        pick.Margin=new Thickness(-5,0,11,0);pick.Padding=M(4);pick.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        pick.IsEnabled=!Frozen && (!S.Locked || current && (P.Separate || S.Done==0));
        Border status;
        if(i<S.First)status=TagText(L.Skipped,Muted,"#F1F3F5");
        else if(i<S.Index)status=TagText(L.Done,Teal,"#DBF5E9");
        else if(current && Retrying)status=TagText(L.RetryPending,Orange,"#FFF0D4");
        else if(current && S.Busy)status=TagText(L.Writing,Teal,"#CEF4EC");
        else if(current && S.State==Phase.Failed)status=TagText(L.Failed,Red,"#FDE8E7");
        else if(current && S.State==Phase.Swap)status=TagText(L.Swap,Orange,"#FFF0D4");
        else if(issue!="")status=TagText(model==""?L.NeedsSetup:L.Check,Orange,"#FFF4DB");
        else status=TagText(L.Ready,Sub,"#EEF2F6");
        if(issue!="")status.ToolTip=issue;At(row,status,3);
        Button more=null;more=At(row,IconButton("more",L.FileActions,()=>RowMenu(i,more),30,16),4);
        more.IsEnabled=!Frozen;
    }
 }
}
