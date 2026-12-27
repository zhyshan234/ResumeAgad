# 1. Build the app with C# and WPF

- **Date:** 27 December 2026
- **Status:** accepted

## Context

ResumeAgad is a Windows desktop app built by one person who knows C#, Java and Kotlin. Its hardest parts are drawing a preview that matches the PDF exactly, and reading PDF and Word files. A browser-based mockup already shows how the app should behave.

## Decision

Use C# on .NET 10, with WPF for the screens. Keep the resume logic in a separate core project that does not depend on WPF.

## Why

- C# is already familiar, and WPF has a visual designer and many years of examples.
- A small trial drew the preview and the PDF with the same code, using SkiaSharp. It also read text from sample PDF and Word files.
- .NET apps can be packaged as MSIX, which the Microsoft Store signs for free.

## Options not chosen

| Option | Why not |
| --- | --- |
| C# with WinUI 3 | Visual Studio has no visual designer for it |
| Java with JavaFX | Its packager makes EXE and MSI installers, so the Store needs a paid certificate or extra repackaging |
| Kotlin with Compose | Same packaging problem as Java |
| Electron with React | Large app, and a language that is new to the developer |

## What follows from this

- The mockup's JavaScript must be rewritten in C#, with the mockup as the reference.
- The app runs only on Windows.
- WPF's default look needs styling.
- The screens could move to WinUI 3 later without changing the core.
