using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace Stillform {
 internal sealed class DesktopClock : Grid {
  readonly StackPanel lines=new StackPanel();
  readonly TextBlock large=new TextBlock(),date=new TextBlock(),time=new TextBlock();
  readonly TextBlock weekday=new TextBlock();
  readonly Run face=new Run(),period=new Run();
  readonly DispatcherTimer tick=new DispatcherTimer();
  string layout="Off",fontName="Classic";
  internal DesktopClock(){
   IsHitTestVisible=false;ClipToBounds=true;
   lines.VerticalAlignment=VerticalAlignment.Top;
   lines.Effect=new DropShadowEffect{Color=Colors.Black,Opacity=.8,BlurRadius=9,ShadowDepth=2};
   large.Inlines.Add(face);large.Inlines.Add(period);
   lines.Children.Add(weekday);lines.Children.Add(large);lines.Children.Add(date);lines.Children.Add(time);Children.Add(lines);
   tick.Tick+=delegate{Update();};
   IsVisibleChanged+=delegate{Update();};
   Loaded+=delegate{Update();};Unloaded+=delegate{tick.Stop();};
   SizeChanged+=delegate{Place();};
   Visibility=Visibility.Collapsed;
  }
  internal static FontFamily HeadlineFont(string name){
   if(name=="Classic")return new FontFamily("Bahnschrift");
   return new FontFamily(new Uri("pack://application:,,,/Stillform;component/"),"./fonts/#"+name);
  }
  internal void SetStyle(string placement,string font){
    layout=placement;fontName=font;
    Visibility=layout=="Off"?Visibility.Collapsed:Visibility.Visible;
    bool left=layout=="Left clock",classic=font=="Classic";
    var secondary=left?new SolidColorBrush(Color.FromRgb(227,224,232)):Brushes.White;
    lines.HorizontalAlignment=left?HorizontalAlignment.Left:HorizontalAlignment.Center;
    foreach(var text in new[]{large,date,time,weekday}){
     text.Foreground=secondary;text.TextAlignment=left?TextAlignment.Left:TextAlignment.Center;
     text.FontFamily=new FontFamily("Segoe UI");
    }
    large.Foreground=Brushes.White;large.FontFamily=HeadlineFont(font);
    large.FontWeight=classic?FontWeights.Light:FontWeights.Normal;
    Typography.SetNumeralAlignment(large,classic?FontNumeralAlignment.Tabular:FontNumeralAlignment.Normal);
    weekday.FontFamily=large.FontFamily;weekday.FontWeight=classic?FontWeights.Medium:FontWeights.Normal;
    weekday.Visibility=left?Visibility.Visible:Visibility.Collapsed;
    period.Foreground=secondary;period.FontWeight=FontWeights.Medium;
    period.FontFamily=classic?large.FontFamily:date.FontFamily;
    date.FontWeight=left?FontWeights.Normal:FontWeights.SemiBold;time.FontWeight=FontWeights.Medium;
    if(!classic){time.FontFamily=large.FontFamily;time.FontWeight=FontWeights.Normal;}
    time.Visibility=left?Visibility.Collapsed:Visibility.Visible;Place();Update();
  }
  void Place(){
   if(ActualWidth<=0||ActualHeight<=0)return;
   bool left=layout=="Left clock";
   double unit=Math.Min(ActualWidth/1536.0,ActualHeight/864.0);
   bool script=fontName=="Lobster";
   large.FontSize=Math.Max(1,(script?76:(left?66:64))*unit);
   weekday.FontSize=Math.Max(1,(script?21:15)*unit);weekday.Margin=new Thickness(0,0,0,3*unit);
   period.FontSize=Math.Max(1,16*unit);
   date.FontSize=Math.Max(1,15*unit);time.FontSize=Math.Max(1,(script?20:15)*unit);
   date.Margin=new Thickness(0,(left?0:3)*unit,0,0);time.Margin=new Thickness(0,9*unit,0,0);
   lines.Margin=new Thickness(left?ActualWidth*.075:0,ActualHeight*(left?.37:.075),0,0);
  }
  void Update(){
   tick.Stop();if(layout=="Off")return;
   var now=DateTime.Now;var culture=CultureInfo.CurrentCulture;
   bool left=layout=="Left clock";
   string localTime=now.ToString("t",culture),suffix=now.ToString("tt",culture);
   bool trailingPeriod=left&&suffix.Length>0&&localTime.EndsWith(suffix,StringComparison.CurrentCulture);
   string day=now.ToString("dddd",culture);
   if(fontName=="Classic")day=String.Join("\u2002",TextElements(day.ToUpper(culture)));
   else if(fontName=="Audiowide")day=day.ToUpper(culture);
   else day=culture.TextInfo.ToTitleCase(day);
   weekday.Text=left?day:"";
   face.Text=left?(trailingPeriod?localTime.Substring(0,localTime.Length-suffix.Length).TrimEnd():localTime):day;
   period.Text=trailingPeriod?"\u2002"+suffix:"";
   date.Text=now.ToString(left?"d MMMM":"d MMMM yyyy",culture);
   if(!left){date.Text=date.Text.ToUpper(culture);time.Text=now.ToString("t",culture);}
   if(IsLoaded&&IsVisible){tick.Interval=TimeSpan.FromMilliseconds(60000-now.Second*1000-now.Millisecond+35);tick.Start();}
  }
  static string[] TextElements(string text){
   var parts=new System.Collections.Generic.List<string>();
   var e=StringInfo.GetTextElementEnumerator(text);while(e.MoveNext())parts.Add(e.GetTextElement());return parts.ToArray();
  }
 }
}
