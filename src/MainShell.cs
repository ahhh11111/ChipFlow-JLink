using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Windows.Automation;

[assembly: AssemblyTitle(ChipFlow.L.ProgramDescription)]
[assembly: AssemblyProduct(ChipFlow.L.Product)]
[assembly: AssemblyVersion("1.6.0.0")]
[assembly: AssemblyFileVersion("1.6.0.0")]
namespace ChipFlow {
 public partial class MainShell : Art {
    readonly Store store;
    readonly Commander engine;
    Session S=new Session();
    Plan P{get{return S.Plan;}}
    Preferences pref=new Preferences();
    Library db=new Library();
    bool reading, importing, painting;
    bool Frozen {get{return S.Busy || importing || Monitoring || Retrying;}}
    string openWarning="";
    Grid root,screen,cover,stage;
    Border backdrop,windowOutline;
    Button chinese,english;
    Button probe,sound,settings,enlarge,flowName,flowMenu,openFlow,newFlow;
    TextBlock flowTitle,deviceStatus,latest;
    Ellipse deviceLight;
    Button global,individual,device,quick,port,speed,autoRate,runSwitch,autoSwitch,go,endRound,pauseAfter;
    Grid config,footer;
    TextBox address,cycleInput;
    TextBlock cycleProgress;
    Button cycleMinus,cyclePlus,cycleForever;
    TextBlock modelLabel,addressLabel,addrHint,statusTitle,statusNote,progressNumber,progressTotal;
    Border stateIcon,barValue;
    Grid progressBar;
    Button resetAddress;
    readonly DispatcherTimer clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
    bool started;

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
#if !WINDOW_TESTS
    [STAThread] public static void Main(){
        bool created;
        using(var mutex=new Mutex(true,@"Local\XinXu.ChipFlow.Owner.9D589BF73D",out created)){
            if(!created){
                var current=System.Diagnostics.Process.GetCurrentProcess();
                foreach(var other in System.Diagnostics.Process.GetProcessesByName(current.ProcessName)){
                    if(other.Id==current.Id || other.MainWindowHandle==IntPtr.Zero)continue;
                    ShowWindow(other.MainWindowHandle,9);SetForegroundWindow(other.MainWindowHandle);return;
                }
                MessageBox.Show(L.AlreadyRunning,L.AppName);return;
            }
            try{
                var app=new Application();LoadStyles(app);
                var dir=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"XinXu","ChipFlow");
                var shell=new MainShell(new Store(dir));
                app.DispatcherUnhandledException+=(s,e)=>{
                    shell.pauseAfterChip=true;
                    shell.PauseMonitor();shell.StopRetry();
                    shell.Log(L.Fault+e.Exception.Message,e.Exception.ToString());
                    MessageBox.Show(shell,e.Exception.Message,L.OperationFailed,MessageBoxButton.OK,MessageBoxImage.Warning);
                    e.Handled=true;
                };
                app.Run(shell);
            }catch(Exception e){MessageBox.Show(e.Message,L.StartupFailed,MessageBoxButton.OK,MessageBoxImage.Error);}
        }
    }
#endif
    public MainShell(Store files){
        store=files; engine=new Commander(files);
        try{if(File.Exists(store.PrefsPath))pref=Disk.Read<Preferences>(store.PrefsPath);}
        catch(Exception){openWarning=L.DefaultSettings;}
        L.Select(pref.Language);
        if(pref.Recent==null)pref.Recent=new System.Collections.Generic.List<string>();
        try{
            if(File.Exists(store.SessionPath))S=Disk.Read<Session>(store.SessionPath);
            else P.AutoSpeed=true;
            S.Check();
        }catch(Exception ex){S=new Session();openWarning=L.SessionWarning+ex.Message;}
        if(S.Dirty){
            try{store.Persist(S);}
            catch(Exception ex){openWarning=L.SavePlanFailed+"\n"+ex.Message;}
        }
        if(openWarning==""){
            try{store.Collect(S);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        Title=L.WindowTitle;FontFamily=NormalFont;FontSize=14;Foreground=B(Ink);
        Background=B("#F3F6F8");WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Rect work=SystemParameters.WorkArea;
        double scale=Math.Min(1,Math.Min((work.Width-16)/995.0,(work.Height-14)/732.0));
        MinWidth=978*scale;MinHeight=728*scale;Width=Math.Min(1140*scale,work.Width-16);
        Height=Math.Min(796*scale,work.Height-14);
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=60*scale,GlassFrameThickness=new Thickness(0),
            ResizeBorderThickness=new Thickness(6),UseAeroCaptionButtons=false,CornerRadius=new CornerRadius(0)});
        TaskbarItemInfo=new TaskbarItemInfo();
        UseLayoutRounding=true;SnapsToDevicePixels=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        root=G();root.Background=Background;Content=root;
        if(scale<1)root.LayoutTransform=new ScaleTransform(scale,scale);
        screen=At(root,G("*","64,78,*,18,116,48"));
        BuildPage();
        cover=At(root,G());cover.Visibility=Off;
        WindowChrome.SetIsHitTestVisibleInChrome(cover,true);
        // The system chrome owns resizing. This outline stays above the page and never captures input.
        windowOutline=At(root,new Border{
            BorderThickness=new Thickness(1.0/scale), BorderBrush=B("#8197A3"),
            IsHitTestVisible=false, SnapsToDevicePixels=true
        });
        Activated+=(s,e)=>windowOutline.BorderBrush=B("#748E9B");
        Deactivated+=(s,e)=>windowOutline.BorderBrush=B("#9AAEB8");
        AllowDrop=true;
        PreviewDragOver+=DragFiles;PreviewDrop+=DropFiles;DragLeave+=(s,e)=>HighlightDrop(false);
        PreviewKeyDown+=HotKeys;
        StateChanged+=(s,e)=>{
            enlarge.Content=I(WindowState==WindowState.Maximized?"restore":"max",16,Ink,1.55);
            root.Margin=WindowState==WindowState.Maximized?new Thickness(SystemParameters.WindowResizeBorderThickness.Left+4):new Thickness(0);
        };
        Closing+=(s,e)=>{
            if(S.Busy || importing){e.Cancel=true;Log(L.WaitToClose);return;}
            closing=true;PauseMonitor();StopRetry();
            if(!Remember(false)){
                e.Cancel=MessageBox.Show(this,L.QuitUnsaved,L.AppName,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes;
                if(e.Cancel){closing=false;RefreshAll();}
            }
        };
        Loaded+=(s,e)=>{
            if(started)return;started=true;
            RefreshAll();
            Scan(true);
            if(openWarning!="")Notice(L.WorkspaceNote,openWarning);
        };
        clock.Tick+=(s,e)=>{if(S.Busy)UpdateStatus();};
        RefreshAll();
    }
    void BuildPage(){
        Title=L.WindowTitle;
        screen.Children.Clear();
        BuildHeader();BuildFlowBar();
        var middle=At(screen,G("*,18,338"),0,2);middle.Margin=M(26);
        BuildQueue(middle);BuildSettings(middle);BuildStatus();BuildFooter();
        if(WindowState==WindowState.Maximized)enlarge.Content=I("restore",16,Ink,1.55);
    }
    void SetLanguage(string language){
        if(language==L.Language || Frozen || nativeOpen || cover.Visibility==On)return;
        Keyboard.ClearFocus();
        dragRow=-1;
        L.Select(language);
        pref.Language=L.Language;
        BuildPage();
        RefreshAll();
        latest.Text=reading?L.Scanning:DeviceSummary();
        latest.ToolTip=latest.Text;
        SavePreferences();
    }
    Button LanguageTab(string text,string code,string tip,double width){
        bool selected=code==L.Language;
        var b=Btn(T(text,12.5,selected?Teal:Sub,selected),()=>SetLanguage(code),tip,
            selected?White:Clear,selected?"#D2E0E5":Clear,27);
        b.Width=width;b.Padding=M(0);b.Tag="6";
        WindowChrome.SetIsHitTestVisibleInChrome(b,true);
        return b;
    }
    void BuildHeader(){
        var header=G("*,a,a,a,a,a,a,a,a,a,a");
        header.Margin=new Thickness(26,0,9,0);
        var baseBar=At(screen,Box(header,White,0));
        baseBar.BorderThickness=new Thickness(0,0,0,1);baseBar.BorderBrush=B(Line);
        var title=T(L.AppName,21,Ink,true);title.FontWeight=FontWeights.Bold;title.Margin=M(11);
        var brand=At(header,G("a,*"));
        At(brand,H(Mark(35),title,MarginOf(Rule(true),4,0,15,0)));
        At(brand,T(L.Subtitle,14,Sub),1);
        deviceLight=new Ellipse{Width=8,Height=8,Fill=B("#9CACBA"),Margin=new Thickness(2,0,9,0)};
        deviceStatus=T(L.Scanning,13,Sub,true);deviceStatus.MaxWidth=178;
        probe=At(header,Btn(H(deviceLight,deviceStatus,MarginOf(I("refresh",15,Muted),10,0,0,0)),()=>Scan(false),L.ScanUsb),1);
        At(header,Rule(true),2);
        chinese=LanguageTab("中文","zh-CN","切换到简体中文",46);
        english=LanguageTab("EN","en","Switch to English",40);
        var languages=At(header,Box(H(chinese,english),"#EAF0F3",8,null,3),3);
        languages.VerticalAlignment=Centered;languages.Margin=M(5);
        WindowChrome.SetIsHitTestVisibleInChrome(languages,true);
        sound=At(header,IconButton("sound",L.Sound,ToggleAudio,37,20),4);
        settings=At(header,IconButton("settings",L.Settings,SettingsDialog,37,20),5);
        At(header,MarginOf(Rule(true),11,0,10,0),6);
        At(header,IconButton("min",L.Minimize,()=>WindowState=WindowState.Minimized,40,17,Ink),7);
        enlarge=At(header,IconButton("max",L.Maximize,()=>WindowState=WindowState==WindowState.Normal?WindowState.Maximized:WindowState.Normal,40,16,Ink),8);
        At(header,IconButton("close",L.Close,Close,40,17,Ink),9);
        foreach(var b in header.Children.OfType<Button>())WindowChrome.SetIsHitTestVisibleInChrome(b,true);
    }
    void BuildFlowBar(){
        var row=At(screen,G("a,*,a,a,a"),0,1);row.Margin=M(26);
        flowTitle=T("",21,Ink,true);flowTitle.MaxWidth=320;
        flowName=At(row,Btn(H(flowTitle,MarginOf(I("chev",17,Sub,2.1),10,3,2,0)),LibraryDialog,L.SwitchFlow,Clear,null,42));
        flowName.Padding=M(0);flowName.HorizontalAlignment=LeftSide;
        openFlow=At(row,ButtonText(L.Library,LibraryDialog,"folder","flat"),2);openFlow.ToolTip=L.LibraryHint;
        newFlow=At(row,ButtonText(L.New,NewPlan,"add","outline"),3);newFlow.Margin=M(8);newFlow.ToolTip=L.NewHint;
        flowMenu=At(row,IconButton("more",L.WorkflowActions,FlowOptions,34,18),4);flowMenu.Margin=new Thickness(0,0,-5,0);
    }
    void BuildSettings(Grid parent){
        // Auto rows follow the actual control heights, including rounded borders at fractional DPI.
        config=G("*","34,8,a,*,a,5,a,*,21,5,a,*,21,5,a,*,1,37,37");
        foreach(int i in new[]{3,7,11}){config.RowDefinitions[i].MinHeight=6;config.RowDefinitions[i].MaxHeight=29;}
        config.RowDefinitions[15].MinHeight=6;
        config.Margin=new Thickness(21,13,21,7);
        At(parent,Card(config),2);
        var heading=At(config,G("*,a"));
        At(heading,H(MarginOf(I("config",18,Teal,1.9),0,0,6,0),T(L.FlashSettings,16,Ink,true)));
        At(heading,CyclePicker(),1);
        var modes=G("*,*");
        global=At(modes,Btn(null,()=>Mode(false),L.SharedHint,Clear,null,32));
        individual=At(modes,Btn(null,()=>Mode(true),L.SeparateHint,Clear,null,32),1);
        At(config,Box(modes,"#EFF3F6",9,null,3),0,2);
        var modelHead=At(config,G("*,a"),0,4);
        modelLabel=At(modelHead,T(L.ChipModel,13,Sub,true));
        quick=At(modelHead,Btn(H(I("search",13,Teal),MarginOf(T(L.QuickSearch,12,Teal),4,0,0,0)),QuickDialog,L.RecentHint,Clear,null,22),1);quick.Padding=M(0);
        device=At(config,Btn(null,DeviceDialog,L.ChooseModel,White,"#D8E1E7",40),0,6);
        device.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var labels=At(config,G("*,12,*"),0,8);
        At(labels,T(L.Interface,13,Sub,true));
        var speedHead=At(labels,G("*,a"),2);
        At(speedHead,T(L.Speed,13,Sub,true));
        autoRate=At(speedHead,Btn(null,ToggleSpeedTest,L.RateTip,White,Line,21),1);
        autoRate.Padding=M(6);autoRate.Tag="6";autoRate.MinHeight=20;
        var options=At(config,G("*,12,*"),0,10);
        port=At(options,Btn(null,ShowPorts,L.Interface,White,"#D8E1E7",40));
        speed=At(options,Btn(null,ShowSpeeds,L.LinkSpeed,White,"#D8E1E7",40),2);
        ToolTipService.SetShowOnDisabled(speed,true);
        port.HorizontalContentAlignment=speed.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var adrLabels=At(config,G("*,a"),0,12);
        addressLabel=At(adrLabels,T(L.Address,13,Sub,true));
        addrHint=At(adrLabels,T(L.BinOnly,12,Muted),1);
        var addr=At(config,G("*,a"),0,14);
        address=At(addr,Input("",10));address.FontFamily=Mono;
        AutomationProperties.SetName(address,L.BinAddress);
        address.TextChanged+=(s,e)=>{
            if(painting || !address.IsEnabled || S.Picked==null)return;
            S.Picked.Address=address.Text.Trim();Changed(false);UpdateAddress();UpdateStatus();UpdateRow(S.Selected);
        };
        address.LostKeyboardFocus+=(s,e)=>{if(!painting)UpdateConfig();};
        address.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Keyboard.ClearFocus();UpdateConfig();}};
        resetAddress=At(addr,IconButton("refresh",L.ResetAddress,()=>{
            if(S.Picked!=null){S.Picked.Address="";Changed();}
        },34,16),1);resetAddress.Margin=new Thickness(5,0,0,0);
        At(config,Rule(),0,16);
        var run=At(config,G("*,a"),0,17);
        At(run,T(L.RunAfter,13.5,Ink,true));
        runSwitch=At(run,Btn(null,()=>{P.Run=!P.Run;Changed();},L.RunHint),1);
        var auto=At(config,G("*,a"),0,18);
        At(auto,T(L.AutoSwap,13.5,Ink,true)).ToolTip=L.AutoHint;
        autoSwitch=At(auto,Btn(null,ToggleAuto,L.AutoHint),1);
    }
    void BuildStatus(){
        stage=G("68,*,a,a,a");
        stage.Margin=M(24);
        var area=G();
        var pattern=At(area,StatusPattern());pattern.HorizontalAlignment=RightSide;pattern.Margin=new Thickness(0,0,125,0);
        At(area,stage);
        backdrop=At(screen,Box(area,"#142F3F",15),0,4);
        backdrop.Margin=M(26);backdrop.ClipToBounds=true;
        stateIcon=At(stage,Box(null,"#224858",28));stateIcon.Width=56;stateIcon.Height=56;stateIcon.HorizontalAlignment=LeftSide;
        statusTitle=T("",21,White,true);statusNote=T("",13,"#BDCED8");statusNote.Margin=new Thickness(0,6,0,0);
        At(stage,MarginOf(V(statusTitle,statusNote),5,0,22,0),1);
        var count=G("*","a,a,8,4");count.VerticalAlignment=Centered;count.MinWidth=106;
        cycleProgress=At(count,T("",12,"#8EE2D1",true));cycleProgress.Margin=new Thickness(0,0,0,2);
        progressNumber=T("0",21,White,true);progressTotal=T("/ 0",14,"#BDD1DA",true);
        At(count,H(T(L.Done,12,"#C0D2DB"),MarginOf(progressNumber,9,0,6,2),progressTotal),0,1);
        progressBar=G();barValue=At(progressBar,Box(null,"#53E1C6",2));barValue.HorizontalAlignment=LeftSide;barValue.Width=0;
        At(count,Box(progressBar,"#395563",2),0,3);
        progressBar.SizeChanged+=(s,e)=>UpdateMeter();
        At(stage,MarginOf(count,0,0,20,0),2);
        endRound=At(stage,Btn(T(L.EndBatch,13,"#DAE7ED",true),EndRound,L.EndHint,Clear,"#5B7381",46),3);
        endRound.Margin=new Thickness(0,0,10,0);
        pauseAfter=At(stage,Btn(null,TogglePauseAfter,null,Clear,"#5B7381",46),3);
        pauseAfter.Margin=endRound.Margin;
        go=At(stage,Btn(null,ActionButton,null,"#54E3C4",null,50),4);
        go.MinWidth=166;go.Tag="10";
        go.ClickMode=ClickMode.Release;
    }
    void BuildFooter(){
        footer=At(screen,G("a,*"),0,5);footer.Margin=M(26);
        var log=At(footer,ButtonText(L.FlashLog,LogDialog,"log","flat",32));log.Padding=M(0);log.ToolTip=L.LogHint;
        latest=At(footer,T("",12.5,Muted),1);latest.Margin=M(16);
    }
 }
}
