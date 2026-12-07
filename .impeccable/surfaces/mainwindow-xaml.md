---
version: 1
slug: "mainwindow-xaml"
primary_target: "MainWindow.xaml"
related_targets: ["App.xaml","Views/AgendaWindow.xaml","Views/EditorWindow.xaml","Views/DocumentMetadataDialog.xaml","Views/DocumentExplorerWindow.xaml","Views/GradebookWindow.xaml","Views/QuickNotesWindow.xaml","Views/SettingsWindow.xaml"]
---

## Scope and mode

The application shell and its integrated school workflows. Operate: students should move between real schedule, task, grade, and document work with familiar desktop controls.

## Audience, job, and action

Students checking the school day, managing assignments and marks, and creating or locating course documents. Their first action is to scan today's state, then choose the relevant sidebar destination.

## Content and constraints

Use the existing local schedule, tasks, marks, subjects, documents, and settings. Preserve Windows keyboard, accessibility, window management, and offline behavior. The shell and pages are WPF; Apple's SwiftUI framework and licensed assets are unavailable.

## Direction and memorable moment

Translate desktop SwiftUI and Liquid Glass conventions into WPF: inset-selected split navigation, a DWM-backed translucent material, bright inner rims, compact controls, and native Windows behavior. The dashboard keeps real school data readable; the editor pairs a searchable subject library with a centered document canvas, Home, Insert, Layout, and Review ribbon tabs, block insertion, document navigation, and familiar Word actions.

## Unresolved decisions

The target is a high-fidelity SwiftUI visual/interaction translation, not a pixel-identical SwiftUI runtime. Do not copy Apple's proprietary symbol artwork or claim the framework is present.
