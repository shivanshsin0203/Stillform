using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace Stillform {
 internal sealed partial class Studio {
  Window controls;
  Theme appliedTheme;
  bool appliedLive;
  string appliedClock,appliedFont;

  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
  [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr h);
  [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);

  void RefreshCurrent(){
   var title=appliedTheme==null?"Windows wallpaper":appliedTheme.Title;
   Ui<TextBlock>("CurrentTitle").Text=title;
   Ui<Button>("CurrentDesktop").IsEnabled=appliedTheme!=null;
   string tip=appliedTheme==null?Heading:Heading+" · "+(appliedLive?"Live":"Still")+" · "+title;
   tray.Text=tip.Length>63?tip.Substring(0,62)+"…":tip;
  }
  void RememberDesktop(){
   appliedTheme=selected;appliedLive=Ui<RadioButton>("Live").IsChecked==true;
   appliedFont=ClockOption("ClockFont");appliedClock=ClockOption("ClockLayout");
   RefreshCurrent();
  }
  void SetChoice(string name,string value){
   var box=Ui<ComboBox>(name);
   box.SelectedItem=box.Items.Cast<ComboBoxItem>().First(item=>(string)item.Content==value);
  }
  void EditDesktop(){
   if(appliedTheme==null){Open();return;}
   DismissControls();
   if(expanded)ExpandPreview(false);
   // Keep the player closed while restoring several controls from the applied snapshot.
   var wasSyncing=syncingDesktop;syncingDesktop=true;
   try{
    Ui<ListBox>("Cards").SelectedItem=library.First(c=>c.Theme==appliedTheme);
    Ui<RadioButton>(appliedLive?"Live":"Still").IsChecked=true;
    SetChoice("ClockLayout",appliedClock);SetChoice("ClockFont",appliedFont);
    var styles=Ui<ComboBox>("TaskbarLayout");styles.SelectedItem=styles.Items.Cast<ComboBoxItem>().First(i=>(string)i.Tag==appliedTaskbar.ToString());
    Ui<CheckBox>("ShowWeather").IsChecked=appliedWeather;Ui<CheckBox>("ShowTray").IsChecked=appliedTray;
    Ui<CheckBox>("HideIcons").IsChecked=appliedHidden;
    ShowStudio();
   }finally{syncingDesktop=wasSyncing;}
   if(win.IsVisible&&win.WindowState!=WindowState.Minimized)PreviewMode();
   Open();
  }
  bool syncingDesktop;
  Window CreateControls(){
   Window panel;
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("QuickPanel.xaml"))panel=(Window)XamlReader.Load(stream);
   panel.Resources.MergedDictionaries.Add(win.Resources);
   var art=(Grid)panel.FindName("QuickArt");
   art.SizeChanged+=delegate{art.Clip=new RectangleGeometry(new Rect(art.RenderSize),7,7);};
   ((Button)panel.FindName("Dismiss")).Click+=delegate{DismissControls();};
   ((Button)panel.FindName("Edit")).Click+=delegate{EditDesktop();};
   ((Button)panel.FindName("BrowseQuick")).Click+=delegate{DismissControls();Browse("All",true);Open();};
   ((Button)panel.FindName("RestoreQuick")).Click+=delegate{DismissControls();Restore();Open();};
   ((Button)panel.FindName("QuitQuick")).Click+=delegate{DismissControls();Quit();};
   panel.Deactivated+=delegate{DismissControls();};
   panel.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape){DismissControls();e.Handled=true;}};
   panel.SourceInitialized+=delegate{
    int rounded=2;
    DwmSetWindowAttribute(new WindowInteropHelper(panel).Handle,33,ref rounded,4);
   };
   return panel;
  }
  void FillControls(Window panel){
   var card=library.First(c=>c.Theme==appliedTheme);
   ((System.Windows.Controls.Image)panel.FindName("AppliedImage")).Source=card.Thumbnail;
   ((TextBlock)panel.FindName("AppliedTitle")).Text=appliedTheme.Title;
   ((TextBlock)panel.FindName("QuickDetails")).Text=(appliedLive?"Live wallpaper":"Still wallpaper")+"   ·   "+(appliedClock=="Off"?"Clock off":appliedClock);
  }
  void DismissControls(){
   if(controls==null||!controls.IsVisible)return;
   controls.Hide();((System.Windows.Controls.Image)controls.FindName("AppliedImage")).Source=null;
  }
  static System.Drawing.Point PanelPosition(System.Drawing.Point cursor,Rectangle work,int w,int h,int gap){
   int left=cursor.X+gap+w<=work.Right?cursor.X+gap:cursor.X-gap-w;
   int top=cursor.Y-gap-h>=work.Top?cursor.Y-gap-h:cursor.Y+gap;
   return new System.Drawing.Point(Math.Max(work.Left+gap,Math.Min(left,work.Right-w-gap)),Math.Max(work.Top+gap,Math.Min(top,work.Bottom-h-gap)));
  }
  void ShowControls(){
   if(quitting||appliedTheme==null)return;
   if(controls==null)controls=CreateControls();
   FillControls(controls);
   var point=Forms.Cursor.Position;var work=Forms.Screen.FromPoint(point).WorkingArea;
   var handle=new WindowInteropHelper(controls).EnsureHandle();
   const uint moveOnly=0x0015; // NOSIZE | NOZORDER | NOACTIVATE
   if(!controls.IsVisible)SetWindowPos(handle,IntPtr.Zero,work.Left+8,work.Top+8,0,0,moveOnly);
   var content=(FrameworkElement)controls.Content;
   content.Measure(new System.Windows.Size(controls.Width,Double.PositiveInfinity));
   double scale=Math.Max(96u,GetDpiForWindow(handle))/96.0;
   var pos=PanelPosition(point,work,(int)Math.Ceiling(controls.Width*scale),(int)Math.Ceiling(content.DesiredSize.Height*scale),(int)Math.Ceiling(8*scale));
   SetWindowPos(handle,IntPtr.Zero,pos.X,pos.Y,0,0,moveOnly);
   controls.Show();SetForegroundWindow(handle);controls.Activate();((Button)controls.FindName("Edit")).Focus();
  }
  void CheckControls(){
   var mark=selected;
   appliedTaskbar=TaskbarChoice();appliedHidden=true;RememberDesktop();
   var panel=CreateControls();
   try{
    FillControls(panel);
    if(((TextBlock)panel.FindName("AppliedTitle")).Text!=mark.Title||((System.Windows.Controls.Image)panel.FindName("AppliedImage")).Source==null)throw new InvalidDataException("Tray artwork or active title is missing.");
    Browse("All",true);
    if(library.Length>1)ChooseResult(library.First(c=>c.Theme!=mark));
    FillControls(panel);
    if(((TextBlock)panel.FindName("AppliedTitle")).Text!=mark.Title)throw new InvalidDataException("Browsing changed the applied wallpaper.");
    var display=new Rectangle(-1920,0,1920,1040);
    foreach(var point in new[]{new System.Drawing.Point(-1900,20),new System.Drawing.Point(-2,1050)}){
     var anchor=PanelPosition(point,display,410,450,10);
     if(!display.Contains(new Rectangle(anchor.X,anchor.Y,410,450)))throw new InvalidDataException("Tray panel lies outside screen.");
    }
   }finally{panel.Close();appliedTheme=null;RefreshCurrent();}

  }
 }
}
