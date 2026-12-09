# Build status

- compile: success
- installer: success
- smoke test: success
- run: https://github.com/jgreenlcom-eng/gamevis-studio-native/actions/runs/48226971320

## build.log (last 100 lines)

~~~text
  Determining projects to restore...
  Restored D:\a\gamevis-studio-native\gamevis-studio-native\src\GameVis\GameVis.csproj (in 10.27 sec).
D:\a\gamevis-studio-native\gamevis-studio-native\src\GameVis\App.xaml.cs(40,45): warning CS8602: Dereference of a possibly null reference. [D:\a\gamevis-studio-native\gamevis-studio-native\src\GameVis\GameVis_ianzokbs_wpftmp.csproj]
D:\a\gamevis-studio-native\gamevis-studio-native\src\GameVis\App.xaml.cs(40,45): warning CS8602: Dereference of a possibly null reference. [D:\a\gamevis-studio-native\gamevis-studio-native\src\GameVis\GameVis.csproj]
  GameVis -> D:\a\gamevis-studio-native\gamevis-studio-native\src\GameVis\bin\Release\net8.0-windows\win-x64\GameVis Studio.dll
  GameVis -> D:\a\gamevis-studio-native\gamevis-studio-native\publish\
~~~

## setup.log (last 100 lines)

~~~text
Inno Setup 6 Command-Line Compiler
Copyright (C) 1997-2026 Jordan Russell. All rights reserved.
Portions Copyright (C) 2000-2026 Martijn Laan. All rights reserved.
Portions Copyright (C) 2001-2004 Alex Yackimoff. All rights reserved.
https://www.innosetup.com

Compiler engine version: Inno Setup 6.7.1
Non-commercial use only

Preprocessing
   Reading file: C:\Program Files (x86)\Inno Setup 6\ISPPBuiltins.iss
Parsing [Setup] section, line 7
Parsing [Setup] section, line 8
Parsing [Setup] section, line 9
Parsing [Setup] section, line 10
Parsing [Setup] section, line 11
Parsing [Setup] section, line 12
Parsing [Setup] section, line 13
Parsing [Setup] section, line 14
Parsing [Setup] section, line 15
Parsing [Setup] section, line 16
Parsing [Setup] section, line 17
Parsing [Setup] section, line 18
Parsing [Setup] section, line 19
Parsing [Setup] section, line 20
Parsing [Setup] section, line 21
Parsing [Setup] section, line 22
Parsing [Setup] section, line 23
Parsing [Setup] section, line 24
Parsing [Setup] section, line 25
Creating output directory: D:\a\gamevis-studio-native\gamevis-studio-native\dist
Reading file (WizardImageFile)
Reading file (WizardSmallImageFile)
Preparing Setup program executable
   Verification successful
   Updating icons (Setup.e32)
   Updating version info (Setup.e32)
Determining language code pages
Parsing [Languages] section, line 28
   Reading file: C:\Program Files (x86)\Inno Setup 6\Default.isl
   Messages in script file
Reading default messages from Default.isl
Parsing [Languages] section, line 28
   Reading file: C:\Program Files (x86)\Inno Setup 6\Default.isl
Parsing [LangOptions], [Messages], and [CustomMessages] sections
   Messages in script file
Reading [Code] section
Parsing [Tasks] section, line 31
Parsing [Icons] section, line 37
Parsing [Icons] section, line 38
Parsing [Run] section, line 41
Parsing [Files] section, line 34
Creating setup files
   Verification successful
   Updating icons (Setup.exe)
   Compressing: D:\a\gamevis-studio-native\gamevis-studio-native\installer\..\publish\GameVis Studio.exe
   Compressing: D:\a\gamevis-studio-native\gamevis-studio-native\installer\..\publish\assets\sample-session.json
   Compressing Setup program executable
   Updating version info (Setup.exe)
   Updating manifest (Setup.exe)


Successful compile (22.141 sec). Resulting Setup program filename is:
D:\a\gamevis-studio-native\gamevis-studio-native\dist\GameVis-Studio-Setup.exe
~~~

## smoke.log (last 100 lines)

~~~text
Installer: GameVis-Studio-Setup.exe (58.2 MB)
Installer exit code: 0
Installed exe: C:\Users\runneradmin\AppData\Local\Programs\GameVis Studio\GameVis Studio.exe
Desktop shortcut OK -> C:\Users\runneradmin\AppData\Local\Programs\GameVis Studio\GameVis Studio.exe
Launch result: {"ok":true,"players":12,"menuKey":"Insert","mode":"sim"}
SMOKE TEST PASSED
~~~

