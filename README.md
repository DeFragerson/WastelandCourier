# Wasteland Courier · The Hush Basin · v0.9

Choose the download for your computer. Both builds include the game and its runtime. You can play offline without installing Unity.

| Platform | Game | Checksum |
| --- | --- | --- |
| Windows 64-bit | **[Download ZIP · 44.1 MiB](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Windows-x86_64.zip)** | [SHA-256](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Windows-x86_64.zip.sha256) |
| Linux x86-64 | **[Download TAR.XZ · 30.9 MiB](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Linux-x86_64.tar.xz)** | [SHA-256](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Linux-x86_64.tar.xz.sha256) |

## Windows

Right-click the ZIP, choose **Extract All**, then open the extracted folder and double-click **WastelandCourier.exe**. Keep the other files and folders beside the executable.

<details>
<summary>Check the Windows download (optional)</summary>

Save the checksum alongside the ZIP. Open PowerShell in that folder and run this before extracting. A matching file returns `True`.

```powershell
$file = "WastelandCourier-HushBasin-Windows-x86_64.zip"
$expected = ((Get-Content "$file.sha256" -Raw) -split '\s+')[0]
(Get-FileHash $file -Algorithm SHA256).Hash -eq $expected
```

</details>

## Linux

Extract the archive and run **WastelandCourier.x86_64** from its folder. To verify the download first, save both Linux files in one directory and run these commands there.

```bash
sha256sum -c WastelandCourier-HushBasin-Linux-x86_64.tar.xz.sha256 &&
tar -xJf WastelandCourier-HushBasin-Linux-x86_64.tar.xz &&
cd WastelandCourier-HushBasin-Linux-x86_64 &&
./WastelandCourier.x86_64
```

## First delivery

Pick a service slot with the left and right arrows and choose **New Service**. Accept **The Pilot Light** at Switchyard, follow the amber arrow and press **T** or **Y** at the Cinder dispatch office.

[Field guide](https://github.com/DeFragerson/WastelandCourier/tree/main/Docs/Frontier) · [Controls](https://github.com/DeFragerson/WastelandCourier/blob/main/README.md)
