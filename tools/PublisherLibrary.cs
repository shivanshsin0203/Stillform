using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Stillform {
 internal static class PublisherLibrary {
  public sealed class Pack {
   public string Id { get; set; }
   public string Title { get; set; }
   public string Group { get; set; }
   public string Description { get; set; }
   public string Credit { get; set; }
   public string Page { get; set; }
   public string PosterUrl { get; set; }
   public string VideoUrl { get; set; }
   public string PosterHash { get; set; }
   public string VideoHash { get; set; }
   public int Width { get; set; }
   public int Height { get; set; }
   public long PosterBytes { get; set; }
   public long VideoBytes { get; set; }
   public Theme Entry(){return new Theme{Id=Id,Title=Title,Group=Group,Description=Description,Credit=Credit,Page=Page,Width=Width,Height=Height};}
  }

  static readonly JavaScriptSerializer json=new JavaScriptSerializer();
  static readonly Lazy<Pack[]> manifest=new Lazy<Pack[]>(delegate {
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("wallpaper-sources.json"))
   using(var input=new StreamReader(stream))return json.Deserialize<Pack[]>(input.ReadToEnd());
  });

  static string DirectoryFor(Pack pack){return Path.Combine(BundledGallery.ThemesDirectory,pack.Id);}
  static bool Sized(string path,long bytes){var f=new FileInfo(path);return f.Exists&&f.Length==bytes;}
  static bool Ready(Pack pack){
   var dir=DirectoryFor(pack);
   return Sized(Path.Combine(dir,"live.mp4"),pack.VideoBytes)&&Sized(Path.Combine(dir,"still.jpg"),pack.PosterBytes)
    &&File.Exists(Path.Combine(dir,"thumb.jpg"));
  }
  internal static Theme[] Installed(){
   var file=Path.Combine(BundledGallery.ThemesDirectory,"catalog.json");
   var bundled=json.Deserialize<Theme[]>(File.ReadAllText(file));
   if(BundledGallery.UsesAdjacent)return bundled;
   return bundled.Concat(manifest.Value.Where(Ready).Select(pack=>pack.Entry())).ToArray();
  }
  static string Digest(string path){
   using(var input=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
  }
  static void Fetch(string url,string destination,long size,string expected,CancellationToken token){
   if(Sized(destination,size)&&Digest(destination)==expected)return;
   var uri=new Uri(url);
   if(uri.Scheme!="https"||uri.Host!="motionbgs.com"||size<1||String.IsNullOrEmpty(expected))throw new InvalidDataException("Invalid publisher metadata.");
   var part=destination+".part";
   try{
    var request=(HttpWebRequest)WebRequest.Create(uri);
    request.Timeout=30000;request.ReadWriteTimeout=45000;request.UserAgent="Stillform/4.1";
    using(token.Register(request.Abort))
    using(var response=(HttpWebResponse)request.GetResponse()){
     if(response.ResponseUri.Scheme!="https")throw new IOException("Publisher did not return an HTTPS download.");
     using(var input=response.GetResponseStream())using(var output=File.Create(part)){
      byte[] buffer=new byte[81920];int read;
      while((read=input.Read(buffer,0,buffer.Length))>0){
       token.ThrowIfCancellationRequested();
       if(output.Length+read>size)throw new InvalidDataException("The publisher file has changed.");
       output.Write(buffer,0,read);
      }
     }
    }
    if(!Sized(part,size)||Digest(part)!=expected)throw new InvalidDataException("The publisher file did not match its verified download.");
    if(File.Exists(destination))File.Replace(part,destination,null);else File.Move(part,destination);
   }finally{if(File.Exists(part))File.Delete(part);}
  }
  static void SaveThumbnail(string dir){
   var path=Path.Combine(dir,"thumb.jpg");
   var bmp=Catalog.Image(Path.Combine(dir,"still.jpg"),360);
   var jpg=new JpegBitmapEncoder{QualityLevel=88};jpg.Frames.Add(BitmapFrame.Create(bmp));
   string tmp=path+".part";
   try{
    using(var output=File.Create(tmp))jpg.Save(output);
    if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  internal static void Install(Action<string> report,CancellationToken token){
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   foreach(var pack in manifest.Value){
    token.ThrowIfCancellationRequested();
    if(Ready(pack))continue;
    string dir=DirectoryFor(pack);Directory.CreateDirectory(dir);
    report("Downloading "+pack.Title+"…");
    Fetch(pack.PosterUrl,Path.Combine(dir,"still.jpg"),pack.PosterBytes,pack.PosterHash,token);
    Fetch(pack.VideoUrl,Path.Combine(dir,"live.mp4"),pack.VideoBytes,pack.VideoHash,token);
    SaveThumbnail(dir);
    report((1+manifest.Value.Count(Ready))+" of "+(1+manifest.Value.Length)+" wallpapers ready");
   }
  }

  internal static void Offer(){
   if(BundledGallery.UsesAdjacent||manifest.Value.All(Ready))return;
   int total=1+manifest.Value.Length, installed=1+manifest.Value.Count(Ready);
   long bytes=manifest.Value.Where(p=>!Ready(p)).Sum(p=>p.PosterBytes+p.VideoBytes);
   var window=new Window{Title="Stillform · Wallpaper library",Width=480,SizeToContent=SizeToContent.Height,
    WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,Background=new SolidColorBrush(Color.FromRgb(27,29,31)),Foreground=Brushes.White};
   var body=new StackPanel{Margin=new Thickness(26)};window.Content=body;
   body.Children.Add(new TextBlock{Text="Your wallpaper library",FontSize=26,FontFamily=new FontFamily("Georgia")});
   var detail=new TextBlock{Text=String.Format(CultureInfo.CurrentCulture,"{0} of {1} wallpapers installed. Download the remaining 4K stills and live videos from MotionBGs to this PC (about {2:0.00} GB). Once installed, they work offline.",installed,total,bytes/1e9),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12)};
   body.Children.Add(detail);
   var progress=new ProgressBar{Height=4,Maximum=total,Value=installed,Margin=new Thickness(0,0,0,12)};body.Children.Add(progress);
   var download=new Button{Content="Download full library",Padding=new Thickness(10,6,10,6),IsDefault=true};
   var open=new Button{Content="Open installed wallpapers",Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,6,0,0)};
   body.Children.Add(download);body.Children.Add(open);
   CancellationTokenSource cancel=null;bool closeAfterStop=false;
   window.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
    if(cancel!=null){e.Cancel=true;closeAfterStop=true;cancel.Cancel();open.IsEnabled=false;}
   };
   open.Click+=delegate{window.Close();};
   download.Click+=async delegate{
    if(cancel!=null)return;
    cancel=new CancellationTokenSource();download.IsEnabled=false;open.Content="Stop and open installed wallpapers";
    var token=cancel.Token;bool complete=false;
    try{
     await Task.Run(()=>Install(message=>window.Dispatcher.Invoke(new Action(delegate{
      detail.Text=message;progress.Value=1+manifest.Value.Count(Ready);
     })),token));
     complete=true;
    }catch(Exception e){
     if(!token.IsCancellationRequested)detail.Text="Download paused. "+e.GetBaseException().Message+" Completed wallpapers are saved. Retry here or reopen Stillform later.";
    }finally{cancel.Dispose();cancel=null;}
    if(complete||closeAfterStop){window.Close();return;}
    download.Content="Retry download";download.IsEnabled=true;open.IsEnabled=true;open.Content="Open installed wallpapers";
   };
   window.ShowDialog();
  }
 }
}