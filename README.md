# Bangla Pad

An early Windows-first writing pad built with Avalonia 12 and .NET 11. It converts the
[published Bangla Pad layout](https://uzzal.wordpress.com/2012/02/17/bangla-pad-updated/)
as you type. The standalone app does not install a system-wide input method.

## Run and publish

With the .NET 11 SDK installed:

```powershell
dotnet run --project .\BanglaPad\BanglaPad.csproj
dotnet publish .\BanglaPad\BanglaPad.csproj -c Release -r win-x64
```

The second command produces a self-contained Native AOT build in
`BanglaPad\bin\Release\net11.0\win-x64\publish`. It requires the Windows Native
AOT build prerequisites, including the Visual C++ toolchain. Distribute the
entire publish directory; the native graphics libraries are separate files.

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
Use the Guide button to collapse or reopen the quick reference. Document tabs
appear in the top bar; the document heading displays the file name and is not
an editable file-renaming control.

Typing is case-sensitive. `+` joins characters and `++` inserts a literal plus.
Backspace reverses the most recently typed phonetic key while the current
composition remains active. Characters without documented mappings, including
`y`, `Y`, and `W`, remain literal.

The published examples `HwrDy` → হৃদয় and `bij+NGn` → বিজ্ঞান cannot both be
derived from the documented key table: the former uses an unspecified `y`,
and the latter lacks the `a` needed for the vowel sign. These cases are
retained as failing regression checks until their intended behavior is resolved.

The first increment does not yet include printing or system-wide input. macOS
and Linux have not yet been validated.

## Checks

```powershell
dotnet build .\BanglaPad\BanglaPad.csproj
dotnet run --project .\BanglaPad.Tests\BanglaPad.Tests.csproj
dotnet run --project .\BanglaPad.HeadlessTests\BanglaPad.HeadlessTests.csproj
```

The regression runner currently reports the two unresolved examples above.

## Font

The bundled Noto Sans Bengali font is distributed under the SIL Open Font
License; its license is in `BanglaPad\Assets\Fonts\OFL.txt`.
