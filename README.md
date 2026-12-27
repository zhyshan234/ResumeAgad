# ResumeAgad

[![Checks](https://github.com/zhyshan234/ResumeAgad/actions/workflows/checks.yml/badge.svg)](https://github.com/zhyshan234/ResumeAgad/actions/workflows/checks.yml)

ResumeAgad is a Windows app that helps job hunters make a resume for each job they apply for. They save their information once, choose and arrange what each resume shows, and save it as a PDF.

> **Status:** early development. The app shows a sample resume and saves it as a PDF for now. See [what 1.0 will include](docs/product-brief.md).

## What it will do

- Keep jobs, projects, education and skills in one place.
- Show, hide, reorder and reword them for each resume, with a live page preview.
- Set up the editor to follow an uploaded resume template or example.
- Save each version as a PDF, and keep an editable copy.
- Work offline. Resumes stay on the user's own computer.

## Run it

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

This makes `installer\bin\ResumeAgad-0.1.0-setup.exe`, which installs the app on 64-bit Windows. The other PC does not need .NET or Visual Studio. The version number comes from `Directory.Build.props`.

- **Install:** open the setup file. It is not signed, so Windows may say it protected your PC. If you trust where the file came from, choose **More info**, then **Run anyway**. PCs with Smart App Control turned on may block it.
- **Uninstall:** open Windows **Settings**, then **Apps**, then **Installed apps**, and remove ResumeAgad.
- **Licenses:** the licenses of the fonts, SkiaSharp and .NET are in the `licenses` folder where the app is installed.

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
