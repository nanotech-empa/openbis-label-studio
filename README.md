# openBIS Label Studio

A Windows desktop app for lab members to look up samples and substances in **openBIS**, preview exact label layouts (with P-touch-style millimeter rulers and printable-area guides), and print **12 mm** and **24 mm** Brother P-touch labels in a couple of clicks.

---

## What You Need Before Starting

Make sure your lab computer has:

- **Windows 10 or Windows 11 (64-bit / x64)**
- **Brother PT-P700** label printer(s) loaded with **12 mm** and/or **24 mm** tape
- An **openBIS account** and your lab's **openBIS server URL** (for example, `https://openbis.your-institution.ch`)

---

## Step 1: Install Required Software

Do these three one-time steps on the lab PC (skip any item that is already installed). You do **not** need Visual Studio or a separate .NET installation — the release `.zip` already bundles the .NET 10 runtime.

### 1. Install Python 3.9+ and `pybis`
1. Download and install **Python 3** (3.9 or newer) from [python.org/downloads](https://www.python.org/downloads/).
   - **Important:** During installation, check **"Add python.exe to PATH"**.
2. Open **PowerShell** (or **Command Prompt**) and install `pybis`:
   ```powershell
   pip install pybis
   ```
3. Verify Python and `pybis` are ready:
   ```powershell
   python --version
   python -c "import pybis; print('pybis OK')"
   ```
   You should see a Python version number and `pybis OK`.

### 2. Install Brother Printer Drivers
1. Install the **Brother PT-P700** Windows printer driver from Brother's support website (if not already installed).
2. Connect your printer(s) and confirm they show up under Windows **Settings → Bluetooth & devices → Printers & scanners** (for example, one queue for 12 mm tape and another for 24 mm tape).

### 3. Install the Brother b-PAC SDK (64-bit / x64)
1. Download the **Brother b-PAC SDK (64-bit, version 3.1 or later)** from the [Brother b-PAC Developer page](https://support.brother.com/g/s/es/dev/en/bpac/download/index.html).
   - **Important:** Make sure you install the **64-bit (x64)** version, not the 32-bit version.
2. Run the installer with the default options.

---

## Step 2: Download & Install openBIS Label Studio

1. Open the [**GitHub Releases**](https://github.com/nanotech-empa/openbis-label-studio/releases) page and download the latest `openBIS-Label-Studio-...-win-x64.zip` file.
2. Right-click the downloaded `.zip` file and choose **Extract All...** into a permanent folder on your PC (for example, `C:\Apps\`).
   - Do **not** run the app from inside the `.zip` archive without extracting it first.
3. Open the extracted `openBISLabelStudio` folder and **keep all files in the folder together** — especially `OpenBISLabelStudio.exe`, `openbis_fetch.py`, and the `templates\` subfolder.
4. *(Optional)* Create a Desktop shortcut: right-click **`OpenBISLabelStudio.exe`** → **Show more options** → **Send to → Desktop (create shortcut)**.
5. Double-click **`OpenBISLabelStudio.exe`** to launch the app.

> **Note:** All your settings are saved automatically in a `config\` folder next to `OpenBISLabelStudio.exe`. You never need to edit configuration files by hand.

---

## Step 3: First-Time Setup (3-Step Wizard)

The first time you open the app, a 3-step setup wizard opens automatically.

### 1. Connection
1. Enter your lab's **openBIS Instance URL** (for example, `https://openbis.your-institution.ch`).
2. Get a **Personal Access Token (PAT)** from openBIS:
   - Log in to the openBIS web interface (ELN-LIMS).
   - Go to **Utilities → User Profile** (or **Personal Access Tokens**).
   - Generate a new token (or copy your active one) and paste it into the **Personal Access Token** field.
   - *(Tip: Check **Show token** if you want to verify what you pasted.)*
3. Click **Test Connection**. Once it reports a successful connection, click **Next >**.

### 2. Object Types & Templates
Your openBIS object types load automatically in the table.

1. Use the **Filter** box to search for object types (such as *Substance*, *Substrate*, or *Sample*).
2. Check **Use** next to every object type you want available in the main window.
   - Enabled types are automatically grouped alphabetically at the top of the list so they are easy to review.
3. Choose a **Template Style** for each checked type and inspect the live example previews at the bottom:
   - **`Molecule / Substance`**
     - **Small Box (12 mm):** Sample name, PermID QR code, evaporation temperature (°C), and username *(left blank if unavailable)*.
     - **Magnet (12 mm):** Sample name, PermID QR code, evaporation temperature (°C), username *(left blank if unavailable)*, and special storage icons (poisonous, flammable, dark, dry, freezer, fridge, no oxygen, tightly closed).
     - **Flask (24 mm):** Chemical structure image (from openBIS `ELN_PREVIEW`), sample name, storage location, and PermID QR code *(plus supplier molecule name if present in your template)*.
   - **`Generic / Free-text`**
     - **Small Box (12 mm):** Sample name and PermID QR code.
     - **Magnet (12 mm) & Flask (24 mm):** Sample name, PermID QR code, and an editable **Free Text** line.
4. Click **Next >**.

### 3. Printer Routing
1. Select the installed Windows printer queue for each of the three label slots (all Windows printers are listed, regardless of how they are named on your PC):
   - **Small Box (12mm)**
   - **Magnet (12mm)**
   - **Flask (24mm)**
2. Click **Finish** to save your setup and open the main window.

You can change any of these settings at any time later by clicking **Settings...** in the main window.

---

## Step 4: How to Use the App

1. **Select the OpenBIS Type** in the top dropdown (for example, *Substance*).
2. **Select your item** in the second dropdown.
   - Use **Sort** (**Modification Date**, **Name**, or **PermID**) and the **`↓` / `↑`** toggle button on the right to find your latest or specific sample quickly.
3. **Check the label previews**
   - Choosing an item automatically renders previews for all three label sizes (you can also click **Load Templates** at any time to refresh).
   - Each preview matches **Brother P-touch Editor**:
     - The **top and left millimeter rulers** show the exact physical length and width of the tape (hover over a preview to see the exact `W × H mm` readout).
     - The **dotted inner rectangle** marks the template's printable area.
   - Both the main window and Settings open at their largest comfortable size by default, and you can drag the window borders smaller if you want them side-by-side with openBIS.
4. **Edit optional fields (if needed)**
   - **Evaporation Temp** *(Molecule / Substance)*: Automatically filled from openBIS in °C when available. The *Small Box* and *Magnet* fields stay synced — edit either box and press **Enter** (or click outside the box) to refresh both previews.
   - **Free Text** *(Generic / Free-text)*: Type a note into the *Magnet* or *Flask* text box and press **Enter** (or click outside the box) to update that preview.
5. **Choose which labels to print & click Print Labels**
   - Use the checkbox in the top-right corner of each card to select or deselect that label.
   - Confirm the **Printer** dropdown at the bottom of each card *(any printer change is saved automatically for next time)*.
   - Click **Print Labels**.

---

## Troubleshooting & Tips

- **My openBIS token expired:** The app automatically pops up a token update dialog. Paste your fresh Personal Access Token, save, and the app retries your request automatically.
- **No internet / openBIS unreachable at startup:** Your previously configured object types still load so you can inspect settings or fix connection details.
- **Edited Evaporation Temp or Free Text didn't appear on the preview:** Press **Enter** or click anywhere outside the text box so the preview refreshes before clicking **Print Labels**.
- **Python or `pybis` error message:** Open PowerShell and run `python --version` and `python -c "import pybis"` to confirm Python is on `PATH` and `pybis` is installed in that Python environment.
- **Labels fail to render or print:** Verify that the **64-bit Brother b-PAC SDK** is installed and that your Brother PT-P700 queues appear in Windows **Printers & scanners**.
- **Customizing label layouts (advanced):** The `.lbx` templates live inside the `templates\` subfolder and can be edited in **Brother P-touch Editor** — keep the existing object names (`name`, `PermidQRCode`, `evaporationTemperature`, `studiedBy`, `storageLocation`, `supplierOwnName`, `elnPreview`, `freeText`, and icon names) so the app can populate them automatically.

---

## Credits

This application was created by **Fabio Lopes** with the help of **Gemini**.

---

<details>
<summary><strong>For Developers: Building, Testing &amp; Publishing from Source</strong></summary>

### Additional Build Prerequisites

- **.NET 10 SDK**
- **Visual Studio 2022/2026 (or MSBuild Build Tools)** — build with `MSBuild.exe` rather than `dotnet build`, because `dotnet build` does not resolve the Brother b-PAC COM reference (`MSB4803`).
- **`pytest`** for Python tests (`pip install pybis pytest`).

### Build, Test &amp; Publish

```powershell
# Build Debug & Release (pass /t:Restore,Build after cleaning obj/)
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" OpenBISLabelStudio.slnx /t:Restore,Build /p:Configuration=Debug /v:minimal
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" OpenBISLabelStudio.slnx /t:Restore,Build /p:Configuration=Release /v:minimal

# Run C# unit & WinForms integration tests
& ".\OpenBISLabelStudio.Tests\bin\Debug\net10.0-windows\OpenBISLabelStudio.Tests.exe"
& ".\OpenBISLabelStudio.Tests\bin\Release\net10.0-windows\OpenBISLabelStudio.Tests.exe"

# Run Python openbis_fetch.py tests
pytest tests/test_openbis_fetch.py -v

# Create a clean self-contained Windows x64 Release .zip under dist\ (for GitHub Releases; contains no config/ secrets)
powershell -ExecutionPolicy Bypass -File .\scripts\publish-release.ps1 -Version 1.0.0
```

</details>
