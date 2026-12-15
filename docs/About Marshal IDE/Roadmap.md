# Future Updates & Roadmap

This document outlines the planned trajectory for Marshal IDE. Note: Features marked as "Researching" are experimental.

## [1.6.0] - Importer Expansion & Editor Memory Optimization

### Importer Support (v1.4.0 DSL Parity)
- **Unit Importer Support**: Import existing HOI4 Unit modding files into the dedicated Unit DSL.
- **Equipment Importer Support**: Import existing HOI4 Equipment modding files into the dedicated Equipment DSL.
- **OOB Importer Support**: Import existing HOI4 Order of Battle (OOB) files into the dedicated OOB DSL.
- **Country Importer Support**: Import existing HOI4 Country history/creation files into the dedicated Country DSL.
- **Importer Architecture & Stability**:
  - Refactor importer modules to maintain clean separation of concerns and prevent monolithic parser/mapper growth as DSL coverage expands.
  - Resolve edge-case parsing and conversion bugs uncovered during multi-DSL import testing.

### Editor Tabs & Memory Management
- **Image Tab LRU Cap**: Enforce a strict maximum of 5 concurrently loaded full-resolution image preview tabs using Least Recently Used (LRU) eviction to prevent JavaScript heap out-of-memory crashes.
- **Background Tab Idle Unload Timer**: Automatically unload background tabs after 10 minutes of inactivity to keep renderer memory usage bounded during long sessions.
- **Workspace Non-Breaking Cache Cleanup**:
  - Add a **Delete Non-Breaking Cache** action inside the per-workspace settings in the workspace selection menu.
  - Clear non-essential cached state (such as saved open tab history and generated image caches) while preserving critical workspace configuration files (`config.json`).

### UX & Loading States
- **Contextual Modal Loading Screens**: Add modal loading overlays across active workflows (such as warming up a workspace on open or recompiling the full project) so you do not have to guess whether it is safe to click something while watching terminal logs, blocking conflicting controls to prevent accidental crashes or broken state without taking over the entire screen.
- **Unified Loading Screen Styling**: Reuse the main IDE loading screen component with context-specific status text across workflows, and standardize the image importer loading screen to match the main IDE loading screen instead of using a separate importing-images modal.

## [1.7.0] - Self-Diagnostics & Application Stability

### Self-Diagnosis System
- **User-Facing Self-Diagnosis**: Add a dedicated **Self Diagnose** feature to the application settings, allowing users to run automated checks when encountering issues with Marshal IDE.
- **Application Integrity Checks**:
  - Verify that required application resources and configuration files are present and accessible.
  - Check that bundled subprocess binaries exist, have the correct permissions, and can be launched successfully.
  - Validate subprocess communication, startup behaviour, exit codes, and basic functionality.
  - Check IPC communication and essential workspace operations.
  - Test critical image processing functionality and other core application workflows.
- **Automated Functional Checks**: Run isolated tests using temporary workspaces and test fixtures to verify that important application features work as expected, without modifying or interfering with the user's actual projects.
- **Diagnostic Reports**: Generate a readable report summarizing passed checks, detected problems, and potentially useful information for troubleshooting. Allow users to export the report and relevant logs when requesting support.

### Testing Infrastructure & Stability
- **Vitest Integration**: Introduce Vitest as the primary testing framework for automated application testing and integration checks.
- **IPC-Based Integration Testing**: Test application workflows through existing IPC interfaces, exercising the same underlying application logic used during normal operation without exposing or exporting main-process internals solely for testing.
- **Real Subprocess Testing**: Execute the actual bundled subprocesses and binaries during integration tests to catch missing files, broken permissions, startup failures, communication problems, and unexpected exit codes.
- **Development & Production Parity**: Keep automated tests and user-facing diagnostics as close as possible to the real application environment, avoiding separate mock implementations or test-only application behaviour where practical.
- **Cross-Platform Validation**: Run relevant tests on both Windows and Linux to identify platform-specific issues before release.
- **Shared Diagnostic Checks**: Reuse suitable diagnostic checks between automated testing and the Self-Diagnosis feature, allowing improvements to the testing infrastructure to directly benefit users troubleshooting their installations.

---
## 🔭 Long-term Research & Development
- **Workflow Tools**:
    - Integrated Git GUI for version control.
    - Drag & Drop Code Editor (visual node-based or block-based script editing).

- **Visual Workspace Personalization:** Add a dedicated Themes & Appearance tab in Global Application Settings. Users can now customize the IDE environment with selectable accent colors and define custom token colors for syntax highlighting.

