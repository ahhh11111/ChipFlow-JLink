using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace ChipFlow {
 public partial class MainShell {
    bool CanSwitch(){
        return !S.Locked && !importing && (!S.Dirty || Remember());
    }
    void ChangePlan(Plan plan,bool create=false){
        var next=new Session{Plan=plan};
        if(create){
            store.Identify(plan);
            store.Save(plan);
        }
        store.Persist(next);
        S=next;RefreshAll();
        Log(plan.Name==""?L.WorkflowCreated:L.WorkflowOpened+plan.Name+"   ·   "+L.ChipCount(plan.Items.Count));
    }
    void NewPlan(){
        if(!CanSwitch())return;
        try{ChangePlan(new Plan{AutoSpeed=true});}
        catch(Exception ex){Notice(L.OpenFailed,ex.Message);}
    }
    void NamePlan(bool copy){
        if(Frozen || (copy && (S.Locked || P.Id=="")) || (S.Dirty && !Remember()))return;
        string initial=P.Name;
        try{if(copy)initial=store.UniqueName(P.Name,L.CopySuffix);}
        catch(Exception ex){Notice(L.SavePlanFailed,ex.Message);return;}
        var value=Input(initial,60);
        var hint=T("",13,Red);hint.Visibility=Off;
        var label=T(L.WorkflowName,13,Sub,true);
        Action confirm=()=>{
            string name=value.Text.Trim();
            if(!Plan.ValidName(name)){hint.Text=L.NameLength;hint.Visibility=On;value.Focus();return;}
            try{
                int broken;
                if(store.All(out broken).Any(r=>(copy || r.Plan.Id!=P.Id) && r.Plan.Name.Equals(name,StringComparison.OrdinalIgnoreCase))){
                    hint.Text=L.DuplicateName;hint.Visibility=On;value.Focus();return;
                }
                HideDialog();
                if(copy){
                    var plan=P.Clone();plan.Name=name;plan.Id="";
                    ChangePlan(plan,true);
                }else if(name!=P.Name){
                    P.Name=name;S.Dirty=true;Remember();RefreshTitle();
                }
            }catch(Exception ex){Notice(L.SavePlanFailed,ex.Message);}
        };
        value.KeyDown+=(s,e)=>{if(e.Key==Key.Enter && !e.IsRepeat){e.Handled=true;confirm();}};
        Dialog(copy?L.CopyWorkflow:L.Rename,V(label,MarginOf(value,0,8,0,0),MarginOf(hint,0,10,0,0)),473,
            Cancel(),ButtonText(L.Confirm,confirm,null,"main"));FocusText(value);
    }
    void FlowOptions(){
        var rename=ButtonText(L.Rename,()=>NamePlan(false),"edit","flat");
        var copy=ButtonText(L.CopyWorkflow,()=>NamePlan(true),"copy","flat");copy.IsEnabled=P.Id!="" && !S.Locked;
        var import=ButtonText(L.Import,()=>ImportPlan(null),"download","flat");import.IsEnabled=!S.Locked;
        PopupMenu(flowMenu,new[]{rename,copy,null,import,ButtonText(L.Export,ExportPlan,"upload","flat")},198);
    }
    static string SafeFileName(string name){
        return new string(name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray()).TrimEnd(' ','.');
    }
    async void ExportPlan(){
        if(Frozen)return;
        var p=P.Clone();if(p.Name=="")p.Name=L.NewWorkflow;
        var dlg=new SaveFileDialog{Title=L.ExportWithFiles,FileName=SafeFileName(p.Name)+".xflow",Filter=L.PackageFilter,DefaultExt=".xflow",AddExtension=true};
        if(dlg.ShowDialog(this)!=true)return;
        importing=true;RefreshAll();
        try{string file=dlg.FileName;await Task.Run(()=>store.Export(p,file));Log(L.Exported+file);}
        catch(Exception ex){Notice(L.ExportFailed,ex.Message);}
        finally{importing=false;RefreshAll();}
    }
    async void ImportPlan(string path){
        if(!CanSwitch())return;
        if(path==null){
            var dlg=new OpenFileDialog{Title=L.OpenPackage,Filter=L.PackageFilter,CheckFileExists=true};
            if(dlg.ShowDialog(this)!=true)return;
            path=dlg.FileName;
        }
        importing=true;RefreshAll();
        try{
            var plan=await Task.Run(()=>store.Import(path));
            ChangePlan(plan,true);
        }catch(Exception ex){Notice(L.ImportFailed,ex.Message);}
        finally{importing=false;RefreshAll();}
    }
    void LibraryDialog(){
        if(!CanSwitch())return;
        int broken;var records=store.All(out broken);
        var search=Input("",60);var hint=T(L.WorkflowQuery,13,Muted);hint.IsHitTestVisible=false;hint.Margin=M(13);
        var bar=G();At(bar,search);At(bar,hint);
        var list=new ListBox{Height=315};
        var note=T(String.Format(L.WorkflowCount,records.Count)+(broken==0?"":String.Format(L.UnreadableCount,broken)),13,Muted);
        var found=new List<Record>();
        Button open=null,del=null;
        var blank=V(T(L.LibraryEmpty,16,Sub,true),MarginOf(T(L.LibraryEmptyHint,13,Muted),0,8,0,0));
        blank.HorizontalAlignment=Mid;
        foreach(FrameworkElement child in blank.Children)child.HorizontalAlignment=Mid;
        var frame=G();At(frame,list);At(frame,blank);
        Action choose=()=>{
            if(list.SelectedIndex<0)return;
            var record=found[list.SelectedIndex];
            HideDialog();
            try{
                var p=Disk.Read<Plan>(store.FlowPath(record.Plan.Id));
                p.Check(false);
                if(p.Id!=record.Plan.Id)throw new InvalidDataException(L.BadId);
                ChangePlan(p);
            }catch(Exception ex){Notice(L.OpenFailed,ex.Message);}
        };
        open=ButtonText(L.Open,choose,"folder","main");
        del=ButtonText(L.Delete,()=>{
            if(list.SelectedIndex<0)return;
            var item=found[list.SelectedIndex];
            Ask(L.DeleteWorkflow,"“"+item.Plan.Name+L.DeletePrompt,L.ConfirmDelete,()=>{
                try{
                    S=store.Remove(S,item.Plan.Id);RefreshAll();
                    Log(L.Removed+item.Plan.Name);LibraryDialog();
                }catch(Exception ex){Notice(L.DeleteFailed,ex.Message);}
            });
        },"remove","danger");
        list.SelectionChanged+=(s,e)=>{open.IsEnabled=del.IsEnabled=list.SelectedIndex>=0;};
        Action fill=()=>{
            found.Clear();list.Items.Clear();
            string q=search.Text.Trim();hint.Visibility=q==""?On:Off;
            foreach(var rec in records){
                var p=rec.Plan;
                string models=p.Separate?String.Join(" / ",p.Items.Select(f=>f.Chip).Where(n=>n!="").Distinct()):p.Chip;
                if(q!="" && (p.Name+" "+models).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;
                found.Add(rec);
                var row=G("43,*,116");row.Height=69;row.Margin=M(13);
                var ic=At(row,Box(I("flow",20,Teal),Foam,9));ic.Width=34;ic.Height=34;ic.HorizontalAlignment=LeftSide;
                var title=T(p.Name,15,Ink,true);title.ToolTip=p.Name;
                string description=L.ChipCount(p.Items.Count)+(p.RepeatForever?"  ·  "+L.Unlimited:p.Cycles>1?String.Format(L.RepeatInfo,p.Cycles):"")+"  ·  "+(p.Separate?L.IndividualModels:L.SingleModel)+(models==""?"":"  ·  "+models);
                var desc=T(description,12.5,Muted);desc.ToolTip=description;
                At(row,MarginOf(V(title,MarginOf(desc,0,4,0,0)),0,0,8,0),1);
                var when=At(row,T(rec.Time.ToString("yyyy-MM-dd HH:mm"),12,Muted),2);when.HorizontalAlignment=RightSide;
                list.Items.Add(row);
            }
            blank.Visibility=found.Count==0?On:Off;
            ((TextBlock)blank.Children[0]).Text=q==""?L.LibraryEmpty:L.NoWorkflows;
            ((TextBlock)blank.Children[1]).Text=q==""?L.LibraryEmptyHint:L.TryAnotherQuery;
            open.IsEnabled=del.IsEnabled=found.Count>0;
            if(found.Count>0)list.SelectedIndex=Math.Max(0,found.FindIndex(rec=>rec.Plan.Id==P.Id));
        };
        search.TextChanged+=(s,e)=>fill();fill();
        search.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;choose();}};
        list.MouseDoubleClick+=(s,e)=>{if(ParentOf<ListBoxItem>(e.OriginalSource as DependencyObject)!=null)choose();};
        Dialog(L.Library,V(bar,MarginOf(note,0,11,0,10),Box(frame,White,10,Line,3)),620,del,
            ButtonText(L.Import,()=>{HideDialog();ImportPlan(null);},"download"),open);
        FocusText(search);
    }
 }
}
