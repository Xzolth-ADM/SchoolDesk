---
name: SchoolDesk
description: A local school workspace with a Windows-native Liquid Glass-inspired shell and block-oriented document studio.
colors:
  primary: "#007AFF"
  primary-dark: "#0A84FF"
  primary-hover: "#006EE6"
  neutral-bg: "#1C1C1E"
  surface: "#222225"
  subtle-surface: "#2C2C30"
  elevated-surface: "#38383D"
  glass-surface-dark: "#D2222225"
  glass-surface-light: "#E0FDFDFF"
  glass-rim-dark: "#55FFFFFF"
  glass-rim-light: "#A0FFFFFF"
  text: "#F5F5F7"
  muted: "#B3B3B8"
  border: "#3A3A3C"
  light-neutral-bg: "#F2F2F7"
  light-surface: "#FDFDFF"
  light-text: "#1C1C1E"
  light-muted: "#636366"
  light-border: "#C6C6C8"
typography:
  display:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "32px"
    fontWeight: 600
  title:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "17px"
    fontWeight: 600
  body:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "13px"
    fontWeight: 400
rounded:
  row: "8px"
  control: "9px"
  panel: "16px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "16px"
  lg: "24px"
  xl: "32px"
components:
  button-primary:
    backgroundColor: "{colors.primary}"
    textColor: "#101114"
    rounded: "{rounded.control}"
    padding: "12px 7px"
    height: "36px"
  button-secondary:
    backgroundColor: "{colors.subtle-surface}"
    textColor: "{colors.text}"
    rounded: "{rounded.control}"
    padding: "12px 7px"
    height: "36px"
  input-text:
    backgroundColor: "{colors.subtle-surface}"
    textColor: "{colors.text}"
    rounded: "{rounded.control}"
    padding: "12px 9px"
    height: "40px"
  navigation-item:
    backgroundColor: "transparent"
    textColor: "{colors.muted}"
    rounded: "{rounded.row}"
    padding: "10px 8px"
    height: "38px"
  content-card:
    backgroundColor: "{colors.surface}"
    rounded: "{rounded.panel}"
---

# Design System: SchoolDesk

## Overview

**Creative North Star: The Liquid Glass Study Workspace.** SchoolDesk pairs the desktop SwiftUI grammar the user recognizes—split-view navigation, inset selection, compact toolbars, system-blue actions, grouped content, rounded controls, contextual menus, and switches—with layered translucent surfaces and Windows' native DWM backdrop. WPF, Segoe UI Variable, and original vector symbols keep the implementation local and native; this is not the SwiftUI runtime, SF Symbols, Apple's font, or a pixel-identical copy.

The interface is an operate-first workspace, not a showcase for blur. The native backdrop sits behind navigation and floating controls; the document remains a high-contrast white writing sheet. The editor combines a searchable subject library with Home, Insert, Layout, and Review ribbon tabs for writing, page setup, navigation, and search/replace while saving to the readable SchoolDesk Markup format. Dark/light appearance and local accent preferences remain available.

**Key Characteristics:**
- Desktop split view with a persistent, collapsible, icon-and-label sidebar.
- Quiet system grays, accessible blue selection/actions, translucent surfaces, and a restrained specular rim.
- Consistent SwiftUI-like buttons, menus, text fields, pickers, toggles, and selected rows.
- A searchable document library, continuous writing workspace, block insertion, and familiar Word formatting.
- Existing local data and workflow behavior remain the source of all screen content.

## Colors

The palette mirrors adaptive system colors: cool neutral grays carry structure, while system blue is reserved for selection, focus, and primary actions.

