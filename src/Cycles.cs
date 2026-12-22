using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChipFlow {
 public partial class MainShell {
    bool settingCycles;
    TextBlock continuousLabel;
    FrameworkElement CyclePicker(){
        var grid=G("24,40,24");
        cycleMinus=At(grid,IconButton("min",L.FewerCycles,()=>SetCycles(P.Cycles-1),24,14,Teal));
        cyclePlus=At(grid,IconButton("add",L.MoreCycles,()=>SetCycles(P.Cycles+1),24,14,Teal),2);
        var input=cycleInput=At(grid,Input("",4),1);
        input.Height=28;input.Padding=new Thickness(0);input.FontSize=13;
        input.TextAlignment=TextAlignment.Center;input.FontWeight=FontWeights.SemiBold;
        input.BorderThickness=new Thickness(0);input.Foreground=B(Ink);
        input.ToolTip=L.CycleHint;
        AutomationProperties.SetName(input,L.Cycles);
        var frame=Box(grid,White,8,"#D8E1E7");
        continuousLabel=At(grid,T(L.InfiniteLabel,13,Teal,true));
        Grid.SetColumnSpan(continuousLabel,3);continuousLabel.HorizontalAlignment=Mid;
        input.GotKeyboardFocus+=(s,e)=>{frame.BorderBrush=B(Green);input.SelectAll();};
        input.LostKeyboardFocus+=(s,e)=>{frame.BorderBrush=B("#D8E1E7");UpdateCycles();};
        Func<string,bool> accept=part=>{
            if(String.IsNullOrEmpty(part))return false;
            string text=input.Text.Remove(input.SelectionStart,input.SelectionLength).Insert(input.SelectionStart,part);
            int value;
            return text.Length<=4 && Int32.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out value)
                && value>=1 && value<=Plan.MaxCycles;
        };
        input.PreviewTextInput+=(s,e)=>e.Handled=!accept(e.Text);
        DataObject.AddPastingHandler(input,(s,e)=>{
            if(!accept(e.DataObject.GetData(DataFormats.UnicodeText) as string))e.CancelCommand();
        });
        input.TextChanged+=(s,e)=>{
            if(settingCycles || painting || input.Text.Length==0)return;
            int n;
            if(Int32.TryParse(input.Text,NumberStyles.None,CultureInfo.InvariantCulture,out n) && n>=1 && n<=Plan.MaxCycles)
                SetCycles(n);
            else UpdateCycles();
        };
        input.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Up || e.Key==Key.Down){
                e.Handled=true;SetCycles(P.Cycles+(e.Key==Key.Up?1:-1));input.SelectAll();
            }else if(e.Key==Key.Enter || e.Key==Key.Escape){
                e.Handled=true;UpdateCycles();Keyboard.ClearFocus();
            }
        };
        var label=T(L.Cycles,12.5,Sub,true);label.ToolTip=L.CycleHint;
        cycleForever=Btn(null,ToggleForever,L.Unlimited,White,Line,30);
        cycleForever.Width=32;cycleForever.Padding=new Thickness(0);cycleForever.Tag="8";
        return H(MarginOf(label,0,0,6,0),frame,MarginOf(cycleForever,5,0,0,0));
    }
    int MinimumCycles {get{return S.Locked?(int)Math.Min(S.Cycle,Plan.MaxCycles):1;}}
    bool CanSetCycles {get{return !Frozen && (!S.Locked || S.Cycle<=Plan.MaxCycles);}}
    void ToggleForever(){
        if(!CanSetCycles)return;
        P.RepeatForever=!P.RepeatForever;
        if(!P.RepeatForever)P.Cycles=Math.Max(MinimumCycles,P.Cycles);
        Changed();
    }
    void UpdateCycles(){
        settingCycles=true;
        try{
            bool editable=!Frozen && !S.Locked && !P.RepeatForever;
            cycleInput.Visibility=cyclePlus.Visibility=cycleMinus.Visibility=P.RepeatForever?Off:On;
            continuousLabel.Visibility=P.RepeatForever?On:Off;
            cycleForever.IsEnabled=CanSetCycles;
            cycleForever.Content=T("∞",20,P.RepeatForever?White:Teal,true);
            cycleForever.Background=B(P.RepeatForever?Green:White);
            cycleForever.BorderBrush=B(P.RepeatForever?Green:Line);
            cycleForever.ToolTip=P.RepeatForever?L.LimitCycles:L.Unlimited;
            AutomationProperties.SetName(cycleForever,L.Unlimited+" · "+(P.RepeatForever?L.On:L.Off));
            AutomationProperties.SetHelpText(cycleForever,(string)cycleForever.ToolTip);
            string text=P.Cycles.ToString(CultureInfo.InvariantCulture);
            if(cycleInput.Text!=text)cycleInput.Text=text;
            cycleInput.IsEnabled=editable;
            cycleMinus.IsEnabled=editable && P.Cycles>MinimumCycles;
            cyclePlus.IsEnabled=editable && P.Cycles<Plan.MaxCycles;
        }finally{settingCycles=false;}
    }
    void SetCycles(int value){
        if(!Frozen && !S.Locked && !P.RepeatForever && value>=1 && value<=Plan.MaxCycles && value!=P.Cycles){
            P.Cycles=value;
            bool reset=S.State==Phase.Completed;
            Changed(reset);
            if(!reset)UpdateStatus();
        }
        UpdateCycles();
    }
 }
}
