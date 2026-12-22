using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;
using System.Windows.Media.Effects;

namespace ChipFlow {
 public class Ui : Window {
    protected const string Ink="#142F3F",Sub="#526779",Muted="#718595",Light="#92A3AF",Line="#DFE6EB",
        Mint="#088873",Teal="#087F70",Green="#0C9C85",Foam="#E5F7F1",Orange="#AF690C",Red="#C0444A",White="#FFFFFF",Clear="Transparent";
    protected const HorizontalAlignment LeftSide=HorizontalAlignment.Left,RightSide=HorizontalAlignment.Right,Mid=HorizontalAlignment.Center;
    protected const VerticalAlignment Centered=VerticalAlignment.Center;
    protected const Visibility On=Visibility.Visible,Off=Visibility.Collapsed;
    protected static readonly FontFamily Mono=new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");
    protected static readonly FontFamily NormalFont=new FontFamily("Segoe UI, Microsoft YaHei UI");
    static readonly Dictionary<string,SolidColorBrush> cache=new Dictionary<string,SolidColorBrush>();
    protected static SolidColorBrush B(string s){
        SolidColorBrush b;
        if(!cache.TryGetValue(s,out b)){
            b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));b.Freeze();cache[s]=b;
        }
        return b;
    }
    protected static Thickness M(double h,double v=0){return new Thickness(h,v,h,v);}
    protected static GridLength Len(string s){
        return s=="*" ? new GridLength(1,GridUnitType.Star) : s=="a" ? GridLength.Auto : new GridLength(Double.Parse(s,CultureInfo.InvariantCulture));
    }
    protected static Grid G(string cols="*",string rows="*"){
        var g=new Grid();
        foreach(string s in cols.Split(','))g.ColumnDefinitions.Add(new ColumnDefinition{Width=Len(s)});
        foreach(string s in rows.Split(','))g.RowDefinitions.Add(new RowDefinition{Height=Len(s)});
        return g;
    }
    protected static T At<T>(Grid g,T el,int col=0,int row=0,int span=1) where T:UIElement{
        Grid.SetColumn(el,col);Grid.SetRow(el,row);if(span>1)Grid.SetColumnSpan(el,span);
        g.Children.Add(el);return el;
    }
    protected static T MarginOf<T>(T el,double l,double t,double r,double b) where T:FrameworkElement{el.Margin=new Thickness(l,t,r,b);return el;}
    protected static StackPanel H(params UIElement[] parts){
        var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=Centered};foreach(var e in parts)if(e!=null)p.Children.Add(e);return p;
    }
    protected static StackPanel V(params UIElement[] parts){
        var p=new StackPanel{Orientation=Orientation.Vertical,VerticalAlignment=Centered};foreach(var e in parts)if(e!=null)p.Children.Add(e);return p;
    }
    protected static TextBlock T(string s,double size=14,string fg=Ink,bool bold=false){
        return new TextBlock{Text=s,Foreground=B(fg),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=Centered,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    protected static TextBlock Para(string s,double size=13,string fg=Sub){
        var t=T(s,size,fg); t.TextWrapping=TextWrapping.Wrap; t.LineHeight=size+8;return t;
    }
    protected static Border Box(UIElement child=null,string bg=White,double radius=10,string line=null,double padding=0){
        var b=new Border{Child=child,Background=B(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding)};
        if(line!=null){b.BorderBrush=B(line);b.BorderThickness=new Thickness(1);}
        return b;
    }
    protected static Border Card(UIElement child){
        var b=Box(child,White,15,Line);
        b.Effect=new DropShadowEffect{BlurRadius=7,Direction=270,ShadowDepth=2,Opacity=.027,Color=B("#142F3F").Color};
        return b;
    }
    protected static Border TagText(string text,string fg,string bg){
        var tag=Box(T(text,12,fg,true),bg,6);tag.HorizontalAlignment=LeftSide;tag.Padding=M(9,3);tag.VerticalAlignment=Centered;return tag;
    }
    protected static Border Rule(bool vertical=false){
        var r=Box(null,Line,0);if(vertical){r.Width=1;r.Height=20;r.Margin=M(10);}else r.Height=1;return r;
    }
    public static readonly Dictionary<string,string> Icons=new Dictionary<string,string>{
        {"add","M12,5 V19 M5,12 H19"},
        {"chev","M6,9 L12,15 18,9"},
        {"up","M5,14 L12,7 19,14"},
        {"down","M5,10 L12,17 19,10"},
        {"right","M9,6 L15,12 9,18"},
        {"arrow","M4,12 H20 M14,6 L20,12 14,18"},
        {"launch","M14,4 H20 V10 M20,4 L11,13 M10,5 H6 Q4,5 4,7 V18 Q4,20 6,20 H17 Q19,20 19,18 V14"},
        {"save","M5,3 H16 L21,8 V19 Q21,21 19,21 H5 Q3,21 3,19 V5 Q3,3 5,3 Z M8,3 V9 H15 V3 M7,20 V14 H17 V20"},
        {"library","M4,20 V4 M8,20 V4 M12,20 V7 M15,5 L18.6,4 22,19 18.4,20 Z"},
        {"folder","M3,8 V6 Q3,4 5,4 H10 L12.5,7 H19 Q21,7 21,9 V10 M3,8 V18 Q3,20 5,20 H18 Q20,20 20.5,18 L22,11 H6 L4,19"},
        {"flow","M4,3 H9 Q10,3 10,4 V9 Q10,10 9,10 H4 Q3,10 3,9 V4 Q3,3 4,3 Z M15,14 H20 Q21,14 21,15 V20 Q21,21 20,21 H15 Q14,21 14,20 V15 Q14,14 15,14 Z M6.5,10 V14 Q6.5,17.5 10,17.5 H14"},
        {"queue","M9,5 H21 M9,12 H21 M9,19 H21 M3,5 H4 M3,12 H4 M3,19 H4"},
        {"sound","M3,9 H7 L12,5 V19 L7,15 H3 Z M16,8 Q19.5,12 16,16 M19,5 Q25,12 19,19"},
        {"mute","M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 L22,15 M22,9 L16,15"},
        {"refresh","M20,9 A8.5,8.5 0 0 0 5,6.8 L3.5,9 M3.5,4 V9 H8.5 M4,15 A8.5,8.5 0 0 0 19,17.2 L20.5,15 M20.5,20 V15 H15.5"},
        {"settings","M9.6,4 L10.4,2 H13.6 L14.4,4 16.2,4.8 18.3,4 20.3,6.2 19.6,8.4 20.4,10.1 22,11 V14 L20,14.6 19.2,16.5 20,18.4 17.6,20.4 15.7,19.6 14,20.3 13.2,22 H10 L9.2,20 7.5,19.2 5.6,20 3.6,17.7 4.4,15.5 3.6,14 2,13.2 V10 L4,9.2 4.8,7.5 4,5.6 6.4,3.6 8.2,4.5 Z M15.5,12 A3.5,3.5 0 1 0 8.5,12 A3.5,3.5 0 1 0 15.5,12"},
        {"config","M3,6 H13 M17,6 H21 M3,12 H7 M11,12 H21 M3,18 H14 M18,18 H21 M13,6 A2,2 0 1 0 17,6 A2,2 0 1 0 13,6 M7,12 A2,2 0 1 0 11,12 A2,2 0 1 0 7,12 M14,18 A2,2 0 1 0 18,18 A2,2 0 1 0 14,18"},
        {"close","M5,5 L19,19 M19,5 L5,19"},
        {"min","M4,12 H20"}, {"max","M5,5 H19 V19 H5 Z"}, {"restore","M4,8 H16 V20 H4 Z M8,8 V4 H20 V16 H16"},
        {"chip","M7,5 H17 Q19,5 19,7 V17 Q19,19 17,19 H7 Q5,19 5,17 V7 Q5,5 7,5 Z M9,9 H15 V15 H9 Z M9,2 V5 M15,2 V5 M9,19 V22 M15,19 V22 M2,9 H5 M2,15 H5 M19,9 H22 M19,15 H22"},
        {"link","M4,11 L9,6 M8,15 L13,10 M15,3 L21,9 M18,6 L13,11 M9,7 L17,15 13,19 Q10,22 7,19 L5,17 Q2,14 5,11 L9,7 M6,18 L2,22"},
        {"search","M17.5,10.5 A7,7 0 1 0 3.5,10.5 A7,7 0 1 0 17.5,10.5 M16,16 L21,21"},
        {"play","M6,4 Q6,2 8,3 L21,11 Q22,12 21,13 L8,21 Q6,22 6,20 Z"},
        {"check","M4,12 L9.5,17.5 20,6.5"},
        {"checkCircle","M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 M7.5,12 L11,15.5 16.5,9"},
        {"alert","M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 M12,7 V13 M12,16 V16.3"},
        {"info","M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 M12,11 V16 M12,7.5 V7.9"},
        {"log","M4,4 H20 Q22,4 22,6 V18 Q22,20 20,20 H4 Q2,20 2,18 V6 Q2,4 4,4 Z M6.5,9 L9.5,12 6.5,15 M12,15 H17"},
        {"more","M5,12 A1.5,1.5 0 1 0 2,12 A1.5,1.5 0 1 0 5,12 M13.5,12 A1.5,1.5 0 1 0 10.5,12 A1.5,1.5 0 1 0 13.5,12 M22,12 A1.5,1.5 0 1 0 19,12 A1.5,1.5 0 1 0 22,12"},
        {"edit","M4,16 L16,4 Q17.5,2.5 19,4 L20,5 Q21.5,6.5 20,8 L8,20 3,21 Z M14,6 L18,10"},
        {"copy","M10,8 H19 Q21,8 21,10 V19 Q21,21 19,21 H10 Q8,21 8,19 V10 Q8,8 10,8 Z M4,16 Q3,16 3,14 V5 Q3,3 5,3 H14 Q16,3 16,5"},
        {"remove","M3,6 H21 M9,6 V3 H15 V6 M6,6 L7,19 Q7,21 9,21 H15 Q17,21 17,19 L18,6 M10,10 V17 M14,10 V17"},
        {"upload","M12,16 V3 M6.5,8.5 L12,3 17.5,8.5 M4,15 V19 Q4,21 6,21 H18 Q20,21 20,19 V15"},
        {"download","M12,3 V16 M6.5,10.5 L12,16 17.5,10.5 M4,15 V19 Q4,21 6,21 H18 Q20,21 20,19 V15"},
        {"swap","M4,7 H20 L15,2 M20,17 H4 L9,22"},
        {"bolt","M14,2 L4,14 H11 L10,22 20,10 H13 Z"},
        {"wait","M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 M12,6 V12 L16,14"},
        {"code","M8,7 L3,12 8,17 M16,7 L21,12 16,17 M14,4 L10,20"},
        {"image","M5,3 H14 L20,9 V20 Q20,21 19,21 H5 Q4,21 4,20 V4 Q4,3 5,3 Z M14,3 V9 H20 M10,12 L8,14.5 10,17 M14,12 L16,14.5 14,17"},
        {"test","M8,3 H16 M10,3 V9 L3.5,19 Q2.5,21 5,21 H19 Q21.5,21 20.5,19 L14,9 V3 M7.5,13 H16.5"},
        {"drag","M9,5 h.1 M9,12 h.1 M9,19 h.1 M15,5 h.1 M15,12 h.1 M15,19 h.1"}
    };
    protected static Viewbox I(string key,double size=18,string color=Sub,double weight=1.8){
        var c=new Canvas{Width=24,Height=24};
        bool fill=key=="more" || key=="play";
        var path=new Path{Data=Geometry.Parse(Icons[key]),Stroke=fill?null:B(color),Fill=fill?B(color):null,StrokeThickness=key=="drag"?3.5:weight,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
        c.Children.Add(path);return new Viewbox{Width=size,Height=size,Child=c,VerticalAlignment=Centered,Stretch=Stretch.Uniform};
    }
    protected Button Btn(object content,Action click,string tip=null,string bg=Clear,string line=null,double height=36){
        var b=new Button{Style=(Style)FindResource("ButtonStyle"),Content=content,Height=height,BorderBrush=B(line??Clear),Background=B(bg)};
        if(click!=null)b.Click+=(s,e)=>{e.Handled=true;click();};
        if(tip!=null){b.ToolTip=tip;AutomationProperties.SetName(b,tip);ToolTipService.SetInitialShowDelay(b,350);}
        return b;
    }
    protected Button ButtonText(string title,Action click,string key=null,string kind="outline",double height=36){
        string fg=kind=="main"?White:kind=="accent"?Teal:kind=="danger"?Red:Ink;
        var content=H(key==null?null:MarginOf(I(key,17,fg),0,0,7,0),T(title,13.5,fg,true));
        var b=Btn(content,click,null,kind=="main"?Mint:kind=="accent"?Foam:kind=="outline"?White:Clear,kind=="outline"?Line:null,height);
        AutomationProperties.SetName(b,title);return b;
    }
    protected Button IconButton(string icon,string tip,Action onClick,double w=34,double size=18,string fg=Sub){
        var b=Btn(I(icon,size,fg),onClick,tip,Clear,null,w);b.Width=w;b.Padding=new Thickness(0);return b;
    }
    protected static void SwitchFace(Button b,bool enabled){
        var dot=new Ellipse{Width=14,Height=14,Fill=B(White),HorizontalAlignment=enabled?RightSide:LeftSide,Margin=M(3)};
        var track=Box(dot,enabled?Green:"#C2CED6",12);track.Width=36;track.Height=20;
        b.Content=track;b.Width=38;b.Height=25;b.Padding=new Thickness(0);
        AutomationProperties.SetHelpText(b,enabled?L.On:L.Off);
    }
    protected static void SetIcon(Button b,string key,string fg){b.Content=I(key,19,fg);}
    protected static TextBox Input(string val="",int max=64){
        return new TextBox{Text=val,MaxLength=max,VerticalContentAlignment=Centered};
    }
    protected static void FocusText(TextBox box){
        box.Dispatcher.BeginInvoke(new Action(()=>{box.Focus();box.SelectAll();}),System.Windows.Threading.DispatcherPriority.Input);
    }
    protected static void LoadStyles(Application app){
        using(var s=typeof(Ui).Assembly.GetManifestResourceStream("Styles.xaml"))app.Resources=(ResourceDictionary)XamlReader.Load(s);
    }
    protected static void PopupMenu(Button owner,IEnumerable<Button> options,double width=165){
        var body=V();body.Margin=new Thickness(5);
        var frame=Box(body,White,10,Line);frame.Width=width;frame.Margin=new Thickness(9);
        frame.Effect=new DropShadowEffect{BlurRadius=15,ShadowDepth=2,Opacity=.14,Color=B(Ink).Color};
        var pop=new Popup{Child=frame,AllowsTransparency=true,PlacementTarget=owner,Placement=PlacementMode.Bottom,
            VerticalOffset=-5,HorizontalOffset=owner.ActualWidth-width+9,StaysOpen=false,Focusable=true};
        foreach(var option in options){
            if(option==null){body.Children.Add(MarginOf(Rule(),6,4,6,4));continue;}
            option.HorizontalContentAlignment=LeftSide;
            option.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e)=>{pop.IsOpen=false;}),true);
            body.Children.Add(option);
        }
        pop.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;pop.IsOpen=false;owner.Focus();}};
        pop.IsOpen=true;
        var first=body.Children.OfType<Button>().FirstOrDefault(b=>b.IsEnabled);if(first!=null)first.Focus();
    }
 }
}
