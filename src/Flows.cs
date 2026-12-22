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
    void Protect(Action next){
        if(S.Locked || importing)return;
        if(!S.Dirty){next();return;}
        Dialog(L.KeepChanges,Para("“"+(P.Name==""?L.NewWorkflow:P.Name)+L.UnsavedPrompt,14),472,
            ButtonText(L.Discard,()=>{HideDialog();next();},null,"danger"),Cancel(),ButtonText(L.SaveContinue,()=>{HideDialog();SavePlan(false,next);},null,"main"));
    }
    void ChangePlan(Plan p,bool dirty){
        S=new Session{Plan=p,Practice=S.Practice,Dirty=dirty};Remember();RefreshAll();
        Log(p.Name==""?L.WorkflowCreated:L.WorkflowOpened+p.Name+"   ·   "+L.ChipCount(p.Items.Count));
    }
    void NewPlan(){Protect(()=>ChangePlan(new Plan(),false));}
    void SavePlan(bool copy,Action then=null,bool rename=false){
        if(Frozen)return;
        Action<string> commit=name=>{
            try{
                var data=P.Clone();data.Name=name;
                if(copy || data.Id=="")data.Id=Guid.NewGuid().ToString("N");
                store.Save(data);P.Name=data.Name;P.Id=data.Id;S.Dirty=false;
                HideDialog();Remember();RefreshAll();Log(L.WorkflowSaved+P.Name+"   ·   "+L.ChipCount(P.Items.Count));
                if(then!=null)then();
            }catch(Exception ex){Notice(L.SavePlanFailed,ex.Message);}
        };
        if(!copy && !rename && P.Id!=""){commit(P.Name);return;}
        var value=Input(P.Name==""?"":copy?P.Name.Substring(0,Math.Min(57,P.Name.Length))+L.CopySuffix:P.Name,60);
        var hint=T(L.StorageHint,13,Muted);
        var label=T(L.WorkflowName,13,Sub,true);
        Action confirm=()=>{
            string name=value.Text.Trim();
            if(!Plan.ValidName(name)){hint.Text=L.NameLength;hint.Foreground=B(Red);value.Focus();return;}
            int broken;
            if(store.All(out broken).Any(r=>(copy || r.Plan.Id!=P.Id) && r.Plan.Name.Equals(name,StringComparison.OrdinalIgnoreCase))){
                hint.Text=L.DuplicateName;hint.Foreground=B(Red);return;
            }
            commit(name);
        };
        value.KeyDown+=(s,e)=>{if(e.Key==Key.Enter && !e.IsRepeat){e.Handled=true;confirm();}};
        Dialog(copy?L.SaveNew:rename?L.RenameSave:L.SaveWorkflow,V(label,MarginOf(value,0,8,0,11),hint),473,
            Cancel(),ButtonText(L.Save,confirm,"save","main"));FocusText(value);
    }
    void FlowOptions(){
        var rename=ButtonText(L.RenameSave,()=>SavePlan(false,null,true),"edit","flat");
        rename.IsEnabled=P.Id!="";
        var import=ButtonText(L.Import,()=>ImportPlan(null),"download","flat");import.IsEnabled=!S.Locked;
        PopupMenu(saveAs,new[]{ButtonText(L.SaveAs,()=>SavePlan(true),"copy","flat"),rename,null,import,ButtonText(L.Export,ExportPlan,"upload","flat")},198);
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
    void ImportPlan(string path){
        if(S.Locked || importing)return;
        if(path==null){
            var dlg=new OpenFileDialog{Title=L.OpenPackage,Filter=L.PackageFilter,CheckFileExists=true};
            if(dlg.ShowDialog(this)!=true)return;
            path=dlg.FileName;
        }
        Protect(async ()=>{
            importing=true;RefreshAll();
            try{
                var plan=await Task.Run(()=>store.Import(path));
                int broken;var names=store.All(out broken).Select(r=>r.Plan.Name).ToList();
                string original=plan.Name.Substring(0,Math.Min(plan.Name.Length,50));int number=1;
                while(names.Contains(plan.Name,StringComparer.OrdinalIgnoreCase))plan.Name=original+" ("+(number++)+")";
                ChangePlan(plan,true);
                Log(L.PackageLoaded);
            }catch(Exception ex){Notice(L.ImportFailed,ex.Message);}
            finally{importing=false;RefreshAll();}
        });
    }
    void LibraryDialog(){
        if(importing || S.Locked)return;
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
            Protect(()=>{
                try{var p=Disk.Read<Plan>(store.FlowPath(record.Plan.Id));p.Check(false);ChangePlan(p,false);}
                catch(Exception ex){Notice(L.OpenFailed,ex.Message);}
            });
        };
        open=ButtonText(L.Open,choose,"folder","main");
        del=ButtonText(L.Delete,()=>{
            if(list.SelectedIndex<0)return;
            var item=found[list.SelectedIndex];
            Ask(L.DeleteWorkflow,"“"+item.Plan.Name+L.DeletePrompt,L.ConfirmDelete,()=>{
                try{
                    File.Delete(store.FlowPath(item.Plan.Id));
                    if(item.Plan.Id==P.Id){P.Id="";S.Dirty=true;Remember();RefreshTitle();}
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
                string description=L.ChipCount(p.Items.Count)+"  ·  "+(p.Separate?L.IndividualModels:L.SingleModel)+(models==""?"":"  ·  "+models);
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
