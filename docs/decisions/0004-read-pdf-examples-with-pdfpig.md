# 4. Read PDF examples with PdfPig

- **Date:** 28 December 2026
- **Status:** accepted

## Context

The app will set up the editor to follow a resume that the user uploads. For a PDF, it needs the text with its position, size, font, weight and color, and the lines under headings. The file must be read on the user's PC.

## Decision

Read PDFs with [PdfPig](https://github.com/UglyToad/PdfPig) 0.1.16. Take colors, lines and bullets from the drawing steps in the PDF, not from a picture of the page.

## Why

- It is written in C#, so there is nothing else to install or ship.
- Its Apache 2.0 license allows use in a free or a paid app.
- It gives each letter's position, font and color, and the shapes drawn on the page.
- The tests already used it to check the PDFs that the app makes.

## Options not chosen

| Option | Why not |
| --- | --- |
| PDFium | Can draw the page as the mockup did, but adds a separate Windows library and more work to read text styles |
| iText | Its AGPL license requires sharing the app's code under the same terms, or paying |
| PDF.js, as in the mockup | Needs a browser inside the app |

## What follows from this

- PdfPig is before version 1.0, so an update can change how it works. Run the tests before updating it.
- Its NuGet package has no license file. The project keeps a copy in `src/ResumeAgad.Core/Licenses`, which must be checked when PdfPig is updated.
- Scans have no text, so they cannot be read. The user gets a message that says so.
- Text and lines that are part of a picture are not found.
- A damaged file can take several seconds, so screens must read examples in the background.
