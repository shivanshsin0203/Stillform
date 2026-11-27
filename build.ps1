$ErrorActionPreference='Stop'
$payload=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'payload')).Path
$mediaResources=foreach($file in Get-ChildItem -LiteralPath $payload -Recurse -File){
 $relative=$file.FullName.Substring($payload.Length+1).Replace('\','.')
 '/resource:'+$file.FullName+',starter.'+$relative
}
$framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$compiler=Join-Path $framework 'csc.exe'
if(!(Test-Path $compiler)){throw 'Install Windows .NET Framework 4.8 or later to build Stillform.'}
$references=@('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','System.Xaml.dll','WPF/WindowsBase.dll','WPF/PresentationCore.dll','WPF/PresentationFramework.dll','WPF/UIAutomationClient.dll','WPF/UIAutomationTypes.dll')
$flags=foreach($name in $references){'/reference:'+(Join-Path $framework $name)}
Push-Location $PSScriptRoot
$appResources=[IO.Path]::GetTempFileName()
try {
 # WPF resolves packaged fonts and brand assets from the .g.resources stream.
 $writer=New-Object System.Resources.ResourceWriter($appResources)
 try {
  foreach($family in 'CinzelDecorative','Lobster','Audiowide'){
   foreach($suffix in '-Regular.ttf','-OFL.txt'){
    $name=$family+$suffix
    $stream=[IO.File]::OpenRead((Join-Path $PSScriptRoot "src\fonts\$name"))
    $writer.AddResource('fonts/'+$name.ToLowerInvariant(),$stream,$true)
   }
  }
  foreach($name in 'stillform.ico','stillform-header.png'){
   $stream=[IO.File]::OpenRead((Join-Path $PSScriptRoot "src\brand\$name"))
   $writer.AddResource('brand/'+$name,$stream,$true)
  }
 }finally{$writer.Dispose()}
 & $compiler /nologo /target:winexe /platform:x64 /optimize+ /out:Stillform.exe /win32icon:src\brand\stillform.ico /win32manifest:src\app.manifest /resource:src\Gallery.xaml,Gallery.xaml /resource:src\QuickPanel.xaml,QuickPanel.xaml /resource:src\VideoLevels.ps,VideoLevels.ps "/resource:$appResources,Stillform.g.resources" @flags @mediaResources src\BundledGallery.cs src\BundledMedia.cs src\Project.cs src\Desktop.cs src\DesktopClock.cs src\Appearance.cs src\VideoLevels.cs src\StudioGallery.cs src\StudioTray.cs src\App.cs
 if($LASTEXITCODE){throw 'Compilation failed.'}
}finally{[IO.File]::Delete($appResources);Pop-Location}

