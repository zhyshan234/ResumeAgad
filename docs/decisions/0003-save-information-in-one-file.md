# 3. Save the user's information in one file

- **Date:** 27 December 2026
- **Status:** accepted

## Context

ResumeAgad must keep a person's information and resumes between sessions, without a server. The product brief says that work is never lost. The data is small, and the app always needs all of it.

## Decision

Save everything as one JSON file, `data.json`, in `%LocalAppData%\ResumeAgad`. Each save writes a complete new file, then puts it in place of the old one.

A `copies` folder beside it keeps the save before the current one, and the last save from each of 10 earlier days. The file has a version number, and an older app does not open a newer file.

## Why

- A save that fails or is interrupted leaves the last good file as it was.
- If the file is damaged, the app can offer the newest copy that still opens.
- .NET reads and writes JSON itself, so there is no library to add.
- The local app data folder is private to the Windows user, and Windows does not sync it to other PCs.

## Options not chosen

| Option | Why not |
| --- | --- |
| SQLite database | Adds a library, and searching or loading parts of the data is not needed |
| One file per resume | Resumes refer to the shared information, so a failed save could leave them out of step |
| Documents folder | Easier to change or delete by accident, and often synced to OneDrive |

## What follows from this

- A change to the saved shape must raise `SavedData.CurrentVersion` and convert older files.
- The file is not encrypted. Anyone who can use the person's Windows account can read it.
- Uninstalling the app leaves the file in place.
- The copies are on the same disk, so they do not help if the PC is lost. For that, the user can save a backup, which is the same kind of file, wherever they choose.
