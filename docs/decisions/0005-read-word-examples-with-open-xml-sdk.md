# 5. Read Word examples with the Open XML SDK

- **Date:** 28 December 2026
- **Status:** accepted

## Context

The app will set up the editor to follow a resume that the user uploads. A Word file must give the same kind of result as a PDF, so that one step can work out the layout of both. A PDF has the position of every letter. A Word file only has text and styles, and Word works out the positions when it opens the file.

## Decision

Read .docx files with the [Open XML SDK](https://github.com/dotnet/Open-XML-SDK) 3.5.1. Work out about where each line goes from the page size, margins, styles, tables and text boxes. Then join the letters into rows with the same code as for a PDF.

## Why

- It is written in C# and does not need Word on the user's PC.
- Its MIT license allows use in a free or a paid app.
- It opens files saved in Word's Strict format the same way as normal ones.
- Matching needs to know which texts are side by side, how large they are and what is near them. It does not need exact positions.

## Options not chosen

| Option | Why not |
| --- | --- |
| Turning the file into a PDF first | Needs Word or LibreOffice on the user's PC, or a paid library |
| Reading the XML with only .NET | One library less, but more code of our own for file parts and formats |
| Aspose.Words, Syncfusion | Work out exact positions, but need a paid or a limited license |

## What follows from this

- Positions are close to what Word shows but not the same. Letter widths are estimated, because the fonts may not be on the PC. A line or a page can end a few words earlier or later than in Word.
- Footers, numbers of numbered lists, and text in pictures and charts are not read.
- Older .doc files cannot be read. The user gets a message that says to save the file as .docx.
- The SDK's NuGet packages have no license file. The project keeps a copy in `src/ResumeAgad.Core/Licenses`, which must be checked when the SDK is updated.
