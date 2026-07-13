# HEIC Converter

A small Windows app for converting HEIC/HEIF photos to JPG, PDF, or GIF. It can rename output files and merge multiple HEIC files into one PDF.

## Download Package

Build the Windows ZIP:

```powershell
.\build_windows.ps1
```

The packaged app is created at:

```text
release\HEIC-Converter-Windows.zip
```

Users only need to extract the ZIP and double-click `HEIC Converter.exe`. The ZIP includes the `libheif` decoder folder that the app needs.

## Microsoft Store Package

Reserve the app name in Partner Center, then copy the exact **Package/Identity/Name** and **Package/Identity/Publisher** values into a local settings file:

```powershell
Copy-Item .\windows\store\StoreSettings.template.psd1 .\windows\store\StoreSettings.psd1
notepad .\windows\store\StoreSettings.psd1
```

Install the Windows 10 or Windows 11 SDK, then build the MSIX package:

```powershell
.\build_msix.ps1
```

The Store package is created at:

```text
release\HEIC-Converter-2026.7.10.0-x64.msix
```

The package is intentionally unsigned because Microsoft signs it during Store submission. Use `-PrepareOnly` to generate and inspect the staged package contents on a machine without the Windows SDK.

## Use

1. Click **Add Files** or drag HEIC/HEIF files into the app.
2. Choose the output folder.
3. Pick `jpg`, `pdf`, or `gif`.
4. Optionally enter a rename value.
5. Check **Merge selected files** to create one PDF from all selected images.
6. Click **Start**.

When converting multiple files with a rename value, the app adds `_01`, `_02`, and so on. Existing output files are not overwritten.


