# 2. Share a setup file before the Microsoft Store

- **Date:** 27 December 2026
- **Status:** accepted

## Context

People need to install ResumeAgad 0.1 without Visual Studio. The app is not in the Microsoft Store yet, and there is no paid certificate to sign it with.

## Decision

Make an unsigned setup file with [Inno Setup](https://jrsoftware.org/isinfo.php). It installs for the current user and includes .NET. Add an MSIX package when the app goes to the Store.

## Why

- It is free, and people install it by double-clicking. No administrator password is needed.
- `dotnet build installer` makes it. NuGet downloads Inno Setup, so there is nothing else to install.

## Options not chosen

| Option | Why not |
| --- | --- |
| MSIX with a self-made certificate | An administrator must trust the certificate on every PC before the app installs |
| Unsigned MSIX | Meant for testing. It needs Windows 11 and an administrator command |
| Paid certificate | [About $150 to $300 a year](https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options), and new files can still show a warning at first |
| Microsoft Store first | 0.1 would wait for registration and review |

## What follows from this

- Windows can warn that the publisher is unknown when someone opens a downloaded setup file.
- PCs with [Smart App Control](https://support.microsoft.com/windows/smart-app-control-faq-285ea03d-fa88-4d56-882e-6698afdb7003) turned on may block it.
- People install new versions by downloading a new setup file.
- `Tools.InnoSetup`, the NuGet package used, is an unofficial copy of Inno Setup. Check it before updating its version.
- Never commit a signing certificate or its password.
