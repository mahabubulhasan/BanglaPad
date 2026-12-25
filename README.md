# Bangla Pad

An early Windows-first writing pad built with Avalonia 12 and .NET 11. It converts the
[published Bangla Pad layout](https://uzzal.wordpress.com/2012/02/17/bangla-pad-updated/)
as you type. The standalone app does not install a system-wide input method.

## Run

With the .NET 11 SDK installed, run:

```powershell
dotnet run --project .\BanglaPad\BanglaPad.csproj
```

## Publish for Windows

Install the [.NET Native AOT prerequisites for Windows](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/#prerequisites),
including the Visual C++ toolchain, then run:

```powershell
dotnet publish .\BanglaPad\BanglaPad.csproj -c Release -r win-x64 --self-contained true -p:PublishAot=true
```

The output is in `BanglaPad\bin\Release\net11.0\win-x64\publish`. The application
does not require .NET to be installed on the target machine. Distribute the
entire publish directory: `BanglaPad.exe` also needs the native graphics DLLs,
including `libSkiaSharp.dll`, `libHarfBuzzSharp.dll`, and `av_libglesv2.dll`.

**A standalone single executable is not currently supported by this project.**
Native AOT's `PublishSingleFile` and `IncludeNativeLibrariesForSelfExtract`
settings do not bundle these native libraries. Producing one executable would
require additional project changes to
[statically link the native libraries](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/interop#linking).

## Current functionality

The editor supports multiple UTF-8 documents in tabs, new/open/save/save as,
live phonetic typing, Bangla/English mode (`Ctrl+Space`), optional Bangla digits, find and
replace, font and size selection, and the standard text editing shortcuts. Named
documents are autosaved after two seconds of inactivity. If the file changes
outside the app, autosave stops instead of overwriting it and keeps a recovery
copy; use Save as to preserve your changes. Untitled documents are saved as local recovery drafts
after two seconds of inactivity; after an unexpected exit, the app offers to
restore them. Drafts are stored in the user's local application data directory.
The full keyboard guide is available inside the app without an internet connection.
The quick reference is hidden at startup; use the Guide button to show or hide it. Document tabs
appear in the top bar. Use Rename in the top bar, double-click a
tab, right-click a tab and choose Rename, or press F2 to change its name.
For a saved document, enter the complete file name including its extension;
the file is renamed in its existing folder without replacing an existing file.
For an unsaved document, the name is used as the suggested file name when saving;
if it has no extension, `.txt` is suggested. The name is not retained in a
recovery draft until the document has been saved.
The writing area fills the available width; collapse the quick guide for more space.
The app starts at 800 by 550 device-independent pixels and can be resized down to 600 by 400.

Typing is case-sensitive. `+` joins characters and `++` inserts a literal plus.
Backspace reverses the most recently typed phonetic key while the current
composition remains active. The additional keys `y` → য়, `Y` → ্য and `W` → ৃ
follow the published examples. `R` → ড় and `Rh` → ঢ় map the two retroflex letters with nukta.
The spellings `bij+NGn` → বিজ্ঞান and `rYab` → ব়্যাব
are whole-word exceptions; the regular `j+NG` and `r` mappings apply elsewhere.

The first increment does not yet include printing or system-wide input. macOS
and Linux have not yet been validated.

## Checks

```powershell
dotnet build .\BanglaPad\BanglaPad.csproj
dotnet run --project .\BanglaPad.Tests\BanglaPad.Tests.csproj
dotnet run --project .\BanglaPad.HeadlessTests\BanglaPad.HeadlessTests.csproj
```

## Font

The bundled Noto Sans Bengali font is distributed under the SIL Open Font
License; its license is in `BanglaPad\Assets\Fonts\OFL.txt`.
