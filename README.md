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

## Use

1. Click **Add HEIC Files**.
2. Choose the output folder.
3. Pick `jpg`, `pdf`, or `gif`.
4. Optionally enter a rename value.
5. Check **Merge selected HEIC files into one PDF** to create one PDF from all selected images.
6. Click **Convert**.

When converting multiple files with a rename value, the app adds `_01`, `_02`, and so on. Existing output files are not overwritten.


