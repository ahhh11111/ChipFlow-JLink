using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChipFlow {
 public partial class MainShell {
    bool settingCycles;
    FrameworkElement CyclePicker(){
        var grid=G("28,42,28");
        cycleMinus=At(grid,IconButton("min",L.FewerCycles,()=>SetCycles(P.Cycles-1),28,14,Teal));
        cyclePlus=At(grid,IconButton("add",L.MoreCycles,()=>SetCycles(P.Cycles+1),28,14,Teal),2);
        var input=cycleInput=At(grid,Input("",4),1);
        input.Height=28;input.Padding=new Thickness(0);input.FontSize=13;
        input.TextAlignment=TextAlignment.Center;input.FontWeight=FontWeights.SemiBold;
        input.BorderThickness=new Thickness(0);input.Foreground=B(Ink);
        input.ToolTip=L.CycleHint;
        AutomationProperties.SetName(input,L.Cycles);
        var frame=Box(grid,White,8,"#D8E1E7");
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
        return H(MarginOf(label,0,0,8,0),frame);
    }
    void UpdateCycles(){
        settingCycles=true;
        try{
            bool editable=!Frozen && !S.Locked;
            string text=P.Cycles.ToString(CultureInfo.InvariantCulture);
            if(cycleInput.Text!=text)cycleInput.Text=text;
            cycleInput.IsEnabled=editable;
            cycleMinus.IsEnabled=editable && P.Cycles>1;
            cyclePlus.IsEnabled=editable && P.Cycles<Plan.MaxCycles;
        }finally{settingCycles=false;}
    }
    void SetCycles(int value){
        if(!Frozen && !S.Locked && value>=1 && value<=Plan.MaxCycles && value!=P.Cycles){
            P.Cycles=value;
            bool reset=S.State==Phase.Completed;
            Changed(reset);
            if(!reset)UpdateStatus();
        }
        UpdateCycles();
    }
 }
}
