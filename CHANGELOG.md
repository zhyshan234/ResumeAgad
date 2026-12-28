# Changelog

What changed in each version of ResumeAgad, newest first. Version numbers follow [Semantic Versioning](https://semver.org).

## 0.4.0 - 2026-12-28

The first version where people can keep a resume for each job. All of them use the same saved information, and changing one does not change the others.

### Added

- **My resumes**, a screen that lists every resume with its name, a picture of its first page and when it was last changed.
- **New resume**, which asks which job the resume is for and uses the answer as its name. It can start with everything showing or as a copy of another resume.
- Renaming a resume in the editor.
- Copying a resume, with its choices, order, wording and look. The copy starts without the original's job posting.
- Deleting a resume, with a button to undo it. **My information** stays the same, and the last resume cannot be deleted.
- **Job posting**, a place beside the editor to paste the posting and read it while choosing what to show. Each resume keeps its own. The posting is not in the PDF and is not sent anywhere.

### Changed

- The **My resume** screen is now called **Editor**. It shows the name of the open resume.
- The app opens the resume that was used last. Undo and redo open the resume they change.
- **Save as PDF** suggests a file name with the person's name and the resume's name.
- Information from 0.3 opens in 0.4 with its resume unchanged. After 0.4 saves a change, 0.3 cannot open it. Version 0.3 also cannot restore backups made with 0.4.

### Fixed

- Ctrl+Z with nothing to undo no longer switches screens.

### Known limits

- The app has one built-in template. Matching an uploaded resume template or example is planned.
- The saved information and backups are not encrypted. Anyone who can open the files can read them.
- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.

## 0.3.0 - 2026-12-28

The first version where people can tailor their resume to a job. What they change in the resume does not change their saved information.

### Added

- **My resume**, a screen for choosing which links, sections, entries and points the resume shows. What is hidden stays in **My information**.
- Hiding the headline, location, phone or email.
- Moving sections, entries and points up or down, with the mouse or the keyboard.
- Rewording the headline, section titles, summary, points and skills. Reworded text is marked, and one click brings back the saved wording.
- **Look**, to change the font, text size, line spacing, margins and heading color. One button brings back the original look.

### Changed

- **Save as PDF** is now on **My resume** only, so the PDF always matches the preview beside it.
- Undo and redo go to the screen where the change was made.
- Information from 0.2 opens in 0.3. After 0.3 saves a change to it, 0.2 cannot open it. Version 0.2 also cannot restore backups made with 0.3.

### Known limits

- You can tailor only one resume. Keeping several is planned for 0.4.
- The saved information and backups are not encrypted. Anyone who can open the files can read them.
- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.

## 0.2.0 - 2026-12-27

The first version that people can use with their own information. It makes one resume, which shows everything in the sections that are on.

### Added

- **My information**, with forms for personal details, summary, education, jobs, projects, skills and certificates. The preview updates while you type.
- **Choose sections**, to turn sections on or off and add your own. A section that is off keeps its information.
- Automatic saving on your PC. If the saved file is damaged, the app offers the newest copy that still opens.
- Undo and redo, with buttons or Ctrl+Z and Ctrl+Y, until you close the app.
- A welcome screen, where you can start with your own information, look at an example or restore a backup.
- **Backup**, to save your information as a file and restore it on the same PC or another one.

### Changed

- The app has a new teal and gold look. The resume page keeps its own plain look.
- Only one ResumeAgad window can be open at a time, so two windows cannot save over each other's changes.

### Known limits

- You cannot choose what each resume shows yet, or keep more than one resume.
- The saved information and backups are not encrypted. Anyone who can open the files can read them.
- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.

## 0.1.0 - 2026-12-27

The first version that works from start to finish. It shows a made-up person's resume. You cannot add your own information yet.

### Added

- A preview of the resume on A4 pages. Longer resumes continue on a new page.
- **Save as PDF**, which makes a PDF that matches the preview. Its text can be selected and copied.
- A setup file for 64-bit Windows that includes .NET and needs no administrator password.

### Known limits

- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.
