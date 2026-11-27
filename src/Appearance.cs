using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Stillform {
 internal enum TaskbarStyle { Windows=0, Rounded=1 }
 // The helper owns the temporary Explorer changes. Closing the studio's pipe,
 // including when its process exits unexpectedly, runs the same restoration.
 internal sealed class AppearanceClient : IDisposable {
  Process helper;
  internal string Apply(TaskbarStyle taskbar,bool hideIcons,bool showWeather,bool showTray){
   if(taskbar==TaskbarStyle.Windows&&!hideIcons){Dispose();return "";}
   if(helper==null || helper.HasExited){
    if(helper!=null)helper.Dispose();
    helper=Process.Start(new ProcessStartInfo {
     FileName=System.Reflection.Assembly.GetExecutingAssembly().Location,Arguments="--appearance-session",
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
    });
   }
   helper.StandardInput.WriteLine(((int)taskbar).ToString(System.Globalization.CultureInfo.InvariantCulture)+(hideIcons?"1":"0")+(showWeather?"1":"0")+(showTray?"1":"0"));
   helper.StandardInput.Flush();
   var response=helper.StandardOutput.ReadLineAsync();
   if(!response.Wait(7000)){Dispose();throw new InvalidOperationException("Explorer took too long to respond. Reapply once the desktop is ready.");}
   string reply=response.Result;
   if(reply==null||!reply.StartsWith("OK ",StringComparison.Ordinal)){
    Dispose();throw new InvalidOperationException(reply??"The desktop appearance helper stopped.");
   }
   return reply.Substring(3);
  }
  public void Dispose(){
   if(helper==null)return;
   try{helper.StandardInput.Close();helper.WaitForExit(4000);}finally{helper.Dispose();helper=null;}
  }
  internal static int Serve(){
   if(!Console.IsInputRedirected||!Console.IsOutputRedirected)return 1;
   var dispatcher=Dispatcher.CurrentDispatcher;int result=0;
   using(var style=new ShellAppearance()){
    // The pipe can block indefinitely. Keep the hook's installing thread pumping.
    var reader=new Thread(new ThreadStart(delegate{
     try{
      string command;
      while((command=Console.ReadLine())!=null){
       if((command.Length!=4&&command.Length!=2)||command.Trim('0','1').Length!=0){result=2;break;}
       string note=dispatcher.Invoke(new Func<string>(delegate{return style.Apply((TaskbarStyle)(command[0]-'0'),command[1]=='1',command.Length==2||command[2]=='1',command.Length==2||command[3]=='1');}));
       Console.WriteLine("OK "+note);Console.Out.Flush();
      }
     }catch(Exception e){result=1;try{Console.WriteLine("Could not style the desktop. "+e.GetBaseException().Message);Console.Out.Flush();}catch(IOException){}}
     finally{
      try{dispatcher.Invoke(new Action(style.Dispose));}
      finally{dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);}
     }
    }));
    reader.Start();Dispatcher.Run();reader.Join();
   }
   return result;
  }
 }

 internal sealed class ShellAppearance : IDisposable {
  [DllImport("user32")]static extern bool ShowWindow(IntPtr hwnd,int command);
  [DllImport("user32")]static extern int GetWindowRgn(IntPtr hwnd,IntPtr region);
  [DllImport("user32")]static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool repaint);
  [DllImport("user32")]static extern uint GetDpiForWindow(IntPtr hwnd);
  [DllImport("user32")]static extern bool IsChild(IntPtr parent,IntPtr child);
  [DllImport("gdi32")]static extern IntPtr CreateRectRgn(int x,int y,int right,int bottom);
  [DllImport("gdi32")]static extern IntPtr CreateRoundRectRgn(int x,int y,int right,int bottom,int w,int h);
  [DllImport("gdi32")]static extern int CombineRgn(IntPtr dest,IntPtr left,IntPtr right,int mode);
  [DllImport("gdi32")]static extern bool EqualRgn(IntPtr left,IntPtr right);
  [DllImport("gdi32")]static extern bool DeleteObject(IntPtr obj);
  [StructLayout(LayoutKind.Sequential)]struct AppBarData {
   internal uint size;internal IntPtr hwnd;internal uint callback,edge;internal Shell.Rect rect;internal IntPtr param;
  }
  [DllImport("shell32")]static extern UIntPtr SHAppBarMessage(uint message,ref AppBarData data);
  readonly DispatcherTimer resize;
  AutomationElement root;
  IntPtr bar,original,owned,hiddenList;
  readonly Shell.ForegroundProc windowChanged;
  IntPtr foregroundHook,geometryHook,taskbarHook,observed;
  bool disposed;
  bool layoutChanged,weatherVisible=true,trayVisible=true;
  internal ShellAppearance(){
   windowChanged=WindowChanged;
   resize=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
   resize.Tick+=delegate{resize.Stop();RefreshLater();};
  }
  internal string Apply(TaskbarStyle requested,bool hideIcons,bool showWeather,bool showTray){
    weatherVisible=showWeather;trayVisible=showTray;
    bool compact=requested==TaskbarStyle.Rounded;
    if(compact && bar==IntPtr.Zero)StartBar();
    if(!compact)StopBar();
    string result=compact?RefreshBar(true):"";
    if(hideIcons && hiddenList==IntPtr.Zero){
     var list=DesktopList();
     if(list==IntPtr.Zero)throw new InvalidOperationException("Explorer's desktop icon view is unavailable.");
     if((Shell.GetWindowLong(list,-16)&0x10000000)!=0){
      hiddenList=list;
      ShowWindow(list,0);
      if((Shell.GetWindowLong(list,-16)&0x10000000)!=0)throw new InvalidOperationException("Windows kept the desktop icons visible.");
     }
    }
    if(!hideIcons)RestoreIcons();
    return result;
  }
  internal static IntPtr DesktopList(){
   IntPtr view=Shell.FindWindowEx(Shell.FindWindow("Progman",null),IntPtr.Zero,"SHELLDLL_DefView",null);
   if(!Shell.ShellOwns(view)){
    view=IntPtr.Zero;
    Shell.EnumWindows(delegate(IntPtr window,IntPtr arg){
     if(!Shell.ShellOwns(window))return true;
     var child=Shell.FindWindowEx(window,IntPtr.Zero,"SHELLDLL_DefView",null);
     if(!Shell.ShellOwns(child))return true;
     view=child;return false;
    },IntPtr.Zero);
   }
   if(view==IntPtr.Zero)return IntPtr.Zero;
   var list=Shell.FindWindowEx(view,IntPtr.Zero,"SysListView32","FolderView");
   return Shell.ShellOwns(list)?list:IntPtr.Zero;
  }
  void RestoreIcons(){
   if(hiddenList!=IntPtr.Zero && DesktopList()==hiddenList)ShowWindow(hiddenList,8);
   hiddenList=IntPtr.Zero;
  }
  static IntPtr WindowRegion(IntPtr window){
   var region=CreateRectRgn(0,0,0,0);
   if(GetWindowRgn(window,region)!=0)return region;
   DeleteObject(region);return IntPtr.Zero;
  }
  static IntPtr CopyRegion(IntPtr source){
   if(source==IntPtr.Zero)return IntPtr.Zero;
   var copy=CreateRectRgn(0,0,0,0);
   if(CombineRgn(copy,source,IntPtr.Zero,5)==0){DeleteObject(copy);throw new InvalidOperationException("Windows could not copy the taskbar shape.");}
   return copy;
  }
  void StartBar(){
   bar=Shell.FindWindow("Shell_TrayWnd",null);
   if(!Shell.ShellOwns(bar)){bar=IntPtr.Zero;throw new InvalidOperationException("The Windows taskbar is unavailable.");}
   original=WindowRegion(bar);
   foregroundHook=Shell.SetWinEventHook(3,3,IntPtr.Zero,windowChanged,0,0,0);
   if(foregroundHook==IntPtr.Zero)throw new InvalidOperationException("Windows could not watch for maximized apps.");
   ObserveForeground();
   uint process;uint thread=Shell.GetWindowThreadProcessId(bar,out process);
   if(thread!=0)taskbarHook=Shell.SetWinEventHook(0x8000,0x800B,IntPtr.Zero,windowChanged,process,thread,0);
   root=AutomationElement.FromHandle(bar);
  }
  void ObserveForeground(){
   var window=Shell.GetForegroundWindow();
   if(window==observed)return;
   if(geometryHook!=IntPtr.Zero){Shell.UnhookWinEvent(geometryHook);geometryHook=IntPtr.Zero;}
   observed=window;
   uint process;uint thread=Shell.GetWindowThreadProcessId(window,out process);
   if(thread!=0)geometryHook=Shell.SetWinEventHook(0x800B,0x800B,IntPtr.Zero,windowChanged,process,thread,0);
  }
  void WindowChanged(IntPtr hook,uint evt,IntPtr window,int obj,int child,uint thread,uint time){
   if(bar==IntPtr.Zero||disposed)return;
   if(hook==foregroundHook){ObserveForeground();layoutChanged=true;}
   else if(hook==taskbarHook){
    // Structure and geometry of Explorer's taskbar or its child windows.
    if((evt>0x8004&&evt!=0x800B)||(window!=bar&&!IsChild(bar,window)))return;
    layoutChanged=true;
   }else if(hook!=geometryHook||window!=observed||obj!=0||child!=0)return;
   if(!resize.IsEnabled)resize.Start();
  }
  void RefreshLater(){
    if(disposed||bar==IntPtr.Zero)return;
    bool layout=layoutChanged;layoutChanged=false;
    try{RefreshBar(layout);}catch{RestoreRegion();}
  }
  bool IsCurrentBar(){return bar!=IntPtr.Zero&&Shell.FindWindow("Shell_TrayWnd",null)==bar&&Shell.ShellOwns(bar);}
  static bool AutoHide(){
   var info=new AppBarData{size=(uint)Marshal.SizeOf(typeof(AppBarData))};
   return (SHAppBarMessage(4,ref info).ToUInt64()&1)!=0;
  }
  string RefreshBar(bool layout){
   if(!IsCurrentBar())return "Reapply after Explorer restarts.";
   if(Shell.Covered()){
    RestoreRegion();
    return "";
   }
   if(!layout&&owned!=IntPtr.Zero)return "";
   Shell.Rect box;
   if(!Shell.GetWindowRect(bar,out box))throw new InvalidOperationException("Windows could not measure the taskbar.");
   int width=box.R-box.L,height=box.B-box.T;
   if(height<12||width<height||AutoHide()){
    RestoreRegion();return "Windows is managing the auto-hidden or vertical taskbar.";
   }
   double scale=Math.Max(1,GetDpiForWindow(bar)/96.0);
   var spans=new List<Tuple<int,int>>();
   var excluded=new List<Tuple<int,int>>();
   bool foundApps=false;
   try{
    var cache=new CacheRequest();cache.Add(AutomationElement.BoundingRectangleProperty);cache.Add(AutomationElement.ClassNameProperty);cache.Add(AutomationElement.AutomationIdProperty);
    AutomationElementCollection buttons;
    using(cache.Activate())buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
    foreach(AutomationElement button in buttons){
     var info=button.Cached;var r=info.BoundingRectangle;
     if(r.IsEmpty||r.Width<2||r.Bottom<=box.T||r.Top>=box.B||r.Right<=box.L||r.Left>=box.R)continue;
     var span=Tuple.Create(Math.Max(0,(int)Math.Floor(r.Left)-box.L),Math.Min(width,(int)Math.Ceiling(r.Right)-box.L));
     if(HideButton(info.AutomationId,info.ClassName,weatherVisible,trayVisible))excluded.Add(span);
     else spans.Add(span);
     if(info.ClassName.IndexOf("TaskListButton",StringComparison.Ordinal)>=0)foundApps=true;
    }
   }catch(ElementNotAvailableException){foundApps=false;}
   var tray=Shell.FindWindowEx(bar,IntPtr.Zero,"TrayNotifyWnd",null);Shell.Rect trayBounds;
   if(tray!=IntPtr.Zero&&Shell.GetWindowRect(tray,out trayBounds))(trayVisible?spans:excluded).Add(Tuple.Create(Math.Max(0,trayBounds.L-box.L),Math.Min(width,trayBounds.R-box.L)));
   if(!foundApps){spans.Clear();spans.Add(Tuple.Create(0,width));}
   var result=RoundedRegion(spans,excluded,width,height,scale);
   try{
    if(original!=IntPtr.Zero)CombineRgn(result,result,original,1);
    if(owned==IntPtr.Zero||!EqualRgn(result,owned)){
     var copy=CopyRegion(result);
     if(SetWindowRgn(bar,result,true)==0){DeleteObject(copy);throw new InvalidOperationException("Windows declined the taskbar appearance.");}
     result=IntPtr.Zero; // Windows owns this handle after a successful call.
     if(owned!=IntPtr.Zero)DeleteObject(owned);owned=copy;
    }
   }finally{if(result!=IntPtr.Zero)DeleteObject(result);}
   if(!foundApps)return "Windows exposed a single taskbar strip. Rounded edges are active.";
   return "";
  }
  internal static bool HideButton(string id,string className,bool weather,bool tray){
   return (!weather&&id=="WidgetsButton")||(!tray&&className.StartsWith("SystemTray.",StringComparison.Ordinal));
  }
  internal static IntPtr RoundedRegion(List<Tuple<int,int>> spans,List<Tuple<int,int>> excluded,int width,int height,double scale){
   spans.Sort((a,b)=>a.Item1.CompareTo(b.Item1));
   int pad=(int)Math.Ceiling(5*scale),margin=(int)Math.Ceiling(3*scale);
   int radius=(int)Math.Ceiling(14*scale);
   var result=CreateRectRgn(0,0,0,0);
   try{
    int left=spans[0].Item1,right=spans[0].Item2;
    for(int i=1;i<=spans.Count;i++){
     if(i<spans.Count && spans[i].Item1-right<36*scale){right=Math.Max(right,spans[i].Item2);continue;}
     int start=Math.Max(0,left-pad),end=Math.Min(width,right+pad);
     var segment=CreateRoundRectRgn(start,margin,end+1,height-margin+1,radius*2,radius*2);
     try{if(segment==IntPtr.Zero||CombineRgn(result,result,segment,2)==0)throw new InvalidOperationException("Windows could not build the taskbar shape.");}
     finally{if(segment!=IntPtr.Zero)DeleteObject(segment);}
     if(i<spans.Count){left=spans[i].Item1;right=spans[i].Item2;}
    }
    // Keep hidden controls out of the region even when adjacent padding overlaps them.
    foreach(var hole in excluded){
     var cut=CreateRectRgn(hole.Item1,0,hole.Item2,height);
     try{if(cut==IntPtr.Zero||CombineRgn(result,result,cut,4)==0)throw new InvalidOperationException("Windows could not mask the taskbar group.");}
     finally{if(cut!=IntPtr.Zero)DeleteObject(cut);}
    }
    return result;
   }catch{DeleteObject(result);throw;}
  }
  void RestoreRegion(){
   if(owned==IntPtr.Zero)return;
   if(IsCurrentBar()){
    var current=WindowRegion(bar);
    try{
     if(current!=IntPtr.Zero&&EqualRgn(current,owned)){
      var replacement=CopyRegion(original);
      if(SetWindowRgn(bar,replacement,true)==0&&replacement!=IntPtr.Zero)DeleteObject(replacement);
     }
    }finally{if(current!=IntPtr.Zero)DeleteObject(current);}
   }
   DeleteObject(owned);owned=IntPtr.Zero;
  }
  void StopBar(){
   if(bar==IntPtr.Zero)return;
   if(foregroundHook!=IntPtr.Zero){Shell.UnhookWinEvent(foregroundHook);foregroundHook=IntPtr.Zero;}
   if(taskbarHook!=IntPtr.Zero){Shell.UnhookWinEvent(taskbarHook);taskbarHook=IntPtr.Zero;}
   if(geometryHook!=IntPtr.Zero){Shell.UnhookWinEvent(geometryHook);geometryHook=IntPtr.Zero;}observed=IntPtr.Zero;
   RestoreRegion();
   root=null;
   if(original!=IntPtr.Zero){DeleteObject(original);original=IntPtr.Zero;}bar=IntPtr.Zero;
  }
  public void Dispose(){
   if(disposed)return;
   disposed=true;resize.Stop();
   try{RestoreIcons();}finally{StopBar();}
  }
 }
}
