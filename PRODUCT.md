# Product

<!-- impeccable:product-schema 1 -->

## Platform

Windows 11 desktop app; WPF renders a Liquid Glass-inspired material and desktop SwiftUI interaction language.

## Users

Students who want to manage their school timetable, agenda, and documents on their Windows computer.

## Product Purpose

SchoolDesk brings a student's timetable, school tasks, quick notes, and editable study documents into one locally available application. Success means being able to see what is next and organize school work without needing an account or cloud service.

## Positioning

A native, offline-first school workspace that keeps its data on the student's own computer.

## Operating Context

Used on a Windows desktop or laptop during the school day and while doing homework. The application opens to a dashboard and provides integrated pages for the agenda, native SchoolDesk documents, file explorer, quick notes, and settings.

## Capabilities and Constraints

- The timetable supports A/B weeks and is configured locally per user.
- The agenda stores dated tasks and completion state.
- The gradebook stores locally entered marks with subject, score scale, coefficient, date, and an average normalized to 20.
- The app runs locally on Windows; on supported Windows 11 builds it uses the DWM transient-window backdrop behind layered, translucent surfaces, with an opaque fallback when the backdrop is unavailable. It does not run Apple's SwiftUI framework or bundle Apple-only UI assets.
- The interface follows desktop SwiftUI patterns: a persistent split-view sidebar, inset route selection, a compact toolbar, grouped surfaces, system-blue actions, rounded form controls, contextual menus, and switch-style preferences. Windows retains its native interaction and accessibility conventions.
- The document workspace combines a block-oriented writing canvas with familiar formatting, undo/redo, headings, lists, tables, images, equations, collapsible sections, spell-check, and autosave. New documents use the readable, versioned SchoolDesk Markup (`.sdesk`) format; legacy DOCX files can be imported without modifying their originals.
- New documents ask for a name, subject, and category on first save; the dashboard offers the latest saved course document for each subject.
- User data is stored locally. The application does not require an account, network connection, or cloud service.
- Windows startup is optional and user-configurable.

## Brand Commitments

The application is named SchoolDesk and uses French for its interface. Its user-approved visual direction is a close Windows rendering of desktop SwiftUI and Liquid Glass conventions: split-view navigation, system-blue selection and actions, translucent layered surfaces, specular edges, compact controls, and a native Windows backdrop. Symbols are original vectors, and Windows window-management behavior remains native. This is a visual and interaction translation, not Apple's framework or a pixel-identical SwiftUI runtime.

## Evidence on Hand

The repository contains the WPF application and its README. The bundled timetable template is empty so users can supply their own schedule.

## Product Principles

- Keep school information available locally.
- Make today's schedule and next task easy to understand.
- Keep core workflows in one application window.
- Do not invent timetable data for users.
