# ResumeAgad

[![Checks](https://github.com/zhyshan234/ResumeAgad/actions/workflows/checks.yml/badge.svg)](https://github.com/zhyshan234/ResumeAgad/actions/workflows/checks.yml)

ResumeAgad is a Windows app that helps job hunters make a resume for each job they apply for. They save their information once, choose and arrange what each resume shows, and save it as a PDF.

![The ResumeAgad window, with a preview of a made-up person's resume and a Save as PDF button](docs/images/app.png)

> **Status:** early development. Version 0.1 shows a sample resume and saves it as a PDF. You cannot add your own information yet. See [what 1.0 will include](docs/product-brief.md) and [what has changed](CHANGELOG.md).

## Install it

You need 64-bit Windows 11. Windows 10 may work, but .NET 10 does not support its Home and Pro editions. You do not need .NET, Visual Studio or an administrator password.

1. Open the [latest release](https://github.com/zhyshan234/ResumeAgad/releases/latest) and, under **Assets**, download the file that ends in `-setup.exe`.
2. Open the file. It is not signed, so Windows may say it protected your PC. If you downloaded it from this page, choose **More info**, then **Run anyway**. PCs with Smart App Control turned on may block it. Do not turn that off to install the app.
3. Follow the steps, then open ResumeAgad from the Start menu.

To remove it, open Windows **Settings**, then **Apps**, then **Installed apps**, and uninstall ResumeAgad. PDFs you saved are kept.

The licenses of the fonts, SkiaSharp and .NET are in the `licenses` folder where the app is installed.

## What it will do

- Keep jobs, projects, education and skills in one place.
- Show, hide, reorder and reword them for each resume, with a live page preview.
- Set up the editor to follow an uploaded resume template or example.
- Save each version as a PDF, and keep an editable copy.
- Work offline. Resumes stay on the user's own computer.

## Run it from the code

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Visual Studio 2026 with the **.NET desktop development** workload includes it.

```powershell
git clone https://github.com/zhyshan234/ResumeAgad.git
cd ResumeAgad
dotnet run --project src/ResumeAgad.App
```

To run the tests:

```powershell
dotnet test
```

In Visual Studio, open `ResumeAgad.slnx`.

## Make the setup file

```powershell
dotnet build installer
```

This makes `installer\bin\ResumeAgad-0.1.0-setup.exe`. The version number comes from `Directory.Build.props`.

The setup file includes the .NET version that came with your SDK, so update the SDK before making one to share.

## How the code is organized

| Folder | What it holds |
| --- | --- |
| `src/ResumeAgad.App` | WPF screens and the code that connects them to the core |
| `src/ResumeAgad.Core` | Resume rules, page drawing, layout matching and storage, with no screens |
| `tests/ResumeAgad.Tests` | Tests of the core |
| `installer` | The script that makes the setup file, using [Inno Setup](https://jrsoftware.org/isinfo.php) |
| `docs` | [Product brief](docs/product-brief.md) and [decision records](docs/decisions) |

## How changes are made

Each change starts as an issue and is made on its own branch. It reaches `main` through a pull request once the checks pass.

Use only made-up people in tests, screenshots and issues. Never add a real resume.
