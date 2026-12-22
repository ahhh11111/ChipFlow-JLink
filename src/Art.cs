using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.IO;
using P=System.Windows.Shapes.Path;

namespace ChipFlow {
 public class Art : Ui {
    protected static LinearGradientBrush Grad(string a,string b,double angle=90){
        return new LinearGradientBrush(B(a).Color,B(b).Color,angle);
    }
    static P LinePath(Canvas c,string path,Brush fill=null,string stroke=null,double width=1){
        var p=new P{Data=Geometry.Parse(path),Fill=fill,Stroke=stroke==null?null:B(stroke),StrokeThickness=width,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        c.Children.Add(p);return p;
    }
    static void Circle(Canvas c,double x,double y,double radius,string fill,string stroke=null,double weight=1){
        var e=new Ellipse{Fill=B(fill),Width=2*radius,Height=2*radius,Stroke=stroke==null?null:B(stroke),StrokeThickness=weight};
        Canvas.SetLeft(e,x-radius);Canvas.SetTop(e,y-radius);c.Children.Add(e);
    }
    static string XY(double x,double y){return x.ToString("0.##",CultureInfo.InvariantCulture)+","+y.ToString("0.##",CultureInfo.InvariantCulture)+" ";}
    protected static Viewbox Mark(double size){
        var c=new Canvas{Width=40,Height=40};
        c.Children.Add(new Border{CornerRadius=new CornerRadius(11),Width=40,Height=40,Background=Grad("#12B59C","#007966",54)});
        LinePath(c,"M6.5,15 L20,7.8 33.5,15 20,22.3 Z",B(White));
        LinePath(c,"M7.3,20.4 L20,27.1 32.7,20.4",null,"#D4FFF4",2.75);
        LinePath(c,"M7.3,26 L20,32.7 32.7,26",null,"#84EAD7",2.75);
        LinePath(c,"M14.8,15 L20,12.3 25.2,15 20,17.7 Z",B("#0BA58B"));
        return new Viewbox{Child=c,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
    }
    public static byte[] IconPng(int size){
        var el=Mark(size);el.Measure(new Size(size,size));el.Arrange(new Rect(0,0,size,size));
        var bmp=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);bmp.Render(el);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using(var s=new MemoryStream()){enc.Save(s);return s.ToArray();}
    }
    public static void MakeIcon(string file){
        int[] sizes={16,24,32,48,64,128,256};
        using(var s=File.Create(file))
        using(var w=new BinaryWriter(s)){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;var records=new byte[sizes.Length][];
            for(int i=0;i<sizes.Length;i++){
                int n=sizes[i];records[i]=IconPng(n);
                w.Write((byte)n);w.Write((byte)n);w.Write((byte)0);w.Write((byte)0);w.Write((short)1);w.Write((short)32);
                w.Write(records[i].Length);w.Write(offset);offset+=records[i].Length;
            }
            foreach(var record in records)w.Write(record);
        }
    }
    protected static Viewbox Hero(){
        var c=new Canvas{Width=408,Height=162};
        for(int i=-10;i<=10;i++)for(int j=-3;j<=3;j++){
            if(Math.Abs(i)+Math.Abs(j)>11)continue;
            Circle(c,204+i*19,82+j*19,.95,Math.Abs(i)>7?"#E3EBEE":"#D2E3E4");
        }
        var traces=new Canvas{Width=408,Height=162};
        for(int side=0;side<2;side++){
            var layer=new Canvas{Width=408,Height=162,RenderTransform=side==1?new MatrixTransform(-1,0,0,1,408,0):null};
            LinePath(layer,"M150,76 H113 L94,57 H67 M154,85 H91 L73,103 H44 M165,94 L136,119 H100 M170,64 L135,30 H108",null,"#BCDCD9",1.3);
            foreach(var point in new[]{new Point(67,57),new Point(44,103),new Point(100,119),new Point(108,30)})
                Circle(layer,point.X,point.Y,3,"#FBFDFE","#99CCC7",1.45);
            Circle(layer,91,85,2.6,"#61C7B3");Circle(layer,123,76,2.8,"#6AC9B9");
            traces.Children.Add(layer);
        }
        c.Children.Add(traces);
        var shadow=LinePath(c,"M126,101 L204,58 282,101 204,144 Z",B("#41998A"));
        shadow.Opacity=.20;shadow.Effect=new BlurEffect{Radius=17};
        LinePath(c,"M112,89 L204,39 296,89 204,141 Z",B("#DBF4EE"),"#B0E3D9",1);
        LinePath(c,"M112,85 L204,35 296,85 204,136 Z",Grad("#E6FAF5","#F8FFFC"),"#B8E7DF");
        for(int side=0;side<2;side++){
            var legs=new Canvas{Width=408,Height=162,RenderTransform=side==1?new MatrixTransform(-1,0,0,1,408,0):null};
            for(int i=0;i<7;i++){
                double x=135+i*8.7, y=80+i*4.78;
                LinePath(legs,"M"+XY(x,y)+"l-11,6 0,5 5,2.8 12,-6 0,-5 Z",B("#75ABA7"),"#6FA6A0",.6);
                LinePath(legs,"M"+XY(x,y-1)+"l-11,6 5,2.8 12,-6 Z",Grad("#B1D9D4","#F6FFFE"));
                LinePath(legs,"M"+XY(x-11,y+5)+"l0,5 5,2.8 0,-5 Z",B("#94BCB9"));
                LinePath(legs,"M"+XY(x,68-i*4.78)+"l-11,-6 0,5 11,6 Z",B("#7FAEAC"));
                LinePath(legs,"M"+XY(x,68-i*4.78)+"l-11,-6 5,-3 12,6 Z",Grad("#C4E2DC","#96CEC9"));
            }
            c.Children.Add(legs);
        }
        LinePath(c,"M133,61 L204,22 275,61 V79 Q275,82 271,84 L209,118 Q204,121 199,118 L137,84 Q133,82 133,79 Z",Grad("#27676B","#123E4C",8));
        LinePath(c,"M204,100 L275,61 V79 Q275,82 271,84 L209,118 Q207,119 204,119.5 Z",Grad("#123D47","#205060",15));
        LinePath(c,"M136,57 L199,22 Q204,19.5 209,22 L272,57 Q278,61 272,65 L209,100 Q204,102.5 199,100 L136,65 Q130,61 136,57 Z",Grad("#386975","#174653",55),"#245969");
        LinePath(c,"M139,63 L200,97 Q204,99 208,97 L269,63",null,"#588995",1.3);
        LinePath(c,"M147,61 L204,29 261,61 204,93 Z",null,"#67999A",1.1).Opacity=.68;
        LinePath(c,"M180,54 L204,41 228,54 204,67 Z",Grad("#BCFFF1","#36D5AF",55));
        LinePath(c,"M194,54 L204,48.5 214,54 204,59.5 Z",B("#20505D"));
        LinePath(c,"M181,62 L204,74.7 227,62 M181,70 L204,82.7 227,70",null,"#79EAD0",3);
        Circle(c,146,61,2.3,"#B0D4D0");
        LinePath(c,"M300,30 v11 M294.5,35.5 h11 M86,70 v8 M82,74 h8",null,"#66C7B1",1.8);
        var plus=LinePath(c,"M316,104 v7 M312.5,107.5 h7",null,"#68C9B8",1.5);
        plus.Opacity=.9;
        return new Viewbox{Child=c,Height=148,MaxWidth=420,HorizontalAlignment=HorizontalAlignment.Center,Stretch=Stretch.Uniform};
    }
    protected static Viewbox StatusPattern(){
        var c=new Canvas{Width=420,Height=120};
        for(int i=0;i<6;i++){
            LinePath(c,"M"+XY(15+i*40,0)+"l45,45 h55 l55,55 h50 l20,20",null,"#55DCC5",1);
            Circle(c,115+i*40,45,2.8,"#55DCC5");
        }
        return new Viewbox{Child=c,Width=420,Opacity=.075,VerticalAlignment=Centered,IsHitTestVisible=false};
    }
 }
}
