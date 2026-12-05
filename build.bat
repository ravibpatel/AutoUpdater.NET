:: Build ZipExtractor, which AutoUpdater.NET embeds
msbuild "ZipExtractor\ZipExtractor.csproj" /restore /p:Configuration=Release /verbosity:minimal

:: Build every target framework and create the NuGet package in AutoUpdater.NET\build
msbuild "AutoUpdater.NET\AutoUpdater.NET.csproj" /restore /t:Pack /p:Configuration=Release /verbosity:minimal

pause
