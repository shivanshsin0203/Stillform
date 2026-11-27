using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Stillform {
 public sealed class Theme {
  public string Id {get;set;} public string Group {get;set;} public string Title {get;set;}
  public string Description {get;set;} public string Credit {get;set;} public string Page {get;set;}
  public int Width {get;set;} public int Height {get;set;}
  public string Asset(string name){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"themes",Id,name);}
  public string PosterPath {
   get {
    string png=Asset("still.png");
    return File.Exists(png) ? png : Asset("still.jpg");
   }
  }
 }
 internal static class Catalog {
  internal static Theme[] Read(){
   string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"themes","catalog.json");
   var items=new JavaScriptSerializer().Deserialize<Theme[]>(File.ReadAllText(file));
   if(items==null||items.Length==0)throw new InvalidDataException("The theme catalog is empty.");
   var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var t in items){
    Uri url;
    if(t==null||String.IsNullOrWhiteSpace(t.Id)||!t.Id.All(c=>Char.IsLetterOrDigit(c)||c=='-')||!ids.Add(t.Id)||String.IsNullOrWhiteSpace(t.Title)||!Uri.TryCreate(t.Page,UriKind.Absolute,out url)||url.Scheme!="https")throw new InvalidDataException("Invalid theme catalog entry.");
    foreach(var asset in new[]{t.Asset("thumb.jpg"),t.PosterPath,t.Asset("live.mp4")})if(!File.Exists(asset))throw new FileNotFoundException(t.Title+" is missing "+Path.GetFileName(asset));
    if(url.UserInfo.Length!=0||!url.IsDefaultPort||!(url.Host=="motionbgs.com"||url.Host=="svs.gsfc.nasa.gov"))throw new InvalidDataException("Unrecognized publisher link.");
   }
   return items;
  }
  internal static BitmapImage Image(string file,int width){
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=width;image.UriSource=new Uri(file);image.EndInit();image.Freeze();return image;
  }
  internal static BitmapSource DesktopPoster(string file,int width,int height){
   // Crop from the complete image before resampling. A width-only decode
   // discards detail on portrait and taller-than-source displays.
   BitmapSource source=Image(file,0);
   int sourceWidth=source.PixelWidth, sourceHeight=source.PixelHeight;
   double cover=Math.Max((double)width/sourceWidth,(double)height/sourceHeight);
   int cropWidth=Math.Max(1,Math.Min(sourceWidth,(int)Math.Round(width/cover)));
   int cropHeight=Math.Max(1,Math.Min(sourceHeight,(int)Math.Round(height/cover)));
   if(cropWidth!=sourceWidth || cropHeight!=sourceHeight){
    var crop=new Int32Rect((sourceWidth-cropWidth)/2,(sourceHeight-cropHeight)/2,cropWidth,cropHeight);
    source=new CroppedBitmap(source,crop);
   }
   if(width==cropWidth && height==cropHeight){source.Freeze();return source;}
   var scale=new ScaleTransform((double)width/cropWidth,(double)height/cropHeight);
   var resized=new TransformedBitmap(source,scale);
   // Keep just the monitor-sized pixels after this one-time WIC resample.
   var output=new WriteableBitmap(resized);output.Freeze();return output;
  }
 }
}
