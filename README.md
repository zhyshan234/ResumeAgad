# ResumeAgad

[![Checks](https://github.com/zhyshan234/ResumeAgad/actions/workflows/checks.yml/badge.svg)](https://github.com/zhyshan234/ResumeAgad/actions/workflows/checks.yml)

ResumeAgad is a Windows app that helps job hunters make a resume for each job they apply for. They save their information once, choose and arrange what each resume shows, and save it as a PDF.

![The Match an example screen, with the sections found in an example on the left and a made-up person's resume in that design, with a colored side column, on the right](docs/images/app.png)

> **Status:** early development. Version 0.6 lets you choose a PDF or Word resume you like, and make your own resume that follows its headings, order, colors and columns. See [what 1.0 will include](docs/product-brief.md) and [what has changed](CHANGELOG.md).

## Install it

You need 64-bit Windows 11. Windows 10 may work, but .NET 10 does not support its Home and Pro editions. You do not need .NET, Visual Studio or an administrator password.

1. Open the [latest release](https://github.com/zhyshan234/ResumeAgad/releases/latest) and, under **Assets**, download the file that ends in `-setup.exe`.
2. Open the file. It is not signed, so Windows may say it protected your PC. If you downloaded it from this page, choose **More info**, then **Run anyway**. PCs with Smart App Control turned on may block it. Do not turn that off to install the app.
3. Follow the steps, then open ResumeAgad from the Start menu.

To update it, close ResumeAgad, then install the newer version the same way. Your information is kept.

To remove it, open Windows **Settings**, then **Apps**, then **Installed apps**, and uninstall ResumeAgad. Your PDFs and backups are kept. So is your information, in case you install the app again. To delete that too, delete the `ResumeAgad` folder in `%LocalAppData%`.

The licenses of the fonts, the libraries and .NET are in the `licenses` folder where the app is installed.

## What it does now

- Keeps jobs, projects, education, skills and other sections in one place, and saves changes automatically.
- Keeps a separate resume for each job. You can name, copy and delete them, and change any of them again.
- Lets you choose what each resume shows, change the order and reword text, without changing your saved information.
- Matches an example. Choose a PDF or Word (.docx) resume you like, check what the app found, and make a resume that follows its headings, their order, its colors and its columns. It is close, but not an exact copy. Photos, icons and skill bars are not copied.
- Changes the font, text size, line spacing, margins, colors and paper size, and how the name, section titles and jobs are shown. A resume can have one column or two.
- Keeps a job posting beside the editor, so you can read it while you choose what to show.
- Shows the resume on A4 or Letter pages while you work, and saves it as a PDF that matches.
- Undoes and redoes changes until you close the app.
- Saves a backup file, and restores it on the same PC or another one.
- Works offline. Your information stays on your own computer, and examples are only read there.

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

This makes `installer\bin\ResumeAgad-0.6.0-setup.exe`. The version number comes from `Directory.Build.props`.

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
