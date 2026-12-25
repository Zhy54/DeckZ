// Standalone build-time artwork. Compile with csc /r:System.Drawing.dll.
// Arguments are the new resource directory and a contact sheet outside it.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class DrawTools
{
    static Graphics g;
    static Pen white = new Pen(Color.White, 1.8f) {
        LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
    static Brush light = new SolidBrush(Color.FromArgb(147, 240, 255));
    static void Line(params float[] xy)
    {
        var points = new PointF[xy.Length/2];
        for (int i=0;i<points.Length;i++) points[i]=new PointF(xy[i*2],xy[i*2+1]);
        g.DrawLines(white,points);
    }
    static GraphicsPath Box(float x,float y,float w,float h,float r)
    {
        var p = new GraphicsPath();
        float d = 2*r;
        p.AddArc(x,y,d,d,180,90); p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90); p.AddArc(x,y+h-d,d,d,90,90);
        p.CloseFigure();
        return p;
    }
    static void Ring(float x,float y,float r) { g.DrawEllipse(white,x-r,y-r,2*r,2*r); }
    static void Dot(float x,float y,float r) { g.FillEllipse(light,x-r,y-r,2*r,2*r); }
    static void Frame(float x,float y,float w,float h) { using(var p=Box(x,y,w,h,1.5f)) g.DrawPath(white,p); }
    static void Monitor() { Frame(5,6,14,10); Line(12,16,12,19); Line(8,19,16,19); }
    static void Gear()
    {
        Ring(12,12,5.4f); Dot(12,12,2.25f);
        for (int i=0;i<8;i++)
        {
            var s=g.Save(); g.TranslateTransform(12,12); g.RotateTransform(45*i);
            Line(0,-5.5f,0,-7.5f); g.Restore(s);
        }
    }
    static void Draw(string name)
    {
        switch(name)
        {
            case "WinX":
                g.FillRectangle(Brushes.White,5,5,6,6);g.FillRectangle(light,13,5,6,6);
                g.FillRectangle(light,5,13,6,6);Line(14,14,16,16,14,18);Line(18,18,19,18);break;
            case "Installed":
                Frame(5,5,5,5);Frame(14,5,5,5);Frame(5,14,5,5);Line(16.5f,14,16.5f,19);Line(14,16.5f,19,16.5f);break;
            case "Battery":
                Frame(4.5f,7.5f,14,9); Line(20.5f,11,20.5f,13);
                g.FillRectangle(light,7,10,6,4);break;
            case "AboutPc": Monitor(); Dot(12,9,1.1f); Line(12,12,12,13);break;
            case "Network":
                g.DrawArc(white,2,6,20,20,222,96);g.DrawArc(white,5.5f,10,13,13,222,96);
                Dot(12,16,2);break;
            case "Devices":
                Frame(5,5,10,7);Line(10,12,10,15,5,15);Frame(14,10,5,9);break;
            case "Disks":
                Frame(5,5,14,14); Ring(12,11,3.6f); Dot(12,11,1.1f);Line(16,16,13,13);break;
            case "Computer": Monitor();Line(8,12,10,10,12,13,16,9);break;
            case "Events":
                Frame(6,5,12,14);Line(12,8,12,12);Dot(12,15.5f,1.2f);break;
            case "Tasks":
                Ring(12,12,7); Line(12,8,12,12,15,14);break;
            case "Services":
                Line(5,8,19,8);Line(5,16,19,16); Dot(9,8,2.8f);Dot(15,16,2.8f);break;
            case "Terminal": Line(6,7,11,12,6,17); Line(12,17,18,17);break;
            case "TerminalAdmin":
                Line(5,7,9,11,5,15); Line(11,17,12,17);
                Line(16,7,20,9,19,14,16,17,13,14,12,9,16,7);break;
            case "TaskManager":
                Frame(5,5,14,14);Line(9,15,9,12);Line(12,15,12,8);Line(15,15,15,10);break;
            case "Settings":Gear();break;
            case "Explorer":
                Line(5,17,5,6,10,6,12,8,18,8,18,10);Line(5,18,7,11,20,11,18,18,5,18);break;
            case "Search": Ring(10.5f,10.5f,5.5f);Line(15,15,19,19);break;
            case "Run":Frame(5,6,14,12);Line(5,10,19,10); Line(9,14,15,14);break;
            case "Desktop":Monitor();break;
            case "Control":Frame(5,6,14,12);Ring(10,12,2.2f);Line(15,10,16,10);Line(15,14,16,14);break;
            case "Resources":Line(4,12,8,12,10,6,13,18,16,12,20,12);break;
            case "Performance":g.DrawArc(white,5,6,14,14,150,240);Line(12,13,16,9);Dot(12,13,1.7f);break;
            case "Environment":
                Line(8,5,6,5,6,10,4,12,6,14,6,19,8,19);Line(16,5,18,5,18,10,20,12,18,14,18,19,16,19);
                Line(11,15,13,9);break;
            case "Update":
                g.DrawArc(white,5,5,14,14,186,146);Line(18,5,18,9,14,9);
                g.DrawArc(white,5,5,14,14,6,146);Line(6,19,6,15,10,15);break;
            default: throw new ArgumentException(name);
        }
    }

    static void Main(string[] args)
    {
        string[] names = ("WinX Installed Battery AboutPc Network Devices Disks Computer Events Tasks Services Terminal TerminalAdmin TaskManager Settings Explorer Search Run Desktop Control Resources Performance Environment Update").Split(' ');
        int[] choices={0,2,1,0,1,0,2,0,4,1,2,3,4,1,0,5,2,3,0,2,1,2,3,0};
        string[] tops={"238CFA","00A998","8264EF","3D5676","DF5069","F3AA25"};
        string[] ends={"154CAE","006565","4A2CA3","182638","A42648","AE5B06"};
        Directory.CreateDirectory(args[0]);
        using(var overview=new Bitmap(768,384))
        using(var sheet=Graphics.FromImage(overview))
        {
            sheet.Clear(Color.FromArgb(240,243,249));
            sheet.InterpolationMode=InterpolationMode.HighQualityBicubic;
            for (int n=0;n<names.Length;n++)
            using(var bitmap=new Bitmap(192,192))
            using(g=Graphics.FromImage(bitmap))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(8,8);
                var k=choices[n];
                using(var shape=Box(.5f,.5f,23,23,5.6f))
                using(var fill=new LinearGradientBrush(new Point(3,0),new Point(20,24),
                    ColorTranslator.FromHtml("#"+tops[k]),ColorTranslator.FromHtml("#"+ends[k])))
                    g.FillPath(fill,shape);
                Draw(names[n]);
                string file=Path.Combine(args[0],names[n]+".png");
                if(File.Exists(file)) throw new IOException(file);
                bitmap.Save(file,ImageFormat.Png);
                int x=n%6*128+10,y=n/6*96;
                sheet.DrawImage(bitmap,x+12,y+14,52,52);
                sheet.DrawImage(bitmap,x+68,y+43,20,20);
                sheet.DrawString(names[n],SystemFonts.CaptionFont,Brushes.Black,x+6,y+70);
            }
            overview.Save(args[1],ImageFormat.Png);
        }
    }
}
