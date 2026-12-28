using System;
using System.IO;
using System.Runtime.InteropServices;
#if !LINUX
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
#endif

// Both platforms draw the same logical canvas. Only text rasterization and shapes
// use the operating system's graphics library.
sealed class DeckCanvas : IDisposable {
    internal const int W=1080,H=680;
    readonly byte[] pixels=new byte[W*H*4];
    GCHandle pin;
    internal IntPtr Data=>pin.AddrOfPinnedObject();
#if LINUX
    [DllImport(C)] static extern void cairo_surface_mark_dirty(IntPtr surface);
    const string C="libcairo.so.2";
    [DllImport(C)] static extern IntPtr cairo_image_surface_create_for_data(IntPtr p,int format,int w,int h,int pitch);
    [DllImport(C)] static extern IntPtr cairo_create(IntPtr surface);
    [DllImport(C)] static extern void cairo_set_source_rgb(IntPtr ctx,double r,double g,double b);
    [DllImport(C)] static extern void cairo_rectangle(IntPtr ctx,double x,double y,double w,double h);
    [DllImport(C)] static extern void cairo_arc(IntPtr ctx,double x,double y,double r,double a,double b);
    [DllImport(C)] static extern void cairo_fill(IntPtr ctx);
    [DllImport(C)] static extern void cairo_select_font_face(IntPtr ctx,string name,int slant,int weight);
    [DllImport(C)] static extern void cairo_set_font_size(IntPtr ctx,double size);
    [DllImport(C)] static extern void cairo_move_to(IntPtr ctx,double x,double y);
    [DllImport(C)] static extern void cairo_show_text(IntPtr ctx,string value);
    [DllImport(C)] static extern void cairo_text_extents(IntPtr ctx,string value,[Out] double[] extents);
    [DllImport(C)] static extern void cairo_surface_flush(IntPtr s);
    [DllImport(C)] static extern void cairo_surface_destroy(IntPtr s);
    [DllImport(C)] static extern void cairo_destroy(IntPtr ctx);
    IntPtr surface,g;
    void Ink(int c)=>cairo_set_source_rgb(g,(c>>16)/255d,(c>>8&255)/255d,(c&255)/255d);
#else
    Bitmap bitmap;
    Graphics g;
    static Color Ink(int c)=>Color.FromArgb(255,c>>16,c>>8&255,c&255);
#endif
    internal DeckCanvas(){
        pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
#if LINUX
        surface=cairo_image_surface_create_for_data(Data,0,W,H,W*4);
        g=cairo_create(surface);
#else
        bitmap=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,Data);
        g=Graphics.FromImage(bitmap);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
#endif
    }
    internal void Thumbnail(byte[] data,int left,int top){
        if(data.Length!=160*120*2)return;
#if LINUX
        cairo_surface_flush(surface);
#else
        g.Flush();
#endif
        for(int i=0;i<160*120;i++){
            int rgb=data[2*i]*256+data[2*i+1];
            int p=((top+i/160)*W+left+i%160)*4;
            pixels[p]=(byte)((rgb&31)*255/31);
            pixels[p+1]=(byte)(((rgb>>5)&63)*255/63);
            pixels[p+2]=(byte)((rgb>>11)*255/31);
            pixels[p+3]=255;
        }
#if LINUX
        cairo_surface_mark_dirty(surface);
#endif
    }
#if LINUX
    [DllImport(C)] static extern void cairo_line_to(IntPtr ctx,double x,double y);
#endif
    internal void Polygon(int color,params (int x,int y)[] points){
#if LINUX
        Ink(color);
        cairo_move_to(g,points[0].x,points[0].y);
        for(int i=1;i<points.Length;i++)cairo_line_to(g,points[i].x,points[i].y);
        cairo_fill(g);
#else
        using var brush=new SolidBrush(Ink(color));
        g.FillPolygon(brush,Array.ConvertAll(points,p=>new Point(p.x,p.y)));
#endif
    }
    internal void Box(int x,int y,int w,int h,int color,int r=0){
        r=Math.Min(r,Math.Min(w,h)/2);
#if LINUX
        Ink(color);
        if(r==0)cairo_rectangle(g,x,y,w,h);
        else {
            const double a=Math.PI/2;
            cairo_arc(g,x+w-r,y+r,r,-a,0);cairo_arc(g,x+w-r,y+h-r,r,0,a);
            cairo_arc(g,x+r,y+h-r,r,a,2*a);cairo_arc(g,x+r,y+r,r,2*a,3*a);
        }
        cairo_fill(g);
#else
        using var brush=new SolidBrush(Ink(color));
        if(r==0){g.FillRectangle(brush,x,y,w,h);return;}
        using var path=new GraphicsPath();
        path.AddArc(x,y,2*r,2*r,180,90);path.AddArc(x+w-2*r,y,2*r,2*r,270,90);
        path.AddArc(x+w-2*r,y+h-2*r,2*r,2*r,0,90);path.AddArc(x,y+h-2*r,2*r,2*r,90,90);
        path.CloseFigure();g.FillPath(brush,path);
#endif
    }
    internal void Text(string s,int x,int y,int size,int color,int limit=1000,bool bold=false,int align=0){
        if(string.IsNullOrEmpty(s))return;
        s=s.Replace('\n',' ').Replace('\r',' ');
#if LINUX
        Ink(color);
        cairo_select_font_face(g,"DejaVu Sans",0,bold?1:0);
        cairo_set_font_size(g,size);
        var ext=new double[6];
        int Width(string t){cairo_text_extents(g,t,ext);return (int)Math.Ceiling(ext[4]);}
#else
        using var brush=new SolidBrush(Ink(color));
        using var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        int Width(string t)=>(int)Math.Ceiling(g.MeasureString(t,font,20000,StringFormat.GenericTypographic).Width);
#endif
        if(Width(s)>limit){
            int a=0,b=s.Length;
            while(b-a>1){int m=(a+b)/2;if(Width(s[..m]+"…")<=limit)a=m;else b=m;}
            if(a>0 && char.IsHighSurrogate(s[a-1]))a--;
            s=s[..a]+"…";
        }
        if(align!=0)x-=Width(s)/align;
#if LINUX
        cairo_move_to(g,x,y+size);cairo_show_text(g,s);
#else
        g.DrawString(s,font,brush,x,y,StringFormat.GenericTypographic);
#endif
    }
    internal void Flush(){
#if LINUX
        cairo_surface_flush(surface);
#else
        g.Flush();
#endif
    }
#if !LINUX
    internal void Capture(string path)=>bitmap.Save(path,ImageFormat.Png);
#endif
    public void Dispose(){
#if LINUX
        cairo_destroy(g);cairo_surface_destroy(surface);
#else
        g.Dispose();bitmap.Dispose();
#endif
        pin.Free();
    }
}
