using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Brush=System.Windows.Media.Brush;
using Brushes=System.Windows.Media.Brushes;

namespace Stillform {
 internal sealed partial class Studio : IDisposable {
  readonly Theme[] items;readonly Window win;readonly MediaElement preview;
  readonly Forms.NotifyIcon tray;readonly Icon trayIcon;Theme selected;Desktop active;bool quitting,previewOn;
  readonly AppearanceClient appearance=new AppearanceClient();
  readonly DesktopClock clockPreview=new DesktopClock();
  TaskbarStyle appliedTaskbar;
  bool appliedHidden,appliedWeather=true,appliedTray=true;
  const string Heading="Stillform";
  T Ui<T>(string name) where T:class{return (T)win.FindName(name);}
  internal Studio(Theme[] catalog){
   items=catalog;
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Gallery.xaml"))win=(Window)XamlReader.Load(stream);
   preview=Ui<MediaElement>("Preview");
   VideoLevels.Attach(preview);
   Ui<Grid>("ClockPreview").Children.Add(clockPreview);
   Ui<ComboBox>("TaskbarLayout").SelectionChanged+=delegate{ShowTaskbarOptions();};
   Ui<CheckBox>("ShowTray").Checked+=delegate{ShowTaskbarOptions();};
   Ui<CheckBox>("ShowTray").Unchecked+=delegate{ShowTaskbarOptions();};
   ShowTaskbarOptions();
   var fontPicker=Ui<ComboBox>("ClockFont");
   foreach(ComboBoxItem item in fontPicker.Items)item.FontFamily=DesktopClock.HeadlineFont((string)item.Content);
   Ui<ComboBox>("ClockLayout").SelectionChanged+=delegate{PreviewClock();};
   fontPicker.SelectionChanged+=delegate{PreviewClock();};
   PreviewClock();
   preview.MediaOpened+=delegate{if(previewOn)preview.Opacity=1;};
   preview.MediaEnded+=delegate{if(previewOn){preview.Position=TimeSpan.Zero;preview.Play();}};
   preview.MediaFailed+=delegate{if(previewOn){StopPreview();Ui<TextBlock>("PreviewLabel").Text="Still preview";Status("The media player could not open this preview. Showing the matching still.");}};
   Ui<RadioButton>("Still").Checked+=delegate{PreviewMode();};Ui<RadioButton>("Live").Checked+=delegate{PreviewMode();};
   Ui<Button>("Apply").Click+=delegate{
    var page=Ui<Grid>("StudioPage");if(!page.IsEnabled)return;
    page.IsEnabled=false;Ui<TextBlock>("ApplyCaption").Text="Applying…";
    win.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
     try{if(win.IsVisible&&!quitting)Apply();}
     finally{page.IsEnabled=true;Ui<TextBlock>("ApplyCaption").Text="Apply to desktop";}
    }));
   };
   Ui<Button>("Restore").Click+=delegate{Restore();};
   Ui<Button>("Source").Click+=delegate{try{Process.Start(new ProcessStartInfo(selected.Page){UseShellExecute=true});}catch(Exception e){Status(e.Message);}};
   var iconResource=new Uri("/Stillform;component/brand/stillform.ico",UriKind.Relative);
   using(var stream=System.Windows.Application.GetResourceStream(iconResource).Stream)
   using(var icon=new Icon(stream,Forms.SystemInformation.SmallIconSize))trayIcon=(Icon)icon.Clone();
   tray=new Forms.NotifyIcon{Text=Heading,Icon=trayIcon};
   tray.MouseUp+=delegate(object sender,Forms.MouseEventArgs e){
    if(e.Button==Forms.MouseButtons.Left||e.Button==Forms.MouseButtons.Right)ShowControls();
   };
   tray.BalloonTipClicked+=delegate{EditDesktop();};
   win.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(quitting)return;if(active!=null&&active.Active){e.Cancel=true;win.Hide();StopPreview();}else{quitting=true;}};
   win.Closed+=delegate{System.Windows.Application.Current.Shutdown();};win.StateChanged+=delegate{if(win.WindowState==WindowState.Minimized&&active!=null){win.Hide();}else PreviewMode();};win.IsVisibleChanged+=delegate{PreviewMode();};
   SetUpGallery();
  }
  string ClockOption(string control){return (string)((ComboBoxItem)Ui<ComboBox>(control).SelectedItem).Content;}
  void PreviewClock(){
   string layout=ClockOption("ClockLayout");
   Ui<ComboBox>("ClockFont").IsEnabled=layout!="Off";
   clockPreview.SetStyle(layout,ClockOption("ClockFont"));
  }
  void ShowTaskbarOptions(){
   bool rounded=TaskbarChoice()==TaskbarStyle.Rounded;
   Ui<StackPanel>("RoundedOptions").Visibility=rounded?Visibility.Visible:Visibility.Collapsed;
   Ui<TextBlock>("TrayHint").Visibility=Ui<CheckBox>("ShowTray").IsChecked==true?Visibility.Collapsed:Visibility.Visible;
  }
  TaskbarStyle TaskbarChoice(){return (TaskbarStyle)Enum.Parse(typeof(TaskbarStyle),(string)((ComboBoxItem)Ui<ComboBox>("TaskbarLayout").SelectedItem).Tag);}
  void StopPreview(){previewOn=false;preview.Visibility=Visibility.Hidden;preview.Close();preview.Source=null;}
  void PreviewMode(){
   if(preview==null||syncingDesktop)return;StopPreview();
   bool live=Ui<RadioButton>("Live").IsChecked==true;
   Ui<TextBlock>("PreviewLabel").Text=live?"Live preview":"Still preview";
   Ui<TextBlock>("ModeHint").Text=live?"Pauses when a maximized app covers the desktop.":"Still uses the least power.";
   if(selected==null||browsing||!win.IsVisible||win.WindowState==WindowState.Minimized||!live)return;
   previewOn=true;preview.Opacity=0;preview.Visibility=Visibility.Visible;preview.Source=new Uri(selected.Asset("live.mp4"));preview.Play();
  }
  void Status(string s){
   var status=Ui<TextBlock>("Status");status.Text=s;status.ToolTip=s;
   bool applied=active!=null&&active.Active;
   Ui<Button>("Restore").IsEnabled=applied;
   Ui<System.Windows.Shapes.Ellipse>("StatusDot").Fill=applied?(Brush)win.FindResource("Gold"):Brushes.DarkGray;
  }
  Desktop SelectedDesktop(){
   bool live=Ui<RadioButton>("Live").IsChecked==true;
   return new Desktop(selected,live,"Off",Status){ClockLayout=ClockOption("ClockLayout"),ClockFont=ClockOption("ClockFont")};
  }
  void Apply(){
   var taskbar=TaskbarChoice();
   bool hide=Ui<CheckBox>("HideIcons").IsChecked==true;
   bool weather=Ui<CheckBox>("ShowWeather").IsChecked==true,trayGroup=Ui<CheckBox>("ShowTray").IsChecked==true;
   var next=SelectedDesktop();
   StopPreview();
   string note;
   try{next.Start();note=appearance.Apply(taskbar,hide,weather,trayGroup);}
   catch(Exception e){
    next.Dispose();
    string message=e.Message;
    if(active!=null){try{appearance.Apply(appliedTaskbar,appliedHidden,appliedWeather,appliedTray);}catch(Exception restoreError){message+=" "+restoreError.Message;}}
    Status("Could not apply theme. "+message);PreviewMode();MessageBox.Show(win,message,"Desktop appearance",MessageBoxButton.OK,MessageBoxImage.Warning);return;
   }
   next.Ended+=delegate(Desktop layer){
    if(active!=layer)return;
    active=null;appliedTheme=null;DismissControls();tray.Visible=false;appearance.Dispose();RefreshCurrent();Status("Windows desktop restored.");
    if(!quitting&&!win.IsVisible)Open();
   };
   bool first=active==null;
   appliedTaskbar=taskbar;appliedHidden=hide;appliedWeather=weather;appliedTray=trayGroup;RememberDesktop();
   var old=active;active=next;if(old!=null)old.Dispose();tray.Visible=true;
   Status(selected.Title+" is on your desktop. "+note);win.Hide();StopPreview();
   if(first&&(taskbar==TaskbarStyle.Windows||trayGroup))tray.ShowBalloonTip(2500,Heading,"Click the Stillform icon by the clock to edit or restore your desktop.",Forms.ToolTipIcon.Info);
  }
  void Restore(){
   DismissControls();
   var previous=active;active=null;appliedTheme=null;
   if(previous!=null)previous.Dispose();
   appearance.Dispose();tray.Visible=false;RefreshCurrent();Status("Windows desktop restored.");
  }
  internal void Open(){
   DismissControls();
   if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
   win.Show();win.Activate();
  }
  void Quit(){quitting=true;Restore();win.Close();System.Windows.Application.Current.Shutdown();}
  internal void Check(){
   var taskbarPicker=Ui<ComboBox>("TaskbarLayout");
   if(TaskbarChoice()!=TaskbarStyle.Rounded || !taskbarPicker.Items.Cast<ComboBoxItem>().Select(item=>(string)item.Tag).SequenceEqual(new[]{"Rounded","Windows"}))
    throw new InvalidDataException("The taskbar picker must offer Rounded groups and Windows default.");
   foreach(ComboBoxItem option in taskbarPicker.Items){taskbarPicker.SelectedItem=option;if(TaskbarChoice().ToString()!=(string)option.Tag)throw new InvalidDataException("Taskbar style selection failed.");}
   foreach(ComboBoxItem option in Ui<ComboBox>("ClockLayout").Items){
    Ui<ComboBox>("ClockLayout").SelectedItem=option;
    bool enabled=ClockOption("ClockLayout")!="Off";
    if(Ui<ComboBox>("ClockFont").IsEnabled!=enabled || (clockPreview.Visibility==Visibility.Visible)!=enabled)
     throw new InvalidDataException("Clock visibility or font picker state is incorrect.");
    foreach(ComboBoxItem font in Ui<ComboBox>("ClockFont").Items){
     Ui<ComboBox>("ClockFont").SelectedItem=font;
     string name=ClockOption("ClockFont");GlyphTypeface glyph;
     if(name!="Classic"&&(!new Typeface(font.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out glyph)||!glyph.FamilyNames.Values.Contains(name)))
      throw new InvalidDataException("Clock font failed to load: "+name);
    }
   }
   if(Ui<StackPanel>("RoundedOptions").Visibility!=Visibility.Collapsed)throw new InvalidDataException("Windows default must not show rounded options.");
   taskbarPicker.SelectedIndex=0;
   if(Ui<StackPanel>("RoundedOptions").Visibility!=Visibility.Visible||Ui<CheckBox>("ShowWeather").IsChecked!=true||Ui<CheckBox>("ShowTray").IsChecked!=true)throw new InvalidDataException("Rounded groups should initially show both groups.");
   Ui<CheckBox>("ShowTray").IsChecked=false;taskbarPicker.SelectedIndex=1;taskbarPicker.SelectedIndex=0;
   if(Ui<TextBlock>("TrayHint").Visibility!=Visibility.Visible||Ui<CheckBox>("ShowWeather").IsChecked!=true||Ui<CheckBox>("ShowTray").IsChecked!=false)throw new InvalidDataException("Rounded group choices were lost.");
   Ui<CheckBox>("ShowTray").IsChecked=true;
   CheckGallery();CheckControls();
   // Keep the shell entirely out of this test. The invisible parent belongs to our process.
   var settings=new System.Windows.Interop.HwndSourceParameters("Stillform verification host");
   settings.WindowStyle=unchecked((int)0x80000000);settings.Width=320;settings.Height=180;
   using(var host=new System.Windows.Interop.HwndSource(settings)){
    var childSettings=new System.Windows.Interop.HwndSourceParameters("Test icon layer");
    childSettings.ParentWindow=host.Handle;childSettings.WindowStyle=0x40000000;
    using(var icons=new System.Windows.Interop.HwndSource(childSettings)){
    for(int attempt=0;attempt<2;attempt++){
     Ui<ComboBox>("ClockLayout").SelectedIndex=attempt;
     Ui<ComboBox>("ClockFont").SelectedIndex=attempt+1;
     using(var layer=SelectedDesktop()){
      var sibling=attempt==0?IntPtr.Zero:icons.Handle;
      layer.AttachSurface(host.Handle,sibling,new System.Drawing.Rectangle(0,0,320,180));
      var child=Shell.FindWindowEx(host.Handle,IntPtr.Zero,null,"Stillform wallpaper");
      if(child==IntPtr.Zero)throw new InvalidOperationException("The preview layer was not attached.");
      layer.Dispose();
      if(Shell.IsWindow(child)||!Shell.IsWindow(host.Handle))throw new InvalidOperationException("Layer cleanup failed.");
     }
    }
    }
   }
  }
  public void Dispose(){quitting=true;Restore();if(controls!=null)controls.Close();StopPreview();tray.Dispose();trayIcon.Dispose();}
 }
 internal static class Program {
  [STAThread]public static int Main(string[] args){
   if(args.Length==1&&args[0]=="--appearance-session"){
    int result=1;
    var worker=new Thread(new ThreadStart(delegate{try{result=AppearanceClient.Serve();}catch(IOException){}}));
    worker.SetApartmentState(ApartmentState.MTA);worker.Start();worker.Join();return result;
   }
   bool check=args.Length==1&&args[0]=="--verify";bool owner;
   using(var single=new Mutex(true,"Local\\Stillform.DesktopStudio.v1"+(check?".verify":""),out owner)){
    const string reopen="Local\\Stillform.DesktopStudio.open";
    if(!owner){if(!check){try{using(var signal=EventWaitHandle.OpenExisting(reopen))signal.Set();}catch(WaitHandleCannotBeOpenedException){MessageBox.Show("Open Stillform from the notification area.","Stillform");}}return 2;}
    try{var app=new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var themes=Catalog.Read();
     using(var studio=new Studio(themes)){
      if(check){studio.Check();return 0;}
      using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,reopen)){
       var listener=ThreadPool.RegisterWaitForSingleObject(signal,delegate(object state,bool timeout){if(!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(new Action(studio.Open));},null,-1,false);
       try{studio.Open();app.Run();}finally{listener.Unregister(null);}
      }
     }return 0;
    }catch(Exception e){if(!check)MessageBox.Show(e.Message,"Stillform",MessageBoxButton.OK,MessageBoxImage.Error);else Console.Error.WriteLine(e);return 1;}
   }
  }
 }
}

