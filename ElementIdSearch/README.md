# Navisworks Element ID Finder

This add-in for Navisworks 2024 lists model element IDs and searches/selects matching elements.

## Build

```powershell
dotnet build .\ElementIdSearch\ElementIdSearch.csproj -c Release
```

## Install

Copy `ElementIdSearch.dll` to:

```text
%APPDATA%\Autodesk Navisworks Manage 2024\Plugins\ElementIdSearch
```

Restart Navisworks 2024 and open the Add-Ins tab.
