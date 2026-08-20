# Installer

For the simplest proper installer, use **MSIX** through Visual Studio or the Microsoft MSIX Packaging Tool.

MSIX provides installation, Start Menu registration, clean uninstall, upgrades, and package identity.

For automatic updates, host newer signed MSIX packages and publish them through your chosen update/distribution channel. Do not silently replace binaries from an unsigned URL.

Desktop shortcuts are not guaranteed by MSIX on every Windows configuration. If a mandatory desktop shortcut is required, use an enterprise installer such as WiX/Bootstrapper with an explicit shortcut component.

The project intentionally avoids downloading or executing unsigned update programs.
