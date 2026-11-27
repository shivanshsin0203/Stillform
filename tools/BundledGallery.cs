using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Stillform {
 internal static class BundledGallery {
  static readonly string adjacent = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"themes");
  static readonly bool hasLocalCatalog = UseAdjacentCatalog();
  static bool UseAdjacentCatalog(){
   var path=Path.Combine(adjacent,"catalog.json");
   if(!File.Exists(path))return false;
   var items=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Theme[]>(File.ReadAllText(path));
   // Upgrading beside the old Jupiter-only ZIP should still offer the library.
   return items==null||items.Length!=1||items[0]==null||items[0].Id!="jupiter";
  }
  static readonly Lazy<string> prepared = new Lazy<string>(Prepare);
  internal static string ThemesDirectory {get{return prepared.Value;}}

  internal static bool UsesAdjacent {get{return hasLocalCatalog;}}

  static string Prepare(){
   if(hasLocalCatalog)return adjacent;
   string appData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
   if(String.IsNullOrEmpty(appData)||!Path.IsPathRooted(appData))
    appData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   if(String.IsNullOrEmpty(appData))throw new IOException("Your local application data folder is unavailable.");
   string directory=Path.Combine(appData,"Stillform","Starter",BundledMedia.Version);
   foreach(var entry in BundledMedia.Files)EnsureAsset(directory,entry);
   return Path.Combine(directory,"themes");
  }
  static bool Matches(string path,long length,string digest){
   var file=new FileInfo(path);
   if(!file.Exists||file.Length!=length)return false;
   using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
   using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")==digest;
  }
  static void EnsureAsset(string root,BundledMedia.Entry entry){
   string target=Path.Combine(root,entry.Path);
   if(Matches(target,entry.Length,entry.Sha256))return;
   Directory.CreateDirectory(Path.GetDirectoryName(target));
   string pending=target+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream(entry.Resource))
    using(var output=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     if(source==null)throw new InvalidDataException("Missing built-in file "+entry.Path);
     source.CopyTo(output);
    }
    if(!Matches(pending,entry.Length,entry.Sha256))throw new InvalidDataException("Built-in file failed verification: "+entry.Path);
    try{
     if(File.Exists(target))File.Replace(pending,target,null);
     else File.Move(pending,target);
    }catch(IOException){if(!Matches(target,entry.Length,entry.Sha256))throw;}
   }finally{File.Delete(pending);}
  }
 }
}