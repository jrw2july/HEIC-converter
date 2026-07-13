# Microsoft Store packaging

The Store package wraps the native x64 WinForms build and the bundled `libheif` decoder in an MSIX package.

## One-time setup

1. Reserve **HEIC Converter** in Partner Center.
2. Open the product's **Product identity** page.
3. Copy `StoreSettings.template.psd1` to `StoreSettings.psd1`.
4. Replace the identity name and publisher with the exact Partner Center values.
5. Install the Windows 10 or Windows 11 SDK so `MakeAppx.exe` is available.

`StoreSettings.psd1` is ignored by Git because the Partner Center identity is account-specific. The template remains in source control.

## Build

From the repository root:

```powershell
.\build_msix.ps1
```

To generate the staging directory and manifest without `MakeAppx.exe`:

```powershell
.\build_msix.ps1 -PrepareOnly
```

The completed package is written to `release\HEIC-Converter-<version>-x64.msix`. Upload that package on the **Packages** page of the Partner Center submission. Microsoft signs the package after certification.

Before submission, run the Windows App Certification Kit and test the Store package on a clean Windows 10 or Windows 11 machine.
