# Changelog

What changed in each version of ResumeAgad, newest first. Version numbers follow [Semantic Versioning](https://semver.org).

## 1.0.0 - 2026-12-29

The first full version. It has everything the [product brief](docs/product-brief.md) planned for 1.0.

### Added

- **Match an example** explains how matching works and what it cannot do.

### Changed

- Information and backups from 0.6 work in 1.0, and the other way around. Version 0.5 and older cannot open information after 1.0 saves a change, or restore backups made with 1.0.

### Known limits

- Matching follows a design closely, but is not an exact copy. The app uses its own two fonts, and does not copy photos, icons or skill bars.
- Some software that employers use mixes up the text of two columns. One column is safer when a resume will be read by software.
- Only the first four pages of an example are read. Scans, photos, files with a password and older .doc files cannot be read.
- Common headings are recognized in English only. An example without at least two of them gets a message instead of a layout.
- The saved information and backups are not encrypted. Anyone who can open the files can read them.
- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.

## 0.6.0 - 2026-12-29

The first version where a matched resume follows the design of the example, with its colors and columns. Its content and order can still be changed in the editor.

### Added

- Two columns, with the side column on the left or right. The user picks which sections go in it, how wide it is and whether it has a color behind it.
- Designs for sections: titles on colored bands, titles on solid bars, or a box around each section.
- A colored banner behind the name, a larger name, contact details beside the name, and dates on the left.
- **Match an example** finds these designs, and uses the example's own colors. It makes a color darker or lighter where text would be hard to read.
- All of these can be changed under **Look** for any resume. The colors of an example can be used only in resumes made from it.

### Changed

- **Match an example** reads more kinds of resumes, and names saved sections that the example has no heading for.
- Choices under **Look** that would change nothing are hidden.
- Information from 0.5 opens in 0.6 with its resumes unchanged. After 0.6 saves a change, 0.5 cannot open it. Version 0.5 also cannot restore backups made with 0.6.

### Fixed

- A heading such as "Education & Certifications" now shows both saved sections. Before, the certifications were left out.
- A one-column example with dates on the left is no longer called two-column.

### Known limits

- Matching follows a design closely, but is not an exact copy. The app uses its own two fonts, and does not copy photos, icons or skill bars.
- Some software that employers use mixes up the text of two columns. One column is safer when a resume will be read by software.
- Only the first four pages of an example are read. Scans, photos, files with a password and older .doc files cannot be read.
- Common headings are recognized in English only. An example without at least two of them gets a message instead of a layout.
- The saved information and backups are not encrypted. Anyone who can open the files can read them.
- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.

## 0.5.0 - 2026-12-29

The first version where people can match a resume they like. The app reads its headings and look, and makes a resume that follows them with the user's own information.

### Added

- **Match an example**, a screen for choosing or dropping a PDF or Word (.docx) resume. It lists the sections and the look that the app found, beside a preview with the user's own information. The file is read on the PC, and is not sent or kept anywhere. Only its headings are copied.
- Correcting what was found. Headings can be renamed or left out, and the user picks which saved section fills each one.
- **Make resume**, which makes a new resume with the example's headings, their order and the closest look the app has. It can start with everything or as a copy of another resume. Sections that are missing are added to **My information**, and other resumes stay the same.
- A4 or Letter paper.
- More choices under **Look** for any resume: where the name and section titles go, whether they are in capitals, the line under section titles, and whether the job title or the employer comes first.

### Changed

- Information from 0.4 opens in 0.5 with its resumes unchanged. After 0.5 saves a change, 0.4 cannot open it. Version 0.4 also cannot restore backups made with 0.5.

### Known limits

- Matching is a guide, not an exact copy. The app chooses the closest of its own fonts, sizes and colors, and always makes one column.
- Only the first four pages of an example are read. Scans, photos, files with a password and older .doc files cannot be read.
- Common headings are recognized in English only. An example without at least two of them gets a message instead of a layout.
- The saved information and backups are not encrypted. Anyone who can open the files can read them.
- The setup file is not signed, so Windows may show a warning. PCs with Smart App Control turned on may block it.
- The app does not update itself. Install a new version by downloading its setup file.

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