### Primary
- **System Blue Light** (#007AFF): Active navigation, focus, primary controls, and actionable emphasis in light appearance.
- **System Blue Dark** (#0A84FF): The corresponding dark-appearance accent.

### Neutral
- **System Background Dark** (#1C1C1E): Main application background.
- **Grouped Surface Dark** (#222225): Working panels and content groups.
- **Secondary Surface Dark** (#2C2C30): Inputs, secondary controls, and nested surfaces.
- **System Text Dark** (#F5F5F7): Primary text.
- **System Gray Dark** (#B3B3B8): Supporting text; preserve at least 4.5:1 contrast.
- **System Background Light** (#F2F2F7): Main light appearance background.
- **Grouped Surface Light** (#FDFDFF): Main content panels.
- **System Text Light** (#1C1C1E): Primary light text.
- **System Gray Light** (#636366): Supporting light text.
- **System Separator Dark / Light** (#3A3A3C / #C6C6C8): Fine control and group dividers.

### Named Rules
**The Material Has a Job Rule.** The DWM backdrop and translucent surfaces clarify navigation and floating controls; readable content stays stable and legible.

## Typography

**Display Font:** Segoe UI Variable (with Segoe UI fallback)

**Body Font:** Segoe UI Variable (with Segoe UI fallback)

**Label Font:** Segoe UI Variable

**Character:** Compact, native Windows system typography approximates SwiftUI's hierarchy without importing Apple's unavailable San Francisco font. Weight and size, not decorative casing, establish hierarchy.

### Hierarchy
- **Display** (600, 32px): Primary dashboard state.
- **Title** (600, 17–24px): Screen and section headings.
- **Body** (400, 13–15px): Reading and data-entry content.
- **Label** (400–600, 11–13px): Navigation, timestamps, and supporting controls.

## Layout

The shell uses a desktop split view: a 264px navigation column and a flexible detail area, with the column collapsing to 82px without changing the current page. Sidebar routes pair an original vector symbol with a concise French label; selection is an inset, rounded blue-tinted row. The main view presents real local data in grouped panels with a compact top toolbar. Editors and document workflows keep their existing task-specific structure.

Use an 8px base rhythm, 14–16px panel insets, and clear separation between independent tasks. At narrow window widths, preserve the detail area's ability to scroll rather than compressing controls into unreadable columns.

## Elevation & Depth

Tonal layering does most of the work. On supported Windows 11 builds, the DWM transient-window backdrop shows through the root and glass surfaces; when unavailable, the palette switches to opaque high-contrast colors. Glass panels use a restrained 26px blur-radius, 6px offset shadow with a bright inner rim. Use the material on navigation, toolbars, and grouped surfaces, never as a substitute for readable document content.

## Shapes

Rows and controls use 8–9px corners, grouped work surfaces use 16px corners, and icon-only actions use a circular hit target. Borders are thin and neutral. Avoid turning every control into a capsule or every section into a nested card.

## Components

### Buttons
- **Shape:** Rounded rectangle (9px); icon-only actions use a 36px circular target.
- **Primary:** System blue fill with a contrast-selected foreground, 12×7px padding, and 36px minimum height.
- **Secondary:** Neutral grouped fill with a quiet separator.
- **Hover / Focus:** Surface lift on pointer hover; visible blue keyboard focus; pressed and disabled states remain distinct.

### Navigation
- **Shape:** 38px row with 8px corners inside the split-view sidebar.
- **Selected:** Blue-tinted surface and blue icon/label; selection persists while the sidebar is collapsed.
- **Collapsed:** Centered original SVG symbols with accessible tooltips and labels exposed to assistive technology.

### Fields, Pickers, and Menus
- **Fields:** 40px minimum height, 9px corners, system surface, and a visible focus edge.
- **Pickers:** Rounded trigger and compact elevated popup using the adaptive palette.
- **Menus:** Quiet neutral popup, rounded item hover, legible disabled state, and keyboard navigation.
- **Toggles:** Preference booleans use a switch-shaped control; task completion remains a check control.

### Content Groups
- **Shape:** 16px corners, thin separator, and balanced inset.
- **Behavior:** Use real schedule, grade, task, and document data; keep empty and failure states explicit.
- **Document canvas:** Remains a white, readable paper surface with dark text in either app appearance.
- **Document studio:** A searchable subject library sits beside a centered writing sheet; the title is editable in place, formatting, insertion, page setup, and review commands are grouped in ribbon tabs, and the Insert tab exposes images, tables, equations, links, and shapes.

## Do's and Don'ts

- Do use original vector symbols, concise labels, and predictable selection.
- Do preserve Windows keyboard behavior, accessibility names, window controls, and local-only data.
- Do keep user customization, native document editing behavior, and autosave off the typing path.
- Do not claim pixel-identical SwiftUI rendering or use Apple's unavailable framework, font, or symbol assets.
- Do not use glass to obscure working content or add gradients as a substitute for the native backdrop.
- Do not invent timetable entries, marks, document contents, or capabilities.
