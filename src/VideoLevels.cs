using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Stillform {
 internal sealed class VideoLevels : ShaderEffect {
  static readonly DependencyProperty InputProperty=RegisterPixelShaderSamplerProperty("Input",typeof(VideoLevels),0);
  static readonly List<WeakReference> waiting=new List<WeakReference>();
  static VideoLevels correction;
  static bool checkedLevels;
  static MediaPlayer probe;
  static DispatcherTimer timer;
  static readonly Stopwatch elapsed=new Stopwatch();

  VideoLevels(){
   var shader=new PixelShader();
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("VideoLevels.ps"))
    shader.SetStreamSource(stream);
   shader.Freeze();PixelShader=shader;UpdateShaderValue(InputProperty);Freeze();
  }

  internal static void Attach(MediaElement video){
   video.MediaOpened+=delegate{
    if(checkedLevels){video.Effect=correction;return;}
    if(!waiting.Exists(w=>w.Target==video))waiting.Add(new WeakReference(video));
    if(probe!=null)return;
    // Exercise the same WPF H.264 decoder as the wallpaper. Screenshots of
    // arbitrary scenes cannot tell intentional gray shadows from lifted black.
    string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"themes","playback-levels.mp4");
    if(!File.Exists(path)){Finish(false);return;}
    probe=new MediaPlayer{IsMuted=true,Volume=0};
    probe.MediaFailed+=ProbeFailed;
    timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
    timer.Tick+=Sample;elapsed.Restart();timer.Start();
    try{probe.Open(new Uri(path));probe.Play();}catch(InvalidOperationException){Finish(false);}
   };
  }
  static void ProbeFailed(object sender,ExceptionEventArgs e){if(sender==probe)Finish(false);}
  static void Sample(object sender,EventArgs e){
   if(elapsed.ElapsedMilliseconds>3000){Finish(false);return;}
   if(probe==null||probe.NaturalVideoWidth==0)return;
   // The five neutral patches represent black, quarter, mid, three-quarter
   // and white. Read their centers once a decoded frame is available.
   const int width=50,height=6;
   var drawing=new DrawingVisual();
   using(var dc=drawing.RenderOpen())dc.DrawVideo(probe,new Rect(0,0,width,height));
   var sample=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
   sample.Render(drawing);
   var row=new byte[width*4];
   sample.CopyPixels(new Int32Rect(0,height/2,width,1),row,width*4,0);
   int black=row[5*4],quarter=row[15*4],mid=row[25*4],threeQuarter=row[35*4],white=row[45*4];
   if(white-black<190||quarter<=black||mid<=quarter||threeQuarter<=mid||white<=threeQuarter)return;
   bool limited=black>=13&&black<=19&&white>=230&&white<=239&&quarter>=64&&quarter<=76&&mid>=118&&mid<=132&&threeQuarter>=172&&threeQuarter<=188;
   Finish(limited);
  }
  static void Finish(bool limited){
   if(timer!=null){timer.Stop();timer.Tick-=Sample;timer=null;}
   if(probe!=null){probe.MediaFailed-=ProbeFailed;probe.Close();probe=null;}
   elapsed.Stop();checkedLevels=true;
   if(limited)correction=new VideoLevels();
   foreach(var w in waiting){var video=w.Target as MediaElement;if(video!=null)video.Effect=correction;}
   waiting.Clear();
  }
 }
}
