using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

sealed partial class Deck {
    const string Lib="party-deck-sdl";
    [DllImport(Lib)] static extern byte SDL_Init(uint flags);
    [DllImport(Lib)] static extern void SDL_Quit();
#if !LINUX
    [DllImport(Lib)] static extern byte SDL_SetWindowIcon(IntPtr window,IntPtr icon);
    static void SetLauncherIcon(IntPtr window){
        string path=Path.Combine(AppContext.BaseDirectory,"MP4.exe");
        if(!File.Exists(path))return;
        try{
            using var icon=System.Drawing.Icon.ExtractIcon(path,0,128);
            if(icon==null)return;
            using var bitmap=icon.ToBitmap();
            var pixels=bitmap.LockBits(new System.Drawing.Rectangle(0,0,bitmap.Width,bitmap.Height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try{
                // SDL copies the ARGB8888 surface before returning.
                var surface=SDL_CreateSurfaceFrom(bitmap.Width,bitmap.Height,0x16362004,pixels.Scan0,pixels.Stride);
                if(surface==IntPtr.Zero)return;
                try{SDL_SetWindowIcon(window,surface);}
                finally{SDL_DestroySurface(surface);}
            }finally{bitmap.UnlockBits(pixels);}
        }catch(Exception e) when(e is IOException or ArgumentException or System.ComponentModel.Win32Exception or ExternalException or EntryPointNotFoundException){
            Console.Error.WriteLine("MP4 icon: "+e.Message);
        }
    }
#endif
    [DllImport(Lib)] static extern IntPtr SDL_CreateWindow(string title,int w,int h,ulong flags);
    [DllImport(Lib)] static extern void SDL_DestroyWindow(IntPtr win);
    [DllImport(Lib)] static extern byte SDL_SetWindowMinimumSize(IntPtr win,int w,int h);
    [DllImport(Lib)] static extern byte SDL_GetWindowSize(IntPtr win,out int w,out int h);
    [DllImport(Lib)] static extern IntPtr SDL_GetWindowSurface(IntPtr win);
    [DllImport(Lib)] static extern IntPtr SDL_CreateSurfaceFrom(int w,int h,uint fmt,IntPtr data,int pitch);
    [DllImport(Lib)] static extern void SDL_DestroySurface(IntPtr surface);
    [DllImport(Lib)] static extern byte SDL_BlitSurfaceScaled(IntPtr src,IntPtr rect,IntPtr dst,ref Rect dest,int scale);
    [DllImport(Lib)] static extern byte SDL_FillSurfaceRect(IntPtr s,IntPtr r,uint c);
    [DllImport(Lib)] static extern byte SDL_UpdateWindowSurface(IntPtr win);
    [DllImport(Lib)] static extern byte SDL_StartTextInput(IntPtr win);
    [DllImport(Lib)] static extern byte SDL_StopTextInput(IntPtr win);
    [DllImport(Lib)] static extern byte SDL_PollEvent(IntPtr e);
    [DllImport(Lib)] static extern IntPtr SDL_GetClipboardText();
    [DllImport(Lib)] static extern byte SDL_SetClipboardText([MarshalAs(UnmanagedType.LPUTF8Str)]string s);
    [DllImport(Lib)] static extern void SDL_free(IntPtr p);
    [DllImport(Lib)] static extern IntPtr SDL_GetGamepads(out int n);
    [DllImport(Lib)] static extern IntPtr SDL_OpenGamepad(uint id);
    [DllImport(Lib)] static extern void SDL_CloseGamepad(IntPtr p);
    [DllImport(Lib)] static extern byte SDL_GetGamepadButton(IntPtr p,int button);
    [DllImport(Lib)] static extern short SDL_GetGamepadAxis(IntPtr p,int axis);
    [DllImport(Lib)] static extern IntPtr SDL_GetKeyboardFocus();
    [DllImport(Lib)] static extern IntPtr SDL_GetError();
    [DllImport(Lib)] static extern byte SDL_MinimizeWindow(IntPtr win);
    [DllImport(Lib)] static extern byte SDL_RestoreWindow(IntPtr win);
    [DllImport(Lib)] static extern byte SDL_RaiseWindow(IntPtr win);
    [DllImport(Lib)] static extern uint SDL_GetPrimaryDisplay();
    [DllImport(Lib)] static extern byte SDL_GetDisplayUsableBounds(uint display,out Rect area);
    [StructLayout(LayoutKind.Sequential)] struct Rect {public int x,y,w,h;}
    readonly Dictionary<uint,IntPtr> pads=new();
    IntPtr window;
    [DllImport(Lib)] static extern byte SDL_GetWindowSizeInPixels(IntPtr win,out int w,out int h);
    Rect view;
    double pixelX,pixelY;
    void LayoutCanvas(int w,int h,int pixelsW,int pixelsH){
        view=default;
        if(w<=0 || h<=0 || pixelsW<=0 || pixelsH<=0)return;
        pixelX=(double)pixelsW/w;
        pixelY=(double)pixelsH/h;
        double scale=Math.Min((double)pixelsW/DeckCanvas.W,(double)pixelsH/DeckCanvas.H);
        view.w=(int)Math.Round(DeckCanvas.W*scale);
        view.h=(int)Math.Round(DeckCanvas.H*scale);
        view.x=(pixelsW-view.w)/2;
        view.y=(pixelsH-view.h)/2;
    }
    bool CanvasPoint(double mouseX,double mouseY,out int x,out int y){
        x=y=-1;
        double px=mouseX*pixelX-view.x, py=mouseY*pixelY-view.y;
        if(!(px>=0 && py>=0 && px<view.w && py<view.h))return false;
        x=(int)(px*DeckCanvas.W/view.w);
        y=(int)(py*DeckCanvas.H/view.h);
        return true;
    }
    bool textMode;
    string held="";
    long nextRepeat;
    static string Clipboard(){
        var ptr=SDL_GetClipboardText();
        try{return Marshal.PtrToStringUTF8(ptr)??"";}finally{SDL_free(ptr);}
    }
    void Scan(){
        IntPtr ptr=SDL_GetGamepads(out int count);
        var ids=new HashSet<uint>();
        for(int i=0;ptr!=IntPtr.Zero && i<count;i++){
            uint id=(uint)Marshal.ReadInt32(ptr,i*4);
            ids.Add(id);
            if(!pads.ContainsKey(id)){
                var pad=SDL_OpenGamepad(id);
                if(pad!=IntPtr.Zero)pads.Add(id,pad);
            }
        }
        SDL_free(ptr);
        foreach(var id in pads.Keys.Where(id=>!ids.Contains(id)).ToArray()){
            if(playingCup)cupDisconnected=true;
            SDL_CloseGamepad(pads[id]);pads.Remove(id);
        }
        dirty=true;
    }
    static string PadAction(Func<int,bool> button,int x,int y){
        if(button(0))return "ok";
        if(button(6))return "start";
        if(button(1)||button(4))return "back";
        if(button(2))return "erase";
        if(button(3))return "paste";
        if(button(11)||y < -18000)return "up";
        if(button(12)||y > 18000)return "down";
        if(button(13)||x < -18000)return "left";
        if(button(14)||x > 18000)return "right";
        return "";
    }
    bool usingPad;
    void PadInput(string action){
        usingPad=true;
        try{Input(action);}finally{usingPad=false;}
    }
    void ReadPad(){
        string key="";
        if(SDL_GetKeyboardFocus()==window)foreach(var p in pads.Values){
            key=NavPad(p);
            if(key!="")break;
        }
        if(key=="hold"){held="";return;}
        waitRelease=false;
        long now=Environment.TickCount64;
        if(key!=held){held=key;nextRepeat=now+(slow?600:380);if(key!="")PadInput(key);}
        else if(now>=nextRepeat && key is "up" or "down" or "left" or "right" or "erase"){
            nextRepeat=now+(slow?240:105);Input(key);
        }
    }
    void Event(IntPtr e){
        int kind=Marshal.ReadInt32(e);
        int I(int off)=>Marshal.ReadInt32(e,off);
        float F(int off)=>BitConverter.Int32BitsToSingle(I(off));
        if(kind==0x100||kind==0x211){if(capturing>=0)FinishBinding(-1);RequestExit();return;}
        if(kind==0x653||kind==0x654){if(capturing>=0)FinishBinding(-1);Scan();return;}
        if(capturing>=0){
            if(kind==0x300 && Marshal.ReadByte(e,37)==0){
                int scan=I(24);
                if(scan==41)FinishBinding(-1);
                else if(bindingScope%2==0 && scan>=4 && scan<512)FinishBinding(scan);
            }
            if(kind==0x401 || kind==0x20F)FinishBinding(-1);
            return;
        }
        if(kind>=0x202 && kind<=0x210){dirty=true;return;}
        if(kind==0x303 && editing!=null){Append(Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(e,24))??"");return;}
        if(kind==0x300){
            int code=I(24);
            bool ctrl=(Marshal.ReadInt16(e,32)&0xc0)!=0;
            if(Marshal.ReadByte(e,37)!=0 && code is 40 or 41 or 44 or 62 or 88)return;
            string key=code switch{
                62=>"quickMini",82=>"up",81=>"down",80=>"left",79=>"right",40 or 88=>"ok",41=>"back",
                44 when editing==null=>"ok",42=>"erase",43 when page=="home" && editing==null && confirm==null=>"next",43=>"down",25 when ctrl=>"paste",
                6 when ctrl=>"copy",_=>""
            };
            if(editing==null && !ctrl){
                int bound=Array.IndexOf(menuKeys,code);
                if(bound>=0)key=bound==6?"quickMini":navActions[bound];
                else if(defaultKeys.Contains(code) && code!=41)key="";
                if(Marshal.ReadByte(e,37)!=0 && key is "ok" or "back" or "quickMini")return;
            }
            if(key=="ok" && editing!=null && confirm==null)FinishEdit();else if(key!="")Input(key);
        }
        if(kind==0x403 && F(28)!=0){
            if(page=="home" && editing==null && confirm==null)Input(F(28)>0?"previous":"next");
            else Input(F(28)>0?"up":"down");
        }
        if(kind!=0x400 && kind!=0x401)return;
        if(!CanvasPoint(F(28),F(32),out int x,out int y))return;
        if(kind==0x400 && drop==null && editing==null && confirm==null &&
            page is "settings" or "rules" or "review" or "bindings" or "input" or "general" or "display" or "audio"){
            int n=first+(y-128)/66;
            if(x>=52 && x<655 && y>=128 && y<590 && n<rows.Count && index!=n){index=n;dirty=true;}
        }
        if(kind==0x400 && drop?.Describe!=null){
            if(x>=229 && x<647 && y>=DropY && y<DropY+Visible*48){cursor=top+(y-DropY)/48;dirty=true;}
        }
        if(kind==0x401){
            if(Marshal.ReadByte(e,24)==3){Input("back");return;}
            Click(x,y);
        }
    }
    static Exception NativeError()=>new InvalidOperationException(Marshal.PtrToStringUTF8(SDL_GetError()));
    internal static int Run(Deck configured=null){
        string dir=Path.Combine(AppContext.BaseDirectory,"Jeu");
        NativeLibrary.SetDllImportResolver(typeof(Deck).Assembly,(name,asm,search)=>{
            if(name!=Lib)return IntPtr.Zero;
            return NativeLibrary.Load(Path.Combine(dir,OperatingSystem.IsWindows()?"SDL3.dll":"libSDL3.so.0"));
        });
        if(SDL_Init(0x2020)==0)throw NativeError();
        try{return (configured??new Deck(dir)).Loop();}
        finally{SDL_Quit();}
    }
    int Loop(){
        using var canvas=new DeckCanvas();
        int w=1080,h=680;
        if(SDL_GetDisplayUsableBounds(SDL_GetPrimaryDisplay(),out var area)!=0){
            double f=Math.Min(1,Math.Min((area.w-32)/1080d,(area.h-56)/680d));
            w=(int)(w*f);h=(int)(h*f);
        }
        window=SDL_CreateWindow("Mario Party 4 PC",w,h,0x20);
        if(window==IntPtr.Zero)throw NativeError();
#if !LINUX
        SetLauncherIcon(window);
#endif
        SDL_SetWindowMinimumSize(window,Math.Min(640,w),Math.Min(400,h));
        var surface=SDL_CreateSurfaceFrom(1080,680,0x16362004,canvas.Data,4320);
        if(surface==IntPtr.Zero)throw NativeError();
        IntPtr e=Marshal.AllocHGlobal(128);
        try{
            Scan();
            while(!exit){
                try{
                    while(SDL_PollEvent(e)!=0)Event(e);
                    ReadPad();
                    Poll();
                    Recomp.Tick();
                }catch(Exception ex){Error(ex.Message);}
                if(textMode!=(editing!=null)){
                    textMode=editing!=null;
                    if(textMode)SDL_StartTextInput(window);else SDL_StopTextInput(window);
                }
                if(dirty){
                    dirty=false;
                    Draw(canvas);canvas.Flush();
                    SDL_GetWindowSize(window,out w,out h);
                    SDL_GetWindowSizeInPixels(window,out int pixelsW,out int pixelsH);
                    LayoutCanvas(w,h,pixelsW,pixelsH);
                    var dst=SDL_GetWindowSurface(window);
                    if(dst!=IntPtr.Zero && view.w>0 && view.h>0){
                        SDL_FillSurfaceRect(dst,IntPtr.Zero,0xff0c1222);
                        if(SDL_BlitSurfaceScaled(surface,IntPtr.Zero,dst,ref view,1)==0)throw NativeError();
                        SDL_UpdateWindowSurface(window);
                    }
                }
                Thread.Sleep(12);
            }
            return legacy?2:0;
        }finally{
            Marshal.FreeHGlobal(e);
            foreach(var p in pads.Values)SDL_CloseGamepad(p);
            SDL_DestroySurface(surface);SDL_DestroyWindow(window);
        }
    }
}
