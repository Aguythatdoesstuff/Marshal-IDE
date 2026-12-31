# Changelog

All notable changes to the Marshal IDE and DSL will be documented in this file.

## [v1.5.2] – 2026-12-30 - Stability and Bug Fixes
### Bug Fixes & Stability
- **Closing Brace Injection & Emission Fixes (`BaseValidator.ValidateFile`, `BaseCompiler.WriteAllowedWithConversions`)**:
  - Remove synthetic closing brace (`}`) line injection from `BaseValidator.ValidateFile` preprocessing so closing brace emission is owned by the compiler rather than colliding with validator preprocessing.
  - Handle explicit `}` lines once in `BaseCompiler.WriteAllowedWithConversions` (`ProcessRange`) and keep `openBlocks.Peek() >= depth` auto-closing before writing sibling lines at the same depth so blocks close before subsequent sibling statements (`reset_on_civilwar = no`) without duplicating closing braces.
  - Add warning logs (`COMPILER-WARNING`) for unmatched or unexpected closing brace states and unclosed blocks when exiting a range.
 - Fixes [Aguythatdoesstuff/Marshal-IDE#14](https://github.com/Aguythatdoesstuff/Marshal-IDE/issues/14): Diagnostic action popover becomes inaccessible near the bottom of the console.
 - Fixes [Aguythatdoesstuff/Marshal-IDE#15](https://github.com/Aguythatdoesstuff/Marshal-IDE/issues/15): Incorrectly indented `else` statements are accepted by DSL validation.
 - Fixes [Aguythatdoesstuff/Marshal-IDE#16](https://github.com/Aguythatdoesstuff/Marshal-IDE/issues/16): Improve GitHub issue templates to support IDE-only bugs and feature requests.

## [v1.5.1] – 2026-11-24 - Stability and Bug Fixes
### Code Cleanup & Architecture
    - **Main Process De-bloating (`main.js`)**: 
        - Refactor and modularize IPC handler registration away from `main.js` into dedicated domain modules to reduce file bloat and improve maintainability.
### Major Bug Fix
    - **Watcher and Compiler Close Orchestration**: 
        - Fix a bug that causes archiving of the current session to fail and the compiler to not close at all(causing ghost processes) when in a workspace and closing the entire app. This issue was due to the watcher and compiler not properly disconnecting and closing. Refractoring the way the watcher and compiler disconnect/close to ensure a clean shutdown sequence.
### Added
    - Added middle-click to close tabs in the editor tab bar
        
### Bug Fixes & Stability
- **Session Archive `EBUSY` Recovery & Locking Process Cleanup (`src/logger.cjs`)**:
  - Resolve `EBUSY` resource lock failures during session archiving and cleanup caused by lingering processes (such as compiler/watcher processes holding log files open on exit) from crashing session archiving.
  - Detect locking processes and their names on Windows via Restart Manager (`Rstrtmgr.dll` through `koffi`), perform a two-pass retry with escalating termination signals (`SIGTERM`, `SIGINT`, `SIGKILL`) when needed, and log recovery steps via `originalConsole` after logger shutdown.
- **Destroyed Window Log Broadcast Guard (`src/logger.cjs`)**:
  - Guard `mainWindow` and `webContents` with `isDestroyed()` checks during log broadcasting to prevent `TypeError: Object has been destroyed` on app shutdown.

## [1.5.0] - 2026-11-03 - DX Update
### Added
    - **Asset Suite**: 
        - Built-in `.dds` image previewer.
        - Improved Integrated JPEG/PNG(and more) to `.dds` image importer.
### Changed
    - **What's New Modal**: Dynamic loading implemented for changelogs, pulling directly from Roadmap.md instead of requiring manual Vue file edits.
### Fixed
    - **Metadata-Driven Cleanup**: 
        - Replaced fragile path/extension heuristics with transpiler-generated output manifests, fixing missed file purges and ensuring reliable deletion and renaming cleanup for dynamically named outputs (like history files).
    - **Compiler**: Fixed a fatal crash ("Stack empty" error) that occurred when compiling malformed or edge-case structures in `.scriptedgui` files by adding proper stack-safety guards in block range processing.

## [1.4.0] - 2026-10-22 - Compiler Update
### Added
    - **Unit Support**: Dedicated DSL for Unit modding.(https://hoi4.paradoxwikis.com/Unit_modding)
    - **Equipment Support**: Dedicated DSL for Equipment modding.(https://hoi4.paradoxwikis.com/Equipment_modding)
    - **Oob Support**: Dedicated DSL for OOB(Order of battle) modding.(https://hoi4.paradoxwikis.com/Division_modding)
    - **Country Support**: Dedicated DSL for country modding.(https://hoi4.paradoxwikis.com/Country_creation)
    - **Syntax Highlighting**:
        - Add syntax highlighting for History DSL (Country support).
        - Add syntax highlighting for Equipment DSL.
        - Add syntax highlighting for OOB (Order of Battle) DSL.
        - Add syntax highlighting for Unit DSL.
    - **Documentation**:
        - Add Getting Start documentation for Country, Unit, Equipment, and OOB modding DSLs.
### Changed
    - **What's New Modal**: Manually update the hardcoded release notes content for the current version.
### Fixed
- **Event compiler:** Resolved an off-by-one state leak bug where event options were shifting into subsequent events or duplicating. Added explicit state flushing on event boundaries to ensure open option blocks are committed to their parent event before transitioning to new events or namespaces.
- **Validator:** prevented incorrect depth errors after single-line pass through syntax for the DSL syntax in some specific cases.
- **Logger Archiving:** Fixed log archiving logic to recursively include all subfolders and nested directory structures within session folders instead of only capturing root-level log files.

## [1.3.0] - 2026-09-12 - UX Update

### Added
- **In-Line "Jump to Error" Navigation:** Error listings in the bottom console are now fully interactive. Clicking a validation error or warning line instantly targets the specific file tab, opens it, and - drops the editor cursor directly onto the offending line for immediate fixing.

- **Persistent Tab States Across Sessions:** The IDE now caches open tab layouts per project. Switching workspaces or reopening a mod instantly restores the exact files that were open, in their precise tab order AND what folders were opened last session in the filetree.

- **Console warning tab:** Add a warning tab inside the console that will show all warnings the compiler has(less important things that dont have to be fixed but are recommended to be fixed)

- **Drag-and-Drop Sidebar Image Importing:** Expanded the asset workflow by allowing users to drag .dds files directly from the OS file manager and drop them anywhere onto the left-hand PROJECT FILES sidebar. The IDE automatically routes them into the project's background GFX directory and refreshes the tree instantly.

- **compiler focus tree:** Added the blocks "available, visible and allowed" to focuses

### Changed

- **Tailwind CSS Architecture Migration:** Replace the legacy Sass preprocessor setup with Tailwind CSS. Leverage utility-first classes to drastically accelerate frontend layout changes, while utilizing Tailwind's compiler to purge unused styles and generate a highly optimized, lightweight production CSS bundle.

- **Audit docs:** Audit all docs of Marshal IDE to ensure everything is up to date and as clear and accurate as can be.

### Fixed

- **Monaco Editor Stability Optimization:** Refactored the tab switching and restoration orchestration to eliminate race conditions that previously triggered "Canceled" promise rejections during rapid file navigation or bulk tab loading.

- **file rename:** Fixed the ide renaming fail AND making the file be moved to the root of the input path instead of staying where it is originally at and being renamed.

- **Importer:** Fixed importer not importing and outputing prevents blocks, require blocks and follow position of blocks for focus trees.

- **fixed focus tree validator:** fixed the focus tree validator from expecting the next line to be +1 afther the syntax "follow position of" wich could lead sometimes to incorrect expectations on the next line.

- **fixed update available modal:** fixed update available modal incorrectly showing whats new modal instead of update available modal (whats new modal only includes whats new on the current installed latest version)

## [1.2.2] - 2026-07-14
### Fixed
- **Compiler wide:** - Fixed the compiler not overriding the files in the output after first compilation and instead constantly appending lines (caused duplicate code).
  - Standardized Unicode whitespace normalization (`\u00A0`, `\u202F`, etc.) to prevent hidden non-breaking spaces from breaking indentation checks and triggering false "Unknown root-level script header" errors.
  - Fixed an indentation depth calculation bug by explicitly expanding literal tabs (`\t`) into 4 standard spaces at the start of line sanitization, preventing lines from incorrectly reading as depth 0 and breaking the block stack state machine.
- **ID Encoding & Case Validation:** Adjust compiler validation to allow alphanumeric characters, underscores, and periods (`.`) in focus/object IDs (e.g., `GER_cdu_2.0`). By default, permit full capitalization across all IDs. For IDs utilizing non-ASCII special characters/umlauts (e.g., `GER_grünes_zeitalte`), allow compilation but emit a warning regarding UTF-8 parsing and trigger risks.
- **Focus Compiler:** Fixed the focus compiler outputting the prevents and requires blocks as id = some_focus_id instead of focus = some_focus_id
- **compiler:** Fixed compilers calculated final cost to be correct (final cost = -0.02)
- **Importer:** Fixed importer outputting ID's incorrectly for national focuses and scripted gui GUI elements
  - Fixed decision importing logic to correctly preserve and output cost priority values instead of saving raw unparsed line remnants.
  - Fixed national focus importing to dynamically track the country scope context and append the necessary `for [country id]` scoping identifiers.
  - Fixed importer not outputting x and y coordinates for all focuses.
- **Decision Icons & Pictures Support:** Updated compiler and importer logic to correctly handle the two distinct asset types within decisions:
  - **Icon:** The small graphic displayed to the left of the category or decision name. The engine handles this dynamically, so it does *not* strictly require the `GFX_` prefix.
  - **Picture:** The larger graphic displayed to the left of a category's description. The engine is strict here, meaning it *requires* the `GFX_` prefix to resolve properly.
### Added
- **New Idea Category Support:** Added compiler and importer support for the `hidden_ideas` / `hidden_idea` idea type to allow properly defining and parsing hidden national ideas.(idea types are now dynamic and you are able to make custom idea types no problem and no validation except the basics)

## [1.2.1] - 2026-06-15

### Added
- **Update Management**: Added available update modal.

### Fixed
- **Focus Localization**: Fixed spelling mistake in error message if the time unit in a focus are incorrect.
- **Focus Tree Parser**: Fixed the focus tree parser parsing the position coordinates incorrectly.


## [1.2.0] - 2026-06-13

### Added
- **Console**: Added Error tab in the console showing all validation errors caught by compiler helping you find syntax errors and such as much as it can
- **Compiler Syntax Validation**: Integrated deep syntactic error-checking directly into the compilation pass to catch malformed expressions, structural depth issues, and layout anomalies out of the gate.

### Fixed
- **Monaco Rendering Lifecycle**: Fixed an unhandled rendering exception (`Cannot read properties of undefined (reading 'domNode')`) caused by a race condition where global text editor references (`window.editorInstance`) persisted as stale, disposed instances across workspace switches, leading subsequent views to bypass proper initialization and render layers onto a dead layout container.
- **Window Event Memory Leaks**: Fixed a memory leak where inline arrow functions for the `resize` window event listener could not be correctly targeted by `removeEventListener`, causing layout cycles to execute operations on dead elements after a component unmount.
- **Logger Timing Accuracy**: Fixed an issue where buffered startup logs and cross-environment streams lost timing fidelity; the logger now accurately preserves micro-delta clocks (+0.00ms) and absolute chronological timestamps regardless of initialization wait sequences.
- **Navigation Wrapper Lifecycle**: Fixed a bug where clicking "Exit Workspace" forced an full window refresh that reset the app's internal boot initialization state, erroneously dropping users back onto the EULA acceptance screen instead of the workspace selection menu.
- **Syntax highlights**: Fixed multi line comments not being highlighted.
- **Console Layout:** Fixed the processing console panel expanding infinitely.(inside the importing page)

### Changed
- **Compiler Stack Refactor**: Completely refactored the pipeline from Node.js into a high-performance C# backend, maximizing compilation velocity, dropping resource overhead, and establishing a strictly modular architecture that is easier to maintain and expand.
- **Unified Logger Interceptor**: Moved the console interception engine directly into the core logger module, ensuring all standard Node environment outputs are automatically captured across the entire backend lifecycle without manual code setup in the main process thread.


## [1.1.0] - 2026-05-26

### Added
- **Tabbed Interface**: Added full support for multi-file workflows, allowing you to open, view, and switch between multiple scripts simultaneously.
- **Smart File Creation Wizard**: Rewrote the "New File" workflow. Instead of forcing automatic extensions, the IDE now features an extension dropdown menu. 
    - **Context-Aware Defaults**: Selecting a target folder automatically auto-selects the recommended compiler extension, safeguarding your build from syntax errors and preventing uncompilable "gibberish" output.
- **Isolated Language Architecture**: Successfully extracted over 300 lines of massive Regex-based syntax highlighters and configuration maps out of the main view tier into `../ide/components/hoi4/config.js`, laying the architectural groundwork to easily support future Paradox game engines down the line.
- **Visual File Browser**: Color-coded file icons (e.g., Green for Focuses, Red for Events) for better spatial recognition.
- **Version-Linked Update Modals**: Implement a "What's New" modal that automatically triggers upon the first launch of a new version to highlight key changes.
- Added a importer tool to be able to easily import vanilla Hoi4 mods into a Marshal IDE workspace.

### Changed
- **Intelligent Sync Engine**: Optimized the workspace sync engine to more smartly detect which files were modified since the last session. This delivers a substantial reduction in workspace startup times, particularly beneficial for large mods and lower-end hardware.
- **Frontend Architecture Overhaul**: Fully refactored the frontend stack to use **Vue.js** and **sass**, paired with a comprehensive CSS audit and cleanup for drastically improved long-term codebase maintenance.
- **Optimized Monaco Core**: Improved and streamlined the Monaco Editor initialization process for better overall editor stability.
- **UX & Fluidity Enhancements**: Fine-tuned application responsiveness across the board to ensure animations, transitions, and interactions feel faster and more fluent.
- **Console Performance & Controls**: 
    - **Lag-Free Resizing**: Upgraded the console divider tracker; dragging the console height now matches your mouse movement instantly without stuttering.
    - **Clearer Visibility Toggles**: Added highly visible buttons to hide and unhide the console panel, while preserving the intuitive "drag to bottom to minimize" gesture.
- **Prominent Asset Importing**: Redesigned the "Import Img" placement and button to make core workspace importing actions instantly recognizable.

---

## [1.0.0] - 2026-03-27
### Added
- **Marshal IDE Core**: First stable release featuring a built-in Wiki, workspace selection, A andvanced proprietary logger with auto cleanup and archiving to keep the system, and optimized startup speeds.
- **Automated Output Synchronization (Deletion Handler)**: 
    - **Live Cleanup**: Deleting a file or code block within the IDE automatically removes the corresponding generated files in your mod output, preventing "ghost" files from bloating your build.
    - **Git-Friendly State Management**: The IDE tracks file states internally, ensuring that automated deletions are handled predictably for version control systems like Git.
- **Unified DSL**: Support for creating:
    - Decisions and Events
    - National Focuses
    - National Spirits and Ideas
    - Scripts (Game Rules, On Actions, Scripted Effects, and Triggers)
    - **Advanced Scripted GUI**: A high-level syntax for UI creation including `draggable window` blocks.
    - **Simplified Progress Bars**: Simplified `horizontal bar` instead of around 4 files with different syntax just do it in 1 clean one!.
- **Instant GFX Importer**: One-click `.dds` integration. The IDE automatically generates `spriteTypes` and handles pathing logic—just inside youre code just type in `GFX_` image name and go!.
- **Integrated Console**: Real-time logs from the compiler and IDE runtime. 
- **UI Refresh**: Implemented a "Clean UI" philosophy to maximize screen real estate for code.
