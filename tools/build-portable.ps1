$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$work=Join-Path $project 'bin/portable-build'
$build=Join-Path $work 'build'
$payload=Join-Path $work 'payload'
[IO.Directory]::CreateDirectory($build) | Out-Null
[IO.Directory]::CreateDirectory((Join-Path $payload 'themes/jupiter')) | Out-Null
[IO.Directory]::CreateDirectory((Join-Path $payload 'notices')) | Out-Null
$utf8=New-Object Text.UTF8Encoding($false)
# Compile the original studio from a separate checkout. Only media path discovery changes.
$src=Join-Path $build 'src'
[IO.Directory]::CreateDirectory($src) | Out-Null
Get-ChildItem -LiteralPath (Join-Path $project 'src') | Copy-Item -Destination $src -Force -Recurse
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BundledGallery.cs') -Destination $src -Force
foreach($pair in @(@('Project.cs',2),@('VideoLevels.cs',1))){
 $path=Join-Path $src $pair[0]
 $old=[IO.File]::ReadAllText($path)
 $find='AppDomain.CurrentDomain.BaseDirectory,"themes"'
 if(([regex]::Matches($old,[regex]::Escape($find))).Count -ne $pair[1]){throw "Media path changed in $($pair[0])"}
 [IO.File]::WriteAllText($path,$old.Replace($find,'BundledGallery.ThemesDirectory'),$utf8)
}
# The installer runs before the studio reads its catalog. Only the portable build
# offers network installation; the folder edition reads its adjacent catalog.
foreach($name in 'PublisherLibrary.cs','wallpaper-sources.json'){
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $src -Force
}
$appFile=Join-Path $src 'App.cs'
$app=[IO.File]::ReadAllText($appFile)
if(!$app.Contains('var themes=Catalog.Read();')){throw 'Unknown app startup'}
[IO.File]::WriteAllText($appFile,$app.Replace('var themes=Catalog.Read();','if(!check)PublisherLibrary.Offer();var themes=Catalog.Read();'),$utf8)
$catalogFile=Join-Path $src 'Project.cs'
$code=[IO.File]::ReadAllText($catalogFile)
$line='var items=new JavaScriptSerializer().Deserialize<Theme[]>(File.ReadAllText(file));'
if(!$code.Contains($line)){throw 'Unknown catalog reader'}
$code=$code.Replace('string file=Path.Combine(BundledGallery.ThemesDirectory,"catalog.json");','').Replace($line,'var items=PublisherLibrary.Installed();')
[IO.File]::WriteAllText($catalogFile,$code,$utf8)
$catalog=[IO.File]::ReadAllText((Join-Path $project 'themes/catalog.json')) | ConvertFrom-Json
$entry=@($catalog | Where-Object { $_.Id -eq 'jupiter' -and $_.Page -eq 'https://svs.gsfc.nasa.gov/12021/' })
if($entry.Count -ne 1){throw 'Expected credited Jupiter pack'}
$json=ConvertTo-Json -InputObject $entry -Depth 5
[IO.File]::WriteAllText((Join-Path $payload 'themes/catalog.json'),$json,$utf8)
$media='themes/jupiter/live.mp4','themes/jupiter/still.png','themes/jupiter/thumb.jpg','themes/playback-levels.mp4'
foreach($path in $media){[IO.File]::Copy((Join-Path $project $path),(Join-Path $payload $path),$true)}
$notices='Audiowide-OFL.txt','CinzelDecorative-OFL.txt','Lobster-OFL.txt'
foreach($n in $notices){[IO.File]::Copy((Join-Path $src "fonts/$n"),(Join-Path $payload "notices/$n"),$true)}
[IO.File]::WriteAllText((Join-Path $payload 'notices/Credits.txt'),"Jupiter in Rotation`r`nNASA's Goddard Space Flight Center and the Space Telescope Science Institute`r`nhttps://svs.gsfc.nasa.gov/12021/`r`n`r`nEmbedded clock fonts: Audiowide, Cinzel Decorative and Lobster. The accompanying SIL Open Font License files contain the copyright notices and permissions.`r`n",$utf8)
$files=@('themes/catalog.json') + $media + @('notices/Credits.txt') + @($notices | ForEach-Object { "notices/$_" })
$entries=@()
$resources=@()
foreach($relative in $files){
 $path=Join-Path $payload $relative
 $hash=(Get-FileHash -LiteralPath $path).Hash
 $logical='starter.'+$relative.Replace('/','.')
 $resources+="/resource:$path,$logical"
 $entries+=('   new Entry("{0}","{1}",{2}L,"{3}"),' -f $relative,$logical,(Get-Item -LiteralPath $path).Length,$hash)
}
$meta="namespace Stillform { internal static class BundledMedia {`r`n"
$meta+='  internal const string Version = "jupiter-v4";'+"`r`n"
$meta+='  internal sealed class Entry { internal readonly string Path,Resource,Sha256; internal readonly long Length; internal Entry(string path,string resource,long length,string sha){Path=path;Resource=resource;Length=length;Sha256=sha;} }'+"`r`n"
$meta+='  internal static readonly Entry[] Files = new[]{'+"`r`n"+($entries -join "`r`n")+"`r`n  };`r`n } }`r`n"
[IO.File]::WriteAllText((Join-Path $src 'BundledMedia.cs'),$meta,$utf8)
$existing=[IO.File]::ReadAllText((Join-Path $project 'build.ps1'))
$replacement='@flags @mediaResources /resource:src\wallpaper-sources.json,wallpaper-sources.json src\PublisherLibrary.cs src\BundledGallery.cs src\BundledMedia.cs src\Project.cs'
if(!$existing.Contains('@flags src\Project.cs')){throw 'Unexpected compiler invocation'}
$add='$mediaResources=@('+(($resources | ForEach-Object { "'"+$_.Replace("'","''")+"'" }) -join ',')+")`r`n"
[IO.File]::WriteAllText((Join-Path $build 'build.ps1'),$add+$existing.Replace('@flags src\Project.cs',$replacement),$utf8)
& (Join-Path $build 'build.ps1')
$final=Join-Path $project 'bin/Stillform-Windows-x64.exe'
[IO.File]::Copy((Join-Path $build 'Stillform.exe'),$final,$true)
Get-Item -LiteralPath $final | Select-Object FullName,Length
Get-FileHash -LiteralPath $final
