using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace Stillform {
 internal static class Shell {
  internal delegate bool EnumProc(IntPtr hwnd,IntPtr arg);
  internal delegate void ForegroundProc(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time);
  [StructLayout(LayoutKind.Sequential)]internal struct Point {public int X,Y;}
  [StructLayout(LayoutKind.Sequential)]internal struct Rect {public int L,T,R,B;}
  // DEVMODEW's public display fields. EnumDisplaySettings returns physical pixels
  // even when a caller receives DPI-virtualized window coordinates.
  [StructLayout(LayoutKind.Explicit,Size=220)]
  struct DisplayMode {
   [FieldOffset(68)] public ushort Size;
   [FieldOffset(172)] public uint PixelWidth;
   [FieldOffset(176)] public uint PixelHeight;
  }
  [DllImport("user32",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string device,int index,ref DisplayMode mode);
  internal static System.Drawing.Rectangle PrimaryDisplayBounds(){
   var display=Forms.Screen.PrimaryScreen;
   var mode=new DisplayMode{Size=(ushort)Marshal.SizeOf(typeof(DisplayMode))};
   if(!EnumDisplaySettings(display.DeviceName,-1,ref mode) || mode.PixelWidth==0 || mode.PixelHeight==0)
    return display.Bounds;
   return new System.Drawing.Rectangle(display.Bounds.Location,new System.Drawing.Size((int)mode.PixelWidth,(int)mode.PixelHeight));
  }
  [DllImport("user32",CharSet=CharSet.Unicode)]internal static extern IntPtr FindWindow(string cls,string name);
  [DllImport("user32",CharSet=CharSet.Unicode)]internal static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
  [DllImport("user32")]internal static extern bool EnumWindows(EnumProc cb,IntPtr data);
  [DllImport("user32")]internal static extern IntPtr SendMessageTimeout(IntPtr h,uint m,IntPtr w,IntPtr l,uint flags,uint ms,out IntPtr result);
  [DllImport("user32")]internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
  [DllImport("user32")]internal static extern bool ScreenToClient(IntPtr h,ref Point point);
  [DllImport("user32")]internal static extern bool IsWindow(IntPtr h);
  [DllImport("user32")]internal static extern IntPtr GetForegroundWindow();
  [DllImport("user32")]internal static extern bool GetWindowRect(IntPtr h,out Rect r);
  [DllImport("user32")]internal static extern IntPtr GetShellWindow();
  [DllImport("user32")]internal static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
  internal static bool ShellOwns(IntPtr window){
   uint shell,owner;
   return window!=IntPtr.Zero && GetWindowThreadProcessId(GetShellWindow(),out shell)!=0 &&
    GetWindowThreadProcessId(window,out owner)!=0 && shell==owner;
  }
  [DllImport("user32",CharSet=CharSet.Unicode)]internal static extern int GetClassName(IntPtr h,System.Text.StringBuilder b,int n);
  [DllImport("user32")]internal static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,ForegroundProc cb,uint pid,uint tid,uint flags);
  [DllImport("user32")]internal static extern bool UnhookWinEvent(IntPtr hook);
  [DllImport("user32",EntryPoint="GetWindowLongW")]internal static extern int GetWindowLong(IntPtr h,int index);
  [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]internal static extern IntPtr CreateWindowEx(int ex,string cls,string title,int style,int x,int y,int w,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr data);
  [DllImport("user32",SetLastError=true)]internal static extern bool SetLayeredWindowAttributes(IntPtr window,uint key,byte opacity,uint flags);
  [DllImport("user32")]internal static extern bool DestroyWindow(IntPtr window);
  [StructLayout(LayoutKind.Sequential)]struct MonitorInfo {public int Size;public Rect Display,Work;public uint Flags;}
  [DllImport("user32")]static extern IntPtr MonitorFromPoint(Point pt,uint flags);
  [DllImport("user32")]static extern bool GetMonitorInfoW(IntPtr monitor,ref MonitorInfo info);
  [DllImport("user32")]static extern bool IsWindowVisible(IntPtr window);
  [DllImport("user32")]static extern bool IsIconic(IntPtr window);
  [DllImport("dwmapi")]static extern int DwmGetWindowAttribute(IntPtr window,int attribute,out int value,int size);
  [DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")]static extern int GetFrame(IntPtr window,int attribute,out Rect value,int size);
  internal static Rect PrimaryWorkArea(){
   var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
   if(GetMonitorInfoW(MonitorFromPoint(new Point(),1),ref info))return info.Work;
   var r=Forms.Screen.PrimaryScreen.WorkingArea;return new Rect{L=r.Left,T=r.Top,R=r.Right,B=r.Bottom};
  }
  static bool Fills(Rect window,Rect area){
   const int edge=2; // DWM can reserve one or two pixels for edge reveal.
   return window.L<=area.L+edge&&window.T<=area.T+edge&&window.R>=area.R-edge&&window.B>=area.B-edge;
  }
  static bool CoversWorkArea(IntPtr window,Rect work){
   if(!IsWindowVisible(window)||IsIconic(window)||(GetWindowLong(window,-20)&0x08000080)!=0)return false;
   int cloaked;if(DwmGetWindowAttribute(window,14,out cloaked,4)==0&&cloaked!=0)return false;
   Rect r;if(GetFrame(window,9,out r,16)!=0&&!GetWindowRect(window,out r))return false;
   return Fills(r,work);
  }
  internal static bool Covered(){
   var work=PrimaryWorkArea();
   var shell=GetShellWindow();bool covered=false;
   var cls=new System.Text.StringBuilder(256);
   // Walk front to back. Start and the tray may take focus above a maximized app.
   // Reaching Explorer's desktop view means windows below it are not on screen.
   EnumWindows(delegate(IntPtr window,IntPtr unused){
    if(!IsWindowVisible(window)||IsIconic(window))return true;
    if(window==shell&&shell!=IntPtr.Zero)return false;
    GetClassName(window,cls,cls.Capacity);string name=cls.ToString();
    if(name=="WorkerW"||name=="Progman")
     return FindWindowEx(window,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero;
    if(name=="Shell_TrayWnd"||name=="Shell_SecondaryTrayWnd")return true;
    covered=CoversWorkArea(window,work);
    return !covered;
   },IntPtr.Zero);
   return covered;
  }
  internal static IntPtr Host(out IntPtr belowIcons){
   var prog=FindWindow("Progman",null);belowIcons=IntPtr.Zero;if(!ShellOwns(prog))return IntPtr.Zero;
   // An existing WorkerW does not imply a transparent icon view on Windows 11.
   // Ask Explorer to prepare the composition each time a theme is applied.
   IntPtr unused;
   if(SendMessageTimeout(prog,0x052C,new IntPtr(13),new IntPtr(1),2,1500,out unused)==IntPtr.Zero)return IntPtr.Zero;
   return FindLayer(prog,out belowIcons);
  }
  internal static bool CheckRaisedOrder(IntPtr parent,IntPtr wallpaper,IntPtr icons){
   if(icons==IntPtr.Zero)return true;
   var background=FindWindowEx(parent,IntPtr.Zero,"WorkerW",null);
   if(!ShellOwns(background)||!ShellOwns(icons))return false;
   // Only move the verified Explorer wallpaper child if it covers our surface.
   if(FindWindowEx(parent,wallpaper,"WorkerW",null)!=background &&
      !SetWindowPos(background,wallpaper,0,0,0,0,0x13))return false;
   return FindWindowEx(parent,icons,null,"Stillform wallpaper")==wallpaper &&
          FindWindowEx(parent,wallpaper,"WorkerW",null)==background;
  }
  static IntPtr FindLayer(IntPtr prog,out IntPtr belowIcons){
   belowIcons=IntPtr.Zero;
   var icons=FindWindowEx(prog,IntPtr.Zero,"SHELLDLL_DefView",null);
   if(ShellOwns(icons)&&ShellOwns(FindWindowEx(prog,IntPtr.Zero,"WorkerW",null))){belowIcons=icons;return prog;}
   IntPtr host=IntPtr.Zero;
   EnumWindows(delegate(IntPtr w,IntPtr arg){
    if(!ShellOwns(w)||!ShellOwns(FindWindowEx(w,IntPtr.Zero,"SHELLDLL_DefView",null)))return true;
    var candidate=FindWindowEx(IntPtr.Zero,w,"WorkerW",null);
    if(ShellOwns(candidate))host=candidate;
    return host==IntPtr.Zero;
   },IntPtr.Zero);return host;
  }
 }
 internal sealed class Desktop : IDisposable {
  HwndSource surface;MediaElement movie;Image poster;Window dock;IntPtr parent,hook,iconSibling,opaqueHost;Shell.ForegroundProc callback;
  IntPtr WallpaperWindow {get{return opaqueHost!=IntPtr.Zero?opaqueHost:surface.Handle;}}
  readonly Theme theme;readonly bool live;readonly string edge;readonly Dispatcher ui;readonly Action<string> report;
  internal string ClockLayout="Off";
  internal string ClockFont="Classic";
  internal event Action<Desktop> Ended;
  readonly DispatcherTimer health;bool locked,asleep,failed,playing,closed,subscribed;bool ending;
  internal Desktop(Theme selected,bool animate,string placement,Action<string> status){
   theme=selected;live=animate;edge=placement;report=status;ui=Dispatcher.CurrentDispatcher;
   health=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};health.Tick+=delegate{Refresh();};
  }
  internal void Start(){
   parent=Shell.Host(out iconSibling);if(parent==IntPtr.Zero)throw new InvalidOperationException("Explorer’s desktop layer is unavailable. Try Apply again once the desktop is visible.");
   AttachSurface(parent,iconSibling,Shell.PrimaryDisplayBounds());
   if(!Shell.CheckRaisedOrder(parent,WallpaperWindow,iconSibling))throw new InvalidOperationException("Explorer could not put the theme between its icons and its background.");
   if(edge!="Off")dock=MakeDock();
   if(live||dock!=null){
    callback=delegate{Queue(Refresh);};hook=Shell.SetWinEventHook(3,3,IntPtr.Zero,callback,0,0,0);health.Start();
   }
   SystemEvents.SessionSwitch+=Session;SystemEvents.PowerModeChanged+=Power;SystemEvents.DisplaySettingsChanged+=Display;subscribed=true;Refresh();
  }
  internal void AttachSurface(IntPtr target,IntPtr sibling,System.Drawing.Rectangle bounds){
   parent=target;iconSibling=sibling;
   if(iconSibling!=IntPtr.Zero){
    // Explorer composites a constant-alpha native child. WPF renders normally inside
    // it, so the video does not depend on WPF per-pixel layered-window composition.
    opaqueHost=Shell.CreateWindowEx(0x08080000,"STATIC","Stillform wallpaper",0x46000000,0,0,bounds.Width,bounds.Height,parent,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
    if(opaqueHost==IntPtr.Zero||!Shell.SetLayeredWindowAttributes(opaqueHost,0,255,2))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),"Could not create the opaque desktop surface.");
   }
   var p=new HwndSourceParameters(opaqueHost==IntPtr.Zero?"Stillform wallpaper":"Stillform renderer");
   p.ParentWindow=opaqueHost==IntPtr.Zero?parent:opaqueHost;p.WindowStyle=0x50000000;p.ExtendedWindowStyle=0x08000000;p.Width=bounds.Width;p.Height=bounds.Height;
   surface=new HwndSource(p);surface.Disposed+=delegate{Queue(delegate{if(!closed){Dispose();report("Desktop layer closed. Open the studio to apply again.");}});};surface.SizeToContent=SizeToContent.Manual;
   var panel=new Grid{Background=Brushes.Black,IsHitTestVisible=false,ClipToBounds=true,UseLayoutRounding=true,SnapsToDevicePixels=true};
   poster=new Image{Source=Catalog.DesktopPoster(theme.PosterPath,bounds.Width,bounds.Height),Stretch=Stretch.Fill};
   RenderOptions.SetBitmapScalingMode(poster,BitmapScalingMode.HighQuality);
   panel.Children.Add(poster);
   movie=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Stretch=Stretch.UniformToFill,IsMuted=true,Volume=0,Opacity=0};
   VideoLevels.Attach(movie);
   movie.MediaOpened+=delegate{if(playing)movie.Opacity=1;};
   movie.MediaEnded+=delegate{if(playing&&!closed){movie.Position=TimeSpan.Zero;movie.Play();}};
   movie.MediaFailed+=delegate{if(closed||!playing)return;failed=true;StopVideo();report("Live playback is unavailable. Showing the matching still.");};
   panel.Children.Add(movie);
   if(ClockLayout!="Off"){
    var clock=new DesktopClock();clock.SetStyle(ClockLayout,ClockFont);panel.Children.Add(clock);
   }
   surface.RootVisual=panel;
   var point=new Shell.Point{X=bounds.Left,Y=bounds.Top};
   if(!Shell.ScreenToClient(parent,ref point)||!Shell.SetWindowPos(WallpaperWindow,iconSibling,point.X,point.Y,bounds.Width,bounds.Height,0x50))throw new InvalidOperationException("Explorer could not position the wallpaper.");
  }
  void Queue(Action fn){if(!closed&&!ui.HasShutdownStarted)ui.BeginInvoke(new Action(delegate{if(!closed)fn();}));}
  void Session(object sender,SessionSwitchEventArgs e){Queue(delegate{if(e.Reason==SessionSwitchReason.SessionLock)locked=true;if(e.Reason==SessionSwitchReason.SessionUnlock)locked=false;Refresh();});}
  void Power(object sender,PowerModeChangedEventArgs e){Queue(delegate{if(e.Mode==PowerModes.Suspend)asleep=true;if(e.Mode==PowerModes.Resume)asleep=false;Refresh();});}
  void Display(object sender,EventArgs e){Queue(delegate{if(!ending){ending=true;Dispose();report("Display configuration changed. Original desktop is visible. Apply again to fit the new display.");}});}
  internal bool Active{get{return !closed&&surface!=null;}}
  void Refresh(){
   if(closed||ending)return;
   if(!Shell.IsWindow(parent)||surface==null||surface.IsDisposed||!Shell.IsWindow(surface.Handle)){
    ending=true;Dispose();report("Explorer restarted. Choose Apply to reattach the theme.");return;
   }
   bool hidden=locked||asleep||Shell.Covered();
   bool shouldPlay=live&&!failed&&!hidden&&Forms.SystemInformation.PowerStatus.PowerLineStatus!=Forms.PowerLineStatus.Offline;
   if(shouldPlay&&!playing){playing=true;movie.Source=new Uri(theme.Asset("live.mp4"));movie.Play();}
   else if(!shouldPlay&&playing)StopVideo();
   if(dock!=null){if(hidden&&dock.IsVisible)dock.Hide();if(!hidden&&!dock.IsVisible)dock.Show();}
  }
  void StopVideo(){playing=false;if(movie!=null){movie.Opacity=0;movie.Close();movie.Source=null;}}
  Window MakeDock(){
   var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(5)};
   var w=new Window{Title="Stillform dock",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,ShowInTaskbar=false,ShowActivated=false,Topmost=true,AllowsTransparency=true,Background=Brushes.Transparent};
   foreach(var entry in new[]{new[]{"Files","explorer.exe"},new[]{"Notes","notepad.exe"},new[]{"Calc","calc.exe"}}){
    var b=new Button{Content=entry[0],ToolTip="Open "+entry[0],Background=new SolidColorBrush(Color.FromRgb(45,57,50)),Foreground=Brushes.White,BorderThickness=new Thickness(0),Padding=new Thickness(12,6,12,6),Margin=new Thickness(2)};var target=entry[1];
    string folder=target=="explorer.exe"?Environment.GetFolderPath(Environment.SpecialFolder.Windows):Environment.SystemDirectory;
    string executable=System.IO.Path.Combine(folder,target);
    b.Click+=delegate{try{Process.Start(new ProcessStartInfo(executable){UseShellExecute=false});}catch(Exception e){report(e.Message);}};row.Children.Add(b);
   }
   w.Content=new Border{Background=new SolidColorBrush(Color.FromArgb(238,25,34,29)),CornerRadius=new CornerRadius(12),Child=row};
   w.SizeChanged+=delegate{var area=SystemParameters.WorkArea;w.Left=area.Left+(area.Width-w.ActualWidth)/2;w.Top=edge=="Top"?area.Top+8:area.Bottom-w.ActualHeight-8;};return w;
  }
  public void Dispose(){if(closed)return;closed=true;health.Stop();
   if(subscribed){SystemEvents.SessionSwitch-=Session;SystemEvents.PowerModeChanged-=Power;SystemEvents.DisplaySettingsChanged-=Display;}
   if(hook!=IntPtr.Zero)Shell.UnhookWinEvent(hook);if(dock!=null)dock.Close();StopVideo();if(surface!=null&&!surface.IsDisposed)surface.Dispose();
   if(opaqueHost!=IntPtr.Zero&&Shell.IsWindow(opaqueHost))Shell.DestroyWindow(opaqueHost);
   if(Ended!=null)Ended(this);
  }
 }
}

