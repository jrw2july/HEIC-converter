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

## Website

The `docs/` folder contains a static download page for GitHub Pages or your own website.

Recommended GitHub Pages setup:

1. Create a GitHub repository named `HEIC-converter`.
2. Push this repository.
3. Upload `release\HEIC-Converter-Windows.zip` to a GitHub Release.
4. Enable GitHub Pages from the `docs/` folder on the default branch.

The page currently links to:

```text
https://github.com/jrw2july/HEIC-converter/releases/latest/download/HEIC-Converter-Windows.zip
```

If you use a different repo name, update the two links in `docs/index.html`.

## Python Source App

The original Python/Tkinter source remains in `app.py` and `heic_converter.py` for development and tests. The packaged Windows download uses the native WinForms app in `windows/`.
