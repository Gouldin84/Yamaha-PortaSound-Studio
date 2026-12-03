# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [3.1.7] - 2026-12-03

### Fixed
- **Stop Button Actually Stops The Song**: Stop could occasionally fail to stop playback. Root causes: the transport only waited 100 ms for DryWetMidi to stop before calling `MoveToStart()`, which can race a still-running playback and let the song keep playing; and the PSS-680 full Note-Off panic sweep (~1,300 events) ran on every first Stop, blocking the single-writer transport actor for ~0.6 s. Stop now waits authoritatively (up to ~500 ms, retry once, then detaches and disposes a playback that still will not stop), and the PSS-680 sweep runs only on a repeat Stop — the first Stop arms it. A new lock-free `MidiPlayer.RequestStop()` also silences output immediately, without waiting for the actor queue.
- **Playback Timer Going Out Of Sync**: `CaptureStateSnapshot()` queried the DryWetMidi clock even when playback was stopped/paused and wrote the stale position back, so a late state snapshot after Stop could resurrect `IsPlaying=true` and an old position in the UI. Snapshots now only read the live clock while playing; when stopped/paused they report the last known position. `PlaybackCoordinator` also drops stale "still playing" snapshots whose stop generation predates the latest Stop, or that arrive while a user-requested stop stands. Added 5 regression tests (`StopButtonRegressionTests.cs`).
- **WebView2 ProcessFailed Auto-Recovery Restored**: CHANGELOG 2.8.3 claimed WebView2 renderer-crash auto-recovery, but no `ProcessFailed` subscription existed in `MainWindow.xaml.cs`. Re-added it: renderer/GPU/utility process failures are logged via `App.WriteCrashLog` and the WebUI reloads automatically. Browser accelerator keys (F5/Ctrl+R) and the default context menu are now disabled so they cannot interrupt live MIDI streaming.
- **PSS-680 Polyphony Guard Verified**: checked the 680 call sites — the guard correctly uses the 12-voice `Pss680Constants.PolyphonyMode99` limit, not the 22-voice PSS-790 default. No change needed.

### Added
- **CI Workflow**: new `.github/workflows/ci.yml` runs `dotnet test -c Release` on `windows-latest` for pushes and pull requests to `main` — previously tests only ran at release-tag time, so a broken change could merge silently.
- **Dependabot & SDK Pin**: added `.github/dependabot.yml` (NuGet + GitHub Actions, weekly) and `global.json` pinning the .NET 8 SDK.
- **Single Source Of Truth For Version**: new `Core/AppVersion.Current` reads the version from the assembly at runtime; the About modal and header now use it instead of hardcoded literals, and `scripts/release.ps1` now bumps the `index.html` cache-bust as well as the csproj and README badge.

### Fixed
- **Stale Version / Test Numbers**: README Tests badge 275 → 281 and build-section count 267 → 281 (276 existing + 5 new Stop regression tests); `SECURITY.md` supported version 2.6.x → 3.1.x; `wwwroot/index.html` cache-bust `?v=3.1.3` → `?v=3.1.7`; `generate_release_notes.ps1` default `v2.4.0` → `v3.1.7`.

## [3.1.6] - 2026-11-28

### Fixed
- **Working Channel Volume Faders**: Replaced deprecated Chromium vertical `<input type="range">` styling in `ChannelMixerRack` / `design-system.css` with pointer-captured vertical faders (`studioInterop.initMixerFaders`), scoped `SetChannelVolume` updates to `StateScope.Channels` to prevent UI snap-back during playback, preserved idle pre-load fader levels, and ensured `PrimeInitialVoicesForHardwareStart` transmits non-100% user fader levels on Play even for channels lacking Tick-0 `CC 7`.
- **Favourites Play Active Keyboard Version**: Deduplicated `⭐ Favourites` and `"favorites"` library playback resolution (`LibraryService.ResolvePreferredFavorites`) to prioritize `PSS-790 Midi` (when PSS-790 is active) or `PSS-680 Midi` (when PSS-680 is active) instead of duplicating and loading the `GM Midi` copy first.
- **Library Ordering & Collapsed General MIDI Default**: Moved `🎼 General MIDI` to the bottom of the library sidebar below `🎹 Yamaha PSS-790` / `⚡ Yamaha PSS-680` and set `cat:gm` collapsed by default (`AppStateStore.ExpandedFolders` and `ToggleCollapseAll`).

## [3.1.5] - 2026-11-27

### Fixed
- **Eliminated PSS-680 `99: Sine Wave` Over-Selection**: Re-mapped `GM 80` (`Lead 1 Square`) → `27: Transistor Organ`, `GM 81` (`Lead 2 Sawtooth`) → `98: Musical Saw`, `GM 99` (`FX 4 Atmosphere`) → `55: Glass Celesta`, `GM 103` (`FX 8 Sci-Fi`) → `98: Musical Saw`, `GM 119` (`Reverse Cymbal`) → `48: Ice Block`, and `GM 122` (`Seashore`) → `96: Human Chorus` in `Pss680Constants.GmToPss680VoiceMap` (reducing unintended automatic `99: Sine Wave` assignments across the 862-song GM test set from 371 channels down to 0).
- **Library Sync Upgrade Marker**: Bumped `PSS680_REMAPPED:v6` so **Sync** refreshes `PSS-680 Midi` mirrors automatically.

## [3.1.4] - 2026-11-27

### Fixed
- **Cold-Start UART Overflow (`<bu full>`) & Live PSS-790 Routing**: Restored `FilterUnsupportedControllers = true`, `TranslateDrums = true`, and `VectorQuadLayering` in `PlaybackCoordinator.BuildCleanOptionsLocked`, routed MS GS previews cleanly via `BuildPreviewTransformForMsGs`, added `4 ms` per-4-packet CC pacing and one-shot initial Tick-0 setup deduplication in `MidiPlayer.PrimeInitialVoicesForHardwareStart`, and widened `ApplySetupPreRoll` to `100 ms` (`96` ticks).
- **Written Melody Pitch Preservation (`[24..108]`)**: Removed `ComputeContourPreservingOctaveShifts` and the `E6 (88)` aliasing cap (`IsAliasingSensitiveAcousticVoice`) so melodies and accompaniments retain their written octave intervals without automated contour inversions or whole-channel pitch shifts.
- **PSS-790 & PSS-680 Voice Resolution & Mixer UI Alignment**: Resolved initial GM programs chronologically around each channel's first note (fixing post-tick-0 PCs and pre-note reset PCs), removed `"intro"` from Piano keyword inference, mapped PSS-680 `GM 80 → 99 (Sine Wave)`, `GM 86 → 98 (Musical Saw)`, `GM 55 → 92 (Brass Ensemble)`, changed unassigned PSS-680 fallbacks from `0 (Synth Brass)` to `3 (Piano 1)`, aligned relocated Ch 16 attribution in `ChannelStateExtractor`, and synced `<select>` keys across song switches.
- **PSS-790 Sparse Lead Shielding**: Updated `PolyphonyOptimizer` to yield expired release tails and release-steal held Tier-1 pads cleanly while prioritizing sparse Tier-3/2 melodies (`<= 2` active notes, `velocity >= 48`) over high background arpeggios.

### Added
- **Configurable PSS-790 Polyphony Limit (`22 / 26 / 28`)**: Added a Player transport limit dropdown (`#polyphonyLimitSelect`) for PSS-790 so you can choose between `22` (2-element oscillator headroom), `26`, and `28` (full hardware polyphony).
- **Library Sync Upgrade Markers**: Bumped `PSS790_REMAPPED:v4` and `PSS680_REMAPPED:v5` so running **Sync** automatically updates converted library files on disk.
- **Portable Migration Automation**: Added environment-agnostic `scripts/export_portable_bundle.ps1` and `scripts/setup_rog_ally.ps1` to package libraries, manuals, custom Antigravity rules/skills, and standalone binaries onto a target Windows/ROG Ally Z1 Extreme PC.

## [3.1.3] - 2026-11-26

### Added
- **Outer 3D Volume Swell Ring, Dotted Wave Mesh & Bokeh Halo**: Expanded the 2D Quad Vector Gimbal viewport to `288×288` with a concentric outer polar swell envelope, 5-layer harmonic dotted wave lattice membrane, 36 segmented acoustic fins color-interpolated between A (Cyan), B (Emerald), C (Amber), and D (Rose), and sweep-reactive 3D Z-depth bokeh particles.

## [3.1.2] - 2026-11-26

### Fixed
- **Silky 60fps Manual Vector Joystick Dragging**: Offscreen-cached the static 3D gimbal bowl (`getVectorBowlCache`), eliminated overlapping `requestAnimationFrame` races, and moved `SendVectorVolumes` MIDI CC transmission onto a coalesced background queue so manual dragging never stalls the WebView2 UI thread.
- **3D CNC Machined Metallic Vector Shaft & Cap**: Replaced the flat grey rod with a true perpendicular-shaded cylindrical chrome/titanium shaft, machined base collar ring, and theme-matched brushed silver aluminum (Light) or gunmetal titanium (Dark) thumb cap.

## [3.1.1] - 2026-11-26

### Fixed
- **Consistent 3D Frosted Acrylic Controls Across All Views & Modals**: Replaced remaining flat Tailwind action buttons, inputs, selects, and status trays in Recorder (`Start Recording`, `Audition`, `Save Native`, `Export General MIDI`, `Trim Silence`, `Quantize`, `Stop`, `Player`, 16-channel inbound LED cards), Drum Pads / 03H Grid, SysEx Bulk Vault, FM Save, Library Batch Bar, and all 9 dialogs with semantic extruded 3D acrylic keycaps (`.hw-key-rose`, `.hw-key-emerald`, `.hw-key-cyan`, `.hw-key-indigo`, `.hw-key-amber`, `.hw-btn`, `.hw-bay`, `.hw-input`, `.hw-select`).
- **60fps Vector Gimbal Drag Smoothness**: Decoupled pointer drag & LFO canvas repaints onto `requestAnimationFrame` with live DOM weight updates (`vecCoordDisplay`, `vecPct0..3`, `vecBar0..3`, `vecSlotPct0..3`) and suppressed redundant intermediate Blazor virtual-DOM re-renders during drag/orbit ticks.

## [3.1.0] - 2026-11-26

### Added
- **Frosted 3D Translucent Hardware Redesign**:
  - Dual translucent acrylic workstation finishes: **Smoked Sapphire Crystal (Dark)** and **Frosted Periwinkle Crystal (Light)** with extruded `3px`/`4px` 3D panel & keycap depth, subsurface ambient lighting orbs, vector SVG icons (`StudioIcon`), tab transition choreography, and Windows 11 DWM caption bar sync.
  - Model-reactive accent profiles (`PSS-790` Electric Cyan / `PSS-680` Warm Amber) dynamically tinting VFD displays, active controls, and ambient glow orbs.
- **60fps Stage Visualizer & Sculpted 3D Vector Joystick**:
  - Added hardware-accelerated canvas visualizer defaulting to `16-Ch Spectrum` alongside `Note Matrix` and `VFD Scope` modes.
  - Rebuilt the 2D Quad Vector Gimbal into a 3D recessed stepped funnel well with pleated rubber dust-boot bellows, chrome shaft, concave thumb cap, corner hex screws, and 320 ms fading motion trail.
- **ASUS ROG Ally (`1280x720` @ 150% DPI) & Handheld Touch Mode Tuning**:
  - Compact dual-row `2x8` vertical console strips with synchronized metallic fader caps and velocity meters.
  - Enlarged Touch Mode tap targets (`.hw-scrub-wrap`, header nav tabs, library rows, faders, drum pads) tuned to fit cleanly inside `720px` viewport height with zero bottom clipping.
- **2-Second Library Play Hardware Settle Sequence**:
  - Clicking Play in the library now immediately resets MIDI state and populates player channels/voices before counting down 2.0 s (`SYNCING HARDWARE...`) prior to starting playback (cancellable on Stop or track change).

### Fixed
- **Timeline Scrubber Dragging & Seeking**: Replaced native `<input type="range">` with a custom pointer-captured hardware scrubber eliminating 10 Hz Blazor snap-back during drags, adding idle/pre-play seeking and hover/drag timestamps.

## [3.0.3] - 2026-11-26

### Fixed
- **Library category headers — light theme contrast**: Category header rows (Favourites, General MIDI, Yamaha PSS-790/680) in light theme now render with a distinct blue-tinted background (`#dbeafe`) and high-contrast navy text (`#1e3a5f`), eliminating the near-invisible white-on-white appearance.
- **Channel Mixer fader overflow**: Volume slider thumb in channel strip cards reduced from 20 px → 14 px height and explicitly constrained to `width: 100%`, preventing the pill thumb from overflowing the narrow card boundaries in the 16-channel rack view.

## [2.8.4] - 2026-11-24

### Added
- **Hardware Song & Sequencer Capture Guide (Studio Tab)**:
  - Added dedicated collapsible guide card (`studioHardwareGuidePanel`) and quick-access toolbar toggle (`📖 Capture Guide`) in the Studio recording deck.
  - Interactive model tabs for **PSS-790** (8-track linear sequencer) and **PSS-680** (5-part Song Memory).
  - Detailed physical button sequences: `[SONG MEMORY]` track arming and `[START / STOP]` playback for PSS-790; `[MEMORY]` (`[MELODY 1/2/3]`, `[CHORD]`, `[CUSTOM DRUMMER]`) and `[PLAY / START]` for PSS-680.
  - Direct guidance for cable hookup (`MIDI OUT` -> `MIDI IN`), local control off, VU monitoring, and saving as Native PSS or General MIDI.
- **Enhanced SysEx Bulk Dump Hardware Instructions (SysEx Vault Tab)**:
  - Added quick-switch model tabs for **PSS-790** and **PSS-680** in the live SysEx capture callout.
  - Detailed physical button steps: PSS-790 `[MEMORY BULK DUMP]` button flashing `b-8` confirmed on second press; PSS-680 key combinations for Formats 00H (FM User Voices), 01H (Melody Memory Tracks 1-3), 02H (Chord Memory), 03H (Custom Drummer), and All Memory.
- **Comprehensive Hardware Capture & SysEx Modal (`hardwareGuideModal`)**:
  - Full-screen reference modal accessible from the Studio toolbar, SysEx Vault, and More Tools (⋯) dropdown.
  - Dual model selectors and method selectors (MIDI Song Capture vs SysEx Bulk Dump) with complete step guides and keyboard navigation (<kbd>Esc</kbd> to close).
- **Dynamic Hardware Model Synchronization**:
  - Switching between PSS-790 and PSS-680 synthesizer profiles in the top bar automatically syncs the instructions across both the Studio and SysEx Vault tabs.
- **Automated Verification Test**:
  - Added `WebUI_Assets_ContainHardwareCaptureGuideSignatures` to `CodeHardeningTests.cs` (238 unit tests passing).

## [2.8.3] - 2026-11-24

### Added
- **Global Host Crash Resilience & Diagnostic Logging (`App.xaml.cs`)**:
  - Trapped `DispatcherUnhandledException`, `AppDomain.CurrentDomain.UnhandledException`, and `TaskScheduler.UnobservedTaskException`.
  - Added automated diagnostic crash dumps formatted with UTC timestamps, fault sources, runtime version, OS architecture, and full inner stack traces written to `AppPaths.MetadataDir\crash.log`.
  - Integrated safe recovery notification dialog to alert the user of non-fatal faults without abruptly closing the application.
- **WebView2 Process Failure Auto-Recovery (`MainWindow.xaml.cs`)**:
  - Subscribed to `CoreWebView2.ProcessFailed` to detect unexpected GPU, renderer, or utility crashes (e.g. sleep/wake transitions on handhelds like ROG Ally).
  - Automatically reloads the WebUI view and logs exit diagnostics.
  - Hardened browser settings with `AreBrowserAcceleratorKeysEnabled = false` and `AreDefaultContextMenusEnabled = false` to prevent accidental <kbd>F5</kbd>/<kbd>Ctrl+R</kbd> reloads during live MIDI streaming.
- **Canonical Path Traversal Barrier (`AppPaths.cs`, `SysExManager.cs`, `MidiRecorder.cs`, `UiBridge.cs`)**:
  - Implemented public canonical method `AppPaths.IsPathInsideDirectory` with path normalization and trailing separator checks.
  - Enforced strict containment verification across `DeleteDump`, `RenameDump`, `DeleteRecording`, `RenameRecording`, and all UI bridge file/folder manipulation handlers.
- **Automated Hardening Test Suite (`CodeHardeningTests.cs`)**:
  - Added 6 dedicated unit tests verifying path traversal rejections, SysEx deletion safety, recording rename safety, crash log generation, and WebUI token integrity.

### Fixed
- **Channel 16 Mixer Card Layout & Element Overflow**:
  - Replaced overflowing `🥁 PERCUSSION` badge with compact, non-wrapping `🥁 DRUMS` tag with `truncate`, `shrink-0`, and `overflow-hidden` constraints.
  - Added a matching `Fixed Map` slot in place of the octave transpose controls, ensuring Channel 16 is identical in pixel height and fader alignment to Channels 1-15.
  - Clarified Channel 16 Voice Override dropdown to explicitly display `Chart 1 Drums (Fixed)` (PSS-790) or `32 Hand Perc. (Fixed)` (PSS-680).
- **Timeline Scrubber Seeking Accuracy & Jitter**:
  - Removed duplicate `change` event listener on `timeScrubber` so that seek commits fire strictly once upon pointer release (`pointerup` / `pointercancel`).
  - Shortened seek cooldown from 450ms to 150ms to immediately accept authoritative playback updates from the backend without freezing the thumb.
- **Compiler & Analyzer Warning Cleanup**:
  - Replaced obsolete `FormatterServices` with `RuntimeHelpers.GetUninitializedObject`.
  - Converted blocking test operations to asynchronous `WaitAsync`.
  - Replaced collection count assertions with `Assert.Single`.

## [2.8.2] - 2026-11-24

### Fixed
- **Instantaneous Playback Deck & Tree Updates (0ms Perceptual Latency)**:
  - Eliminated UI deck lag when selecting or playing a new song: `app.js` now executes `stageOptimisticDeck` synchronously upon clicking play, pressing Enter, or advancing tracks, immediately switching the title, elapsed time (`00:00`), scrubber (`0`), active tree speaker icon (`🔊`), and showing a pulsing cyan `Loading...` status badge.
  - Decoupled `MidiHealthInspector.Analyze` off the critical song loading and playback start path: `UiBridge` now dispatches `file_loaded` and starts audio playback immediately after remapping (~5-15ms), running heavy polyphony audits asynchronously in a background `Task.Run` and dispatching `health_updated` once computed.
  - Added `health_updated` message handling in `app.js` and updated `renderHealthBadge` to render an active `Health: Auditing...` state during background analysis.
- **Accurate Timeline Scrubber Dragging & Touchscreen Optimization**:
  - Replaced fragile CSS `:active` selector checks with robust Pointer Event tracking (`isScrubbing`, `setPointerCapture`, `releasePointerCapture`) on `#timeScrubber`.
  - Added a 450ms seek cooldown window (`scrubCooldownUntil`) on slider release, discarding in-flight stale `playback_state` events from the host that previously snapped the thumb or elapsed time backward before the seek completed.
  - Real-time `input` tracking continuously updates `currentTimeDisplay` and the hover/drag scrub tooltip without flooding 31,250 baud serial MIDI buffers with premature seek events.
  - Enhanced `#timeScrubber` CSS with `touch-action: none;`, `user-select: none;`, and expanded touch hit targets for smooth fingertip dragging on handheld gaming devices (ASUS ROG Ally).
  - Protected keyboard seek operations (`ArrowLeft` / `ArrowRight`) with immediate UI updates and seek cooldown guards.


## [2.8.1] - 2026-11-23

### Fixed
- **Playback Window & Active Deck Desynchronization on Song Change**:
  - Eliminated the root cause of the player deck and scrubber getting stuck on a previous song while another song begins playing on physical synthesizer hardware.
  - Resolved DryWetMIDI `Playback.Dispose()` event firing trap: explicitly detached `Finished` and `RepeatStarted` event handlers prior to stopping and disposing displaced playback instances, preventing phantom `playback_finished` and `isPlaying: false` states from polluting the UI host.
  - Removed redundant `_player.Seek(TimeSpan.Zero)` on old playback teardown during song loading, eliminating 96 unnecessary hardware CC panic events and initial controller re-priming over serial USB-MIDI.
  - Added `_isLoadingSong` guard in `UiBridge` to strictly block asynchronous `load_midi_metadata` requests from trampling active playback state while a track is loading.
  - Hardened `app.js` with `state.isLoadingSong` flag: suppressed premature `playNextSong()` auto-advance triggers and protected row clicks/double-clicks during track transitions.
  - Enhanced WebView2 message delivery in `SendToJs` by invoking `ExecuteScriptAsync` directly for `file_loaded` and wrapped `handleHostMessage` in a global error handler to ensure UI updates never fail on handheld or high-frequency IPC devices (ASUS ROG Ally).


## [2.0.0] - 2026-11-18

### Added
- **Yamaha PortaSound PSS-680 (PSS-480 / PSS-780) 2-Operator FM Synthesizer Support**:
  - Full support for the vintage 2-operator FM sound engine (YM3420 / OPLL family) alongside the PSS-790 AWM engine.
  - Multi-timbral Sound Source Mode 99 support with dynamic 12-voice polyphony allocation and full velocity sensitivity (1-127).
  - 100 PSS-680 FM Preset Voices (#00-#99) and 100 Rhythm Styles (#00-#99).
  - 32-Drum Hand Percussion & Custom Drummer translation on MIDI Channel 16 across 4 pad banks (Sets A, B, C, D).
- **Interactive Synthesizer Model Selector**:
  - Top header dropdown with custom 3D isometric squircle icons allowing on-the-fly switching between PSS-790 (AWM) and PSS-680 (FM).
  - 16-channel mixer strips dynamically adapt voice overrides to the active model's 100 preset voices.
  - Active model preference persists across sessions in `localStorage`.
- **Comprehensive System Exclusive (SysEx) Engine**:
  - Format 00H: FM 2-Operator Voice Data single bank dumps exposing deep synthesizer parameters.
  - Format 01H: Melody Memory (5 Banks).
  - Format 02H: Chord Memory Data.
  - Format 03H: Rhythm Pattern Data (Custom Drummer).
  - Verified 7-bit two's complement checksum calculation and high-nibble-first transmission protocol.
- **Standalone Distribution & Renaming**:
  - Renamed primary application executable to `PSS-Studio.exe`.
  - Added `dist/` release distribution directory with `PSS-Studio.exe` and `PSS-Studio-win-x64.zip`.
  - Added 1-click root scripts `build.bat` and `Launch-Studio.bat`.

## [1.18.5] - 2026-11-17

### Fixed
- **Header Actions Toolbar Handheld Responsiveness**:
  - Streamlined toolbar button widths on compact and handheld displays (Asus ROG Ally, Steam Deck, 720p/1080p high DPI):
    - Changed text labels on toolbar buttons (`Folder`, `Batch`, `About`, `Theme`) to display only on wide screens (`2xl:`), rendering as clean, compact icon buttons with rich tooltips on compact screens.
    - Added `truncate` and adjusted `max-w` on the MIDI device dropdown selector to prevent long device names from pushing trailing controls off-screen.
    - Ensured the Light/Dark theme toggle button (`btnThemeToggle`) fits comfortably with ample breathing room on all display sizes and window modes.

## [1.18.4] - 2026-11-17

### Fixed
- **Resolved Fatal SyntaxError on Startup (`NOTE_NAMES` redeclaration)**:
  - Eliminated duplicate top-level `const NOTE_NAMES` declaration in `app.js` that caused Chromium/V8 to throw `Uncaught SyntaxError: Identifier 'NOTE_NAMES' has already been declared` during script evaluation.
  - Fixes the root issue that prevented `app.js` from executing, ensuring `startApp()`, device population, mixer channel rendering, and host communication initialize completely and without errors.

## [1.18.3] - 2026-11-17

### Fixed
- **Instant UI Rendering on App Launch**:
  - `startApp()` now immediately renders the 16 channel strips, MIDI device selectors, and song library tree upon launch so the mixing console is never a blank void, even while host enumeration is in progress.
  - Exposes `window.handleHostMessage` globally and adds dual-channel data delivery via `ExecuteScriptAsync` alongside `PostWebMessageAsJson` to guarantee initial data delivery.
- **Removed Dynamic Dispatch on Anonymous Types in C# Bridge**:
  - Replaced anonymous types in `ScanLibraryFiles` and `BuildCategoryTree` with strongly typed `FileItemDto`, completely eliminating `RuntimeBinderException` in single-file published builds.
- **Versioned WebUI Extraction & Cache Busted Assets**:
  - Standalone executable extracts embedded WebUI assets into version-isolated directories (`WebUI_v{version}`), preventing file locks and cache staleness across releases.
  - Added explicit asset query cache busters (`styles.css?v=1.18.3`, `app.js?v=1.18.3`) and a global in-app diagnostic error banner.
- **Smart Polyphony Guard Badge Light Theme Contrast**:
  - Replaced inline Tailwind opacity utilities with a dedicated `.polyphony-guard-badge` CSS class ensuring crisp, high-contrast dark green text (`#15803d`) against soft mint green background (`#dcfce7`) with border `#86efac` in Light Theme.

### Fixed
- **WebView2 Interop Handshake & Startup Race Condition**:
  - Resolved an issue where running the standalone executable directly from Desktop or non-dev locations could hang indefinitely on "Scanning devices..." and "Library Loading...".
  - **Proactive Push on Navigation Completed**: The WPF/C# host now automatically pushes `initial_data` (devices, libraries, recordings, SysEx, channels) upon `NavigationCompleted`, eliminating reliance on synchronous JavaScript handshake calls.
  - **Resilient Bridge Queue & Polling**: JavaScript now polls for `window.chrome.webview` and queues any outbound messages until the WebView2 interop bridge is fully connected.
  - **Document Ready State Safety**: `startApp()` handles both `loading` and already `interactive`/`complete` states gracefully, accompanied by an 800ms watchdog handshake retry.
  - **Defensive Element Population**: Added safety null checks across all initial data element bindings to prevent unexpected runtime errors from halting mixer and device dropdown population.
  - **Enabled DevTools in Single-File Executable**: Set `AreDevToolsEnabled = true` to facilitate instant diagnostic inspection.

## [1.18.1] - 2026-11-17

### Added
- **Native Take Metadata Marker (`PSS790_RECORDING:v1`)**:
  - Automatically embeds non-destructive meta text marker (`PSS790_RECORDING:v1`) in Track 0 of all newly recorded takes and saved takes.
  - Ensures takes recorded directly from Yamaha PSS-790 hardware are persistently marked with their native hardware lineage.
- **Recording Passthrough Protection & Anti-Double-Translation**:
  - `Remapper.DetectMidiFormat()` detects `PSS790_RECORDING` (case-insensitively, e.g. `PSS790_Recording`, `PSS790_recording`, `PSS790_RECORDING:v1`) and treats the file as native PSS-790 format.
  - Guarantees 100% Passthrough Mode when loading, previewing, or playing recorded takes, preventing unintentional note remapping or transposition even if the take contains only melodic voices on Channel 1 without percussion.
  - Player HUD and Song Tree proudly display the distinct rose badge `REC` / `PSS-790 Studio Recording (Passthrough)`.
- **Clean General MIDI Export**:
  - `ReverseRemapper.ReverseRemapToGeneralMidi()` now cleanly strips both `PSS790_REMAPPED` and `PSS790_RECORDING` metadata markers so GM exports are fully clean, standard, and portable across external DAWs and software synths.

## [1.18.0] - 2026-11-17

### Added
- **Dedicated Standalone Recordings Library (Exclusive to Tab 2)**:
  - Added dedicated workspace take vault stored in `Music/Midi/Recordings/` (`AppPaths.RecordingsDir`).
  - Automatic background preservation of recorded takes upon recording stop with note content.
  - Browse all recorded takes with duration, note count, formatted timestamp, and file size.
  - Instant take auditioning and playback right from within the recorder (`▶ Preview` / `⏹ Stop`).
  - One-click **Export to General MIDI Library**: Reverse-remaps Channel 16 drums and PSS-790 voices back to standard GM and saves into `GM Midi/` with instant reflection in the Tab 1 Jukebox library.
  - One-click **Export to PSS-790 Library**: Injects native hardware marker and saves to `PSS-790 Midi/` for immediate playback on physical hardware.
  - Inline rename and safe deletion of takes from disk.
  - Quick search filter to quickly locate takes by title or date.
  - "Open Folder" button revealing `Music/Midi/Recordings/` directly in Windows Explorer.
- **Stereo Master Peak Level VU Meters**:
  - Dual 12-segment graduated LED ladder meters (Left & Right) in the Studio Transport Deck with calibrated dB scale (-24dB to +3dB clip).
  - Smooth 60 FPS ballistic physics with instantaneous velocity peak attack, smooth exponential decay, and peak-hold indicators.
  - Stereo pan spread responsive to inbound MIDI channels.
- **Real-Time Live Chord & Musical Pitch Analyzer**:
  - Studio LCD display badge detecting chord names, roots, qualities, and inversions (Major, Minor, 7ths, Maj7, Min7, Sus4, Sus2, Dim, Aug, 6th, Add9, compound chords, and slash inversions like `C Maj / E`).
  - Displays single note pitches and 2-note musical intervals (e.g. `C4 - G4 (Perfect 5th)`).
- **Real Musical Pitch Displays Across all 16 Inbound Channel Cards**:
  - Replaced static `-` placeholder with live real musical note names (`C4`, `G#3`, `Bb5`, etc.) and strike velocities on all 16 channel cards in Tab 2.
- **Full Dark Studio & Light Studio Theme Calibration**:
  - Hand-calibrated high-contrast styling for the LCD chord display, VU LED segments, and take vault cards in both Dark and Light themes.

## [1.17.1] - 2026-11-17

### Fixed
- **Light Theme Badge & Text Box Contrast**:
  - Fixed visibility of the Smart Polyphony Guard `[Protected]` badge, which was previously rendering as dark green text on an un-overridden dark teal background in Light Studio mode.
  - Implemented universal attribute wildcard selectors (`[class*="bg-emerald-950"]`, `[class*="bg-cyan-950"]`, `[class*="bg-amber-950"]`, `[class*="bg-rose-950"]`, `[class*="bg-indigo-950"]`, `[class*="bg-blue-950"]`) in `styles.css` to properly map all badge opacity variations (`/60`, `/70`, `/80`, `/40`) to high-contrast pastel backgrounds with crisp dark text.
  - Added universal border mappings for all colored badge borders in Light Mode (`border-emerald-800`, `border-cyan-800`, `border-amber-800`, etc.).
  - Added explicit placeholder styling (`input::placeholder { color: #94a3b8 }`) for all form inputs in Light Studio mode.

## [1.17.0] - 2026-11-17

### Added
- **Hardware Mixing Console Strip Aesthetics**:
  - Color-coded channel strip top accent bands distinguishing Channel 16/10 Rhythm (`border-t-2 border-t-amber-400`), active harmonic channels with musical note content (`border-t-2 border-t-cyan-400`), and empty channels.
  - Tactile backlit studio console Mute and Solo buttons: illuminated ruby-red backlight (`bg-rose-600 text-white shadow-sm shadow-rose-500/50 ring-1 ring-rose-400/80`) when Muted, and glowing amber backlight (`bg-amber-500 text-slate-950 font-black shadow-sm shadow-amber-500/50 ring-1 ring-amber-300`) when Soloed.
  - Glossy lens LED activity meters with inner lens highlights and vibrant bloom on note strikes.
- **Digital LCD/VFD HUD Display & Live Status Pill**:
  - Framed timeline scrubber timestamps (`#currentTimeDisplay` and `#totalTimeDisplay`) inside authentic hardware LCD bezels with monospace digits and inner shadow.
  - Dynamic live playback state indicator (`#fileStatusBadge`): animated emerald pulse when `Playing` (🟢 Playing), warm amber pill when `Paused` (⏸️ Paused), and clean neutral pill when `Ready` (🎵 Ready) or `Idle`.
- **Zero-Jitter Button Layout Stability**:
  - Standardized exact padding and dimensions across `.speed-btn` multipliers and `#btnLoop` to completely eliminate layout shifts when clicked.
- **Library Sidebar Enhancements**:
  - Tree hierarchy guide lines and glowing cyan background highlight on the currently playing track (`.tree-song-item.playing`).
  - Subtle cyan focus ring on instant search filter input.
- **Light Studio Theme Calibration**:
  - Full contrast, border, and color styling parity for new console strips, LCD bezels, and Mute/Solo button states in Light Studio mode.

## [1.16.0] - 2026-11-17

### Added
- **Authentic Synthesizer Icon in UI Header & Modals**:
  - Replaced generic music note SVG in the top-left navigation bar with the authentic photo-realistic Yamaha PSS-790 application icon (`app_icon.png`), matching the desktop `.exe` icon.
  - Added matching authentic synthesizer branding inside the About & Legal Notices dialog.
- **Rebranded to "PSS-790 Studio"**:
  - Updated primary application header branding from *MIDI Remapper* to **PSS-790 Studio**.
  - Updated native host window title in `MainWindow.xaml` to **Yamaha PSS-790 Studio**.
  - Updated HTML document `<title>` to **Yamaha PSS-790 Studio**.
  - Updated project `<Product>` assembly metadata to **Yamaha PSS-790 Studio**.
  - Refined subtitle descriptor to *Multi-Timbral 16-Channel Voice & Drum Synthesizer Workstation*.

## [1.15.0] - 2026-11-17

### Added
- **Comprehensive Tooltips Across Entire Application**:
  - Added descriptive, technically accurate, and user-friendly `title` tooltips to every interactive control, status indicator, LED meter, modal dialog, and dynamic component across the Yamaha PSS-790 MIDI Workstation.
  - **Header & Navigation**: Tooltips for AWM Engine badge, workspace navigation tabs (Player Deck, Studio Recorder, SysEx Vault), recording status pill, hardware connection status dot, MIDI output device selector, refresh button, quick sidebar toggle, folder browser, save/export remapped button, batch processor, about dialog, and dark/light theme toggle.
  - **Song Library Sidebar**: Tooltips for batch selection mode toggle, collapse-all folders button, song counter, search filter input with clear button, batch action controls (Select All, Deselect All, Move Selected, Delete Selected), library reload button, and library sync button.
  - **Library Hierarchy & Song Items**: Tooltips on category headers, root folder headers, individual subfolders, song selection checkboxes, playing/selected state icons, and file format badges (`PSS` vs `GM`).
  - **Playback Deck & Transport**: Tooltips for current song title, format badge, channel summary breakdown, Play/Pause/Stop controls, speed modifiers (`0.75x`, `1.0x`, `1.25x`, `1.5x`), loop mode toggle, 28-voice Polyphony Guard switch, time scrubber slider with elapsed/total timers, and voice override reset button.
  - **16-Channel Hardware Mixer**: Tooltips for individual channel labels with role description, signal activity meter LEDs, voice override dropdowns (highlighting Yamaha 100-preset AWM engine and Chart 1 drum rules), channel volume faders (CC 7) with numeric indicators, and channel Mute/Solo buttons.
  - **Studio MIDI Recorder**: Tooltips for MIDI input hardware connection status dot, input device selector, MIDI Thru pass-through switch, Loop Guard pill, BPM tempo numerical input and slider, 4-beat count-in toggle, metronome click toggle, metronome flash LED, recording elapsed timer, musical measure/beat counter, note/event/status metrics, Record arm/disarm button, preview take playback controls, take filename input, save buttons (Yamaha PSS-790 format and General MIDI format), load-take-into-player button, live inbound event ticker, and 16-channel inbound activity cards.
  - **SysEx Vault & Hardware Librarian**: Tooltips for quick hardware setup buttons (General MIDI System On, Yamaha XG System On, Master Volume 100%, All Notes Off / Controller Reset), open SysEx folder in Windows Explorer, live dump capture pulse LED, capture status badge, packet/byte counters, capture start/stop buttons, selected dump metadata, transmission packet delay selector, transmit and cancel buttons, import SysEx file button, SysEx library search input, dump card select buttons, hex inspection viewer buttons, and dump file rename/delete controls.
  - **Modal Dialogs & Context Menus**: Tooltips for all controls, safeguards, and options across Batch Remapper, MIDI Health Diagnostics Inspector, Library Sync Analyzer, Library Right-Click Context Menu, File Action Modal, SysEx Hex Inspector, and About Dialog.

## [1.14.0] - 2026-11-17

### Added
- **Microsoft GS Wavetable Synth Unmodified GM Passthrough**:
  - General MIDI files now play completely unmodified (raw GM passthrough) whenever **Microsoft GS Wavetable Synth** is selected as the output device.
  - Allows you to check how the original MIDI arrangement sounds natively in Windows (full GM instrument set 0..127, Channel 10 percussion, original velocities, and native CC 11 expression swells).
  - Dynamically detects Microsoft GS Wavetable Synth via `Constants.IsMicrosoftGsWavetableSynth(deviceName)`.
- **Live Mid-Song A-B Testing & Device Switching**:
  - Switching between Microsoft GS Wavetable Synth and your Yamaha PSS-790 (or hardware adapter) while playback is active preserves the current playback position ($t_{\text{current}}$) and switches tracks in real time.
  - Seamlessly compare standard Windows playback with hardware-tailored Yamaha AWM remapping on the fly.
- **Dynamic Visual Badge & Channel Tagging**:
  - Added dedicated blue format badge `[ 🎹 Windows GS Synth (Original GM Passthrough) ]` with tooltip.
  - Updated channel role tagging in mixer to distinguish between `Standard GM Rhythm (Ch 10)` in Windows mode and `Drums (Remapped to Ch 16)` in PSS-790 mode.
- **Export Safety**:
  - The `Export / Save Remapped` button maintains the fully remapped PSS-790 file in memory, ensuring that saving or exporting for hardware remains 100% functional regardless of output device selection.
- **Test Suite Expansion (`MicrosoftGsSynthTests.cs`)**:
  - Added 4 unit tests verifying device detection, GM passthrough, hardware remapping engagement, and PSS-790 native file preservation (114/114 tests passing).

## [1.13.0] - 2026-11-17

### Added
- **Live MIDI Input & Output Hot-Swap Functionality**:
  - Dynamically detects newly connected or disconnected physical USB-MIDI hardware (Yamaha PSS-790, Roland UM-ONE, USB interfaces) and virtual ports (loopMIDI) in real time without closing or reopening the application.
  - **OS-Level Plug & Play Integration**: Hooked Windows `WM_DEVICECHANGE` (`0x0219`) via `HwndSource` in `MainWindow.xaml.cs` to trigger an instant debounced rescan (300ms) upon hardware insertion or removal.
  - **Fallback Background Device Monitor (`MidiDeviceMonitor.cs`)**: Periodically monitors Windows Multimedia device snapshots every 1500ms to detect software/virtual MIDI ports that do not broadcast OS PnP messages.
  - **Auto-Reconnection & Graceful Disconnection**:
    - Automatically connects to newly plugged devices if no port is currently active or if a preferred device re-appears.
    - Gracefully halts playback/recording and releases handles if an active cable is yanked mid-session, completely preventing application crashes and deadlocked UI threads.
  - **UI Indicators & Controls**:
    - Added `#outputStatusDot` in the header toolbar showing active connection status (pulsing emerald green when ready, muted slate when disconnected).
    - Added `#btnRefreshDevices` one-click sync button next to the device port selector for instantaneous on-demand rescans.
    - Added dropdown focus triggers to rescan device availability the moment a selector is opened.
    - Integrated real-time studio toast alerts ("MIDI Output connected: [Device]", "MIDI Output disconnected: [Device]").
  - **Test Suite Expansion (`MidiHotSwapTests.cs`)**:
    - Added 5 unit tests verifying snapshot diffing, PnP debounce, hot-plugging, and graceful disconnection handling (101/101 tests passing).

## [1.12.0] - 2026-11-17

### Added
- **Modern Light Studio Theme**:
  - Implemented an elegant, high-contrast Light Studio aesthetic matching hardware DAWs (Ableton Live / Logic Pro) as a clean companion to the original Dark Studio mode.
  - Soft-slate neutral backgrounds (`#f1f5f9`), crisp white card containers (`#ffffff`), tailored border definitions (`#e2e8f0`), and polished typography hierarchy (`#0f172a` primary, `#475569` secondary).
  - Preserved full visual distinction for active notes, LED meters, drum badges, and channel indicators with soft pastel accent backgrounds (`#e0f2fe` cyan, `#dcfce7` emerald, `#fef3c7` amber, `#ffe4e6` rose, `#ede9fe` indigo).
  - Modal overlay dimming with translucent backdrop blur (`rgba(15, 23, 42, 0.55)`).
- **Header Theme Toggle & Persistence**:
  - Added dedicated header Theme Toggle button (`#btnThemeToggle`) with live icon (☀️ / 🌙) and text label.
  - Theme preference is instantly applied without page reloads and persisted locally across sessions via `localStorage` (`pss790_theme`).
  - Smooth 200ms CSS transitions for background and text during theme switching.

## [1.11.0] - 2026-11-17

### Added
- **Audio Fidelity & Playback Robustness Engine**:
  - Comprehensive hardware-tailored playback and conversion engine update maximizing sound fidelity and timing precision on the Yamaha PSS-790.
- **Dynamic Expression Swell Folding (CC 11 &rarr; CC 7)**:
  - Compensates for the PSS-790's lack of CC 11 hardware circuitry by mathematically folding CC 11 into CC 7: $V_{\text{eff}} = \text{round}\left(\frac{\text{CC } 7 \times \text{CC } 11}{127}\right)$.
  - Restores dynamic swells, crescendos, decrescendos, and track balance that were previously ignored by the hardware.
- **Proportional Live Mixer Volume Scaling (`MidiPlayer.cs`)**:
  - Embedded CC 7 volume events in MIDI files are now proportionally scaled against user mixer channel volume sliders: $\text{Sent CC } 7 = \text{round}\left(\frac{\text{File CC } 7 \times \text{Mixer Level}}{100}\right)$.
  - Custom channel volume balances stay locked in and are no longer overwritten mid-song by MIDI files.
- **Sub-Millisecond Windows Multimedia Timer Precision**:
  - Configured DryWetMIDI `PlaybackSettings` with `HighPrecisionTickGenerator` (`timeSetEvent` / 1ms tick resolution), eliminating micro-jitter and timing hesitation on busy 16-channel arrangements.
- **Opening Note Setup Pre-Roll Guard**:
  - Enforces a clean 48-tick ($\approx 25\text{--}50\text{ ms}$) setup pre-roll window if Note-On events occur at Tick 0 concurrently with Program Changes and controllers.
  - Gives the 8-bit Yamaha microcomputer time to configure tone generators before Note 1 strikes, permanently eliminating dropped opening notes and initial voice glitches.
- **AWM Dynamic Velocity Sweet-Spot Normalizer**:
  - Maps velocity extremes $[1, 127]$ into the PSS-790 AWM DAC sweet spot curve $[36, 118]$: $V_{\text{out}} = 36 + \text{round}\left((V_{\text{in}} - 1) \times \frac{82}{126}\right)$.
  - Lifts whispering inaudible notes into clear audibility while preventing harsh sample-split transients and polyphony competition.
- **Seamless Loop Wrap-Around Controller Re-Priming**:
  - Leverages DryWetMIDI `Playback.RepeatStarted` to perform note panic and re-transmit initial channel program changes, scaled volumes, and pitch center (8192) on loop wrap-around, ensuring clean, continuous playback.
- **Fidelity Test Suite (`AudioFidelityAndPlaybackTests.cs`)**:
  - Added 4 unit tests covering CC 11 expression folding, AWM velocity scaling, pre-roll separation, and high-precision tick generator creation (96/96 tests passing).

## [1.10.0] - 2026-11-17

### Added
- **SysEx Vault & Memory Bulk Dump Librarian (Tab 3)**:
  - Added a dedicated 3rd tab to the application: **`SysEx Vault`** for full bidirectional Yamaha PSS-790 memory bulk dumps, backup archiving, hardware restoration, and low-level system messaging.
- **Hardware Bulk Dump Capture (`SysExManager.cs`)**:
  - Live capture deck listens for PSS-790 `MEMORY BULK DUMP` panel transfers (triggered by pressing the button twice with countdown display `b-8`).
  - Seamless stream completion detection via 1.5s idle timer automatically writes binary captures directly to disk as `PSS790_Backup_YYYYMMDD_HHMMSS.syx`.
- **Dedicated SysEx Library Isolation**:
  - All `.syx` archives are isolated in `Music\Midi\SysEx Library\`, completely separate from song playlists and the Player/Studio tree.
  - SysEx Explorer provides search/filtering, card metadata (packet count, byte size, timestamp, manufacturer detection), renaming, and deletion.
- **Paced SysEx Transmission with Buffer Overflow Guard (`<bu full>`)**:
  - Safely restores bulk memory dumps back to the Yamaha PSS-790 with configurable inter-packet delay (15ms, 25ms, default 30ms, 50ms, 100ms) and live byte/packet countdown progress bar.
  - Protects the 8-bit Yamaha microcomputer from hardware buffer overflow error `<bu full>`.
- **Integrated Binary Hex Inspector**:
  - Visual modal inspects any `.syx` file with monospace address offsets, hex byte formatting, and ASCII character translation. Includes one-click copy to clipboard.
- **Quick SysEx Hardware Control Deck**:
  - One-click transmission of hardware commands: GM System On (`F0 7E 7F 09 01 F7`), Yamaha XG System On (`F0 43 10 4C 00 00 7E 00 F7`), Master Volume Full (`F0 7F 7F 04 01 7F 7F F7`), and All Reset.
- **SysEx Test Suite (`SysExManagerTests.cs`)**:
  - Added 7 unit tests covering packet boundary extraction, framing fallbacks, Yamaha manufacturer ID detection, hex preview column generation, file renaming, and deletion (92/92 tests passing).

## [1.9.0] - 2026-11-17

### Added
- **Autonomous MIDI Health Inspector (`MidiHealthInspector.cs`)**:
  - Pre-flight diagnostic analyzer that inspects any loaded or imported MIDI file before playback or remapping.
  - Automatically calculates exact peak concurrent polyphony via $O(N \log N)$ sweep-line note tracking, voice-stress ratings, active channel counts, explicit vs inferred instrument channels, runaway sustain pedals, dangling pitch bends, acoustic micro-bends, and note range bounds.
- **Always-Visible UI Health Badge & Interactive Diagnostics Popover**:
  - Added an always-visible status badge next to `#currentSongTitle` in the player panel displaying real-time health (`Optimal (16 Voices)`, `3 Auto-Fixes Applied`, `Polyphony Alert`).
  - Interactive Diagnostics Modal shows a visual Yamaha PSS-790 polyphony load gauge (0 to 28 voices), breakdown of applied auto-protections, and detailed song metrics with one-click inspection.
- **One-Click Library Health Audit Tool**:
  - Added a **"Run Health Audit"** button in the Batch Remapper modal.
  - Scans entire folders of General MIDI files in seconds and displays a comprehensive health summary: total files, files with auto-fixes, inferred/XG instruments, stuck pedals, and voice loads $> 28$.
- **Hardware Panic & Clean Song Transitions (`MidiPlayer.cs`)**:
  - Enhanced `SendPanicNoteOff()` on stop, pause, seek, and track-change to transmit `CC 123` (All Notes Off), `CC 64 = 0` (Damper/Sustain release), `CC 121 = 0` (Reset All Controllers), and `PitchBend = 8192` (Center Pitch) across all 16 channels, permanently preventing residual resonance, hung notes, or detuned oscillators between songs on physical Yamaha PSS-790 hardware.
- **Running-Status Zero-Velocity Note-On Normalization**:
  - Automatically normalizes `NoteOnEvent` with `Velocity == 0` into standard `NoteOffEvent` in `Remapper.cs`, ensuring 100% note pairing across all MIDI formats and fringe DOS/legacy game files.
- **Enhanced Instrument Inference Keywords & GS/XG Drum Support**:
  - Expanded track name heuristics to eliminate false substring matches (e.g., word-bounded EP/Rhodes vs "sweep") and prioritized solo instruments (pizzicato vs orchestral strings). Added native detection for Yamaha XG Part Mode SysEx drum routing.
- **Synthetic Edge-Case Stress Test Suite (`ProblematicMidiEdgeCaseTests.cs`)**:
  - Added 8 automated stress tests covering Black MIDI (128 simultaneous notes), Format 0 multi-channel, endless damper pedals (5,000 bars), dangling pitch bends, cryptic track names, zero-velocity notes, and non-standard GS/XG drum banks (84/84 tests passing).

## [1.8.9] - 2026-11-17

### Added
- **Multi-Agent Swarm Quality Audit & Engine Hardening**:
  - Executed a comprehensive parallel swarm audit across all 113 General MIDI files, establishing a Master Anomaly Matrix.
- **Intelligent Track-Name Instrument Inference**:
  - Implemented `InferGmProgramFromText` in `Remapper.cs`. When active tracks contain note data without standard `ProgramChangeEvent`s (e.g. *Brothers In Arms 3*), the engine scans track metadata and text events for instrument keywords (`bass`, `guitar`, `strings`, `organ`, `vocal`, `choir`, `brass`, `flute`, `pad`) to automatically assign true GM instruments instead of falling back to Acoustic Piano.
- **Yamaha XG Multi-Part SysEx Voicing Extractor**:
  - Added native Yamaha XG bulk dump (`08 [part] 00`) and parameter change (`08 [part] 03`) parsing in `Remapper.cs`. Automatically extracts intended GM voices from files voiced purely through XG SysEx dumps (e.g. *The Show Must Go On - Celestial Trance Version* with 205 SysEx messages) before SysEx is stripped.
- **Stuck Sustain Pedal (CC 64) Protection**:
  - Added unreleased damper pedal windowing in `ApplySustainPedalEmulation`. Binds dangling sustain pedal down intervals (where `CC 64 >= 64` was set once and never released, e.g. *At Zanarkand*) and intervals $> 4$ measures to a maximum duration of 2 measures (`tpqn * 8`), permanently eliminating 929-voice polyphony explosions.
- **Pre-Scan Active Channel Default Initialization**:
  - Pre-populates unassigned active melodic note channels with GM 0 (Acoustic Grand Piano) in `channelGmPrograms` prior to event processing. Ensures `NeutralizeAcousticPitchBends` neutralizes micro-bends (neutralizing 6,290 detuning pitch bends in *aqua-remix*) and injects explicit PSS-790 Program Changes at Tick 0.
- **Valid End-of-Track Pitch Bend Zeroing**:
  - Pitch bend auto-centering now inserts before `EndOfTrackEvent`, ensuring all hardware and MIDI parsers recognize the oscillator reset to 8192 at track end.

## [1.8.8] - 2026-11-17

### Fixed
- **Zero-Loss Timed Event Filtering (Fixed Track Desynchronization)**:
  - Replaced raw `trackChunk.Events.RemoveAll()` with DryWetMIDI's `using (var mgr = trackChunk.ManageTimedEvents()) { mgr.Objects.RemoveAll(...); }` across the core conversion engine (`Remapper.cs`).
  - Standard MIDI files represent event timing as relative delta-times. Removing unsupported CC events (CC 0, 32, 11, 100, 101) with raw list deletion previously dropped their delta-times, causing massive cumulative timing shifts (e.g. up to 32,626 ticks or 17 measures in *The Greatest Showman - From Now On*).
  - With timed event management, absolute timestamps (`.Time`) are strictly preserved, recalculating exact delta-times automatically. Timing drift across all tracks is now guaranteed at **0 ticks**.
- **Melodic, Vocal & Harmony Note Protection**:
  - Completely removed aggressive non-highest-pitch melodic note truncation from `PolyphonyOptimizer.cs`.
  - Vocal melodies (including tenor and baritone lines below high violins/synths), vocal harmonies, and lead motifs are 100% immune from premature voice culling or shortening.
  - Raised `PolyphonyGuardThreshold` in `Constants.cs` from 22 to **26** to take full advantage of the Yamaha PSS-790's true 28-voice hardware limit. Voice culling is strictly confined to low-priority incidental percussion on Channel 16 (cowbells, triangles, maracas, woodblocks).
- **Domain-Specific Sustain Pedal Emulation (GM 0–23 Only)**:
  - Restricted virtual CC 64 damper pedal duration extension in `Remapper.cs` strictly to acoustic pianos, electric pianos, chromatic percussion, and organs (`IsPianoOrKeyboardInstrument`).
  - Guitars, basses, brass, woodwinds, strings, and vocals no longer receive artificial sustain extensions, preventing polyphony bloat on fast guitar strums and arpeggios.
- **Universal Engine Integration**:
  - All 5 conversion pathways (Batch Remapper, Library Sync, Real-time Jukebox Player, Single File Export, and Take Recorder) inherit these timing and melodic protections automatically through the shared `Remapper.Remap()` pipeline.

## [1.8.7] - 2026-11-16

### Added
- **Automated Converter Intelligence & Multi-File Optimization Engine**:
  - Upgraded the core remapping engine (`Remapper.cs`, `RemapperOptions.cs`, and `PolyphonyOptimizer.cs`) to eliminate common MIDI translation flaws automatically across entire libraries:
    1. **Sustain Pedal Note Emulation (CC 64)**: PSS-790 hardware lacks sustain pedal circuitry, causing piano ballads (e.g. *Children*, *Everytime*) to sound staccato, empty, and clipped. The converter now automatically extends note durations while CC 64 is held, preventing abrupt voice cuts and delivering natural, lush sustain.
    2. **Acoustic Auto-Tune & Detune Protection**: Automatically neutralizes micro-pitch bends and negative pitch drift on acoustic instruments (Pianos, Organs, Strings, Bells, Choirs, Pads) to pure concert pitch (8192), while preserving scaled pitch bends on solo instruments (Guitars, Synth Leads, Bass).
    3. **Auto-Centering Dangling Pitch Bends**: Guarantees that any channel that experienced pitch bends receives an explicit center bend event (`PitchValue = 8192`) at track end, eliminating persistent out-of-tune hardware oscillator drift.
    4. **Dynamic 28-Voice Polyphony Guard with Melodic Preservation**: Enhanced polyphony optimization to track total simultaneous sounding notes. When active voices approach the hardware limit (24+), the engine culls incidental percussion on Ch 16 and gently trims older background accompaniment/pad notes while strictly protecting the lead melody note (highest pitch) and bass root note (lowest pitch).
    5. **Yamaha DSP Reverb Boost (CC 91)**: Injects default CC 91 reverb levels (value 54 for melodic voices, value 32 for drums) on channels lacking reverb events, ensuring tracks never play back bone-dry.
    6. **Acoustic Sweet-Spot Octave Clamping**: Folds harsh outlier notes above note 88 (E6) down by 1 octave for acoustic piano, organ, and string samples, avoiding shrill FM aliasing.
    7. **Sluggish Tempo Normalization**: Configurable `TempoMultiplier` and `AutoNormalizeSluggishTempo` to double half-time or dragging tempos (< 68 BPM) on dense rhythmic sequences.
- **Batch Converter Intelligence Controls**:
  - Added "Automated Remapping Engine" toggles directly in the Batch Remap modal (`index.html` & `app.js`) with all protections enabled by default.

### Fixed
- **ASUS ROG Ally Header Bar Clearance**:
  - Permanently removed the obsolete `Quick:` GM dropdown from the top navigation bar, guaranteeing that all buttons (`Library`, `Load`, `Folder`, `Export`, `Batch`, `About`) fit cleanly without clipping or wrapping on ASUS ROG Ally at 100%, 125%, and 150% scaling.

### Fixed
- **Top Header Bar Fit for ASUS ROG Ally & Handheld Displays**:
  - Restructured top navigation toolbar (`index.html`) to fit 720p / 1080p @ 150% Windows scaling (1280x720 effective resolution) on ASUS ROG Ally and similar handheld devices without clipping buttons or generating horizontal overflow.
  - Restricted the redundant `Quick:` GM dropdown to ultra-wide displays (`2xl:` >= 1536px), instantly reclaiming 180px of horizontal breathing room.
  - Refined button padding, compact icon-first labels with responsive text visibility, and constrained Port select width (`max-w-[110px]` to `[160px]`), ensuring `Library`, `Load`, `Folder`, `Export`, `Batch`, and `About` buttons remain 100% visible, accessible, and aligned.
- **Electric Grand Piano GM Remapping (Voice 00 Grand Piano)**:
  - Fixed GM Program 2 (Electric Grand Piano / Yamaha CP-80) remapping from PSS-790 Voice 01 (FM Electric Piano 1) to Voice 00 (AWM Acoustic Grand Piano).
  - Resolved harsh, metallic, tinny playback in acoustic ballads including *The Greatest Showman - Never Enough*, *Evanescence - My Immortal*, *Alan Walker - Faded*, and *Celine Dion - My Heart Will Go On*.
- **The Greatest Showman "Never Enough" PSS-790 Edition**:
  - Created full orchestral `PSS-790 Ready` multi-timbral arrangements in `PSS-790 Midi\Never Enough.mid` and `PSS-790 Midi\Greatest Showman Theme - Never Enough.mid` featuring warm Grand Piano, Bowed Contrabass, Strings, Flute, French Horn, Timpani, Harp, Tubular Bells, and Yamaha PSS-790 Drums.

## [1.8.5] - 2026-11-16

### Fixed
- **Clean Song Switching & Playback Lifecycle**:
  - Resolved track switching bug where selecting another song during playback would carry over the previous song's playback timestamp, causing the newly loaded song to play from the middle rather than starting at `00:00`.
  - Updated `UiBridge.cs` `ReapplyRemapping(bool preservePosition = false)` to restrict position preservation strictly to real-time mixer adjustments (voice overrides, polyphony guard, and voice resets). Loading a new file or take now always stops the previous song cleanly, issues hardware panic note-offs, and resets the playback head to `00:00`.
  - When a song is playing, clicking another song in the library or selecting one from the quick dropdown immediately silences the old song and starts playing the new song from the beginning (`00:00`).
  - Clicking the currently playing song in the library does not interrupt active audio, while double-clicking or pressing `Enter` restarts it from `00:00`.
  - Single-clicking songs while stopped or idle loads them in stopped mode at `00:00` with full metadata and channel strips ready.
  - Arrow Up/Down keyboard navigation in the library while playing scrolls the list and moves the selection highlight without disrupting active audio until `Enter` is pressed.

## [1.8.4] - 2026-11-16

### Fixed
- **16-Channel Real-Time Activity LEDs**:
  - Replaced uncalled DryWetMidi `Playback.EventCallback` with real-time `Playback.EventPlayed` event subscription in `MidiPlayer.cs`.
  - Mixer channel LEDs (CH 1–CH 16) now illuminate in real-time with vibrant green (melodic) and amber (drums) lights as notes are dispatched to MIDI hardware.
  - Implemented multi-note polyphonic tracking so chords keep channel LEDs illuminated until the final note in the chord is released.
  - Added 120ms visual peak-hold decay in `app.js` (`updateChannelLed`), guaranteeing that rapid staccato hits, fast hi-hat patterns, and 32nd-note rolls produce a crisp, punchy, clearly visible flash on high-refresh and 60Hz handheld screens.
  - Added `clearAllChannelLeds` on stop, pause, and library reload to immediately clear any active channel indicators.
- **Hardware Mute & Solo Channel Isolation**:
  - Introduced `FilteringOutputDevice` wrapping the MIDI output stream to transparently filter out `NoteOn` and `NoteOff` events on muted or un-soloed channels during playback.
  - Retains background control parameters (Volume, Pan, Program Change, Pitch Bend) so unmuting channels transitions smoothly without voice or pitch glitches.
  - Immediately silences currently sounding notes and dims channel LEDs when a channel is muted or excluded during solo.
- **Asynchronous UI Bridge Dispatching**:
  - Updated `UiBridge.SendToJs` to use asynchronous `Dispatcher.BeginInvoke` when called from background multimedia playback threads, preventing UI lockups and eliminating MIDI playback timer jitter under heavy note traffic.

## [1.8.3] - 2026-11-16

### Fixed
- **Real-Time Playback Progress Scrubber & Time Display**:
  - Implemented 100ms high-resolution timer (`_progressTimer`) in `MidiPlayer.cs` providing continuous, butter-smooth position updates during playback.
  - Resolved frozen progress slider and `00:00` timer display during MIDI output.
  - Enhanced scrubber interaction with live time previews while dragging and clean seek-on-release to prevent MIDI serial buffer congestion.
- **Asus ROG Ally & Handheld Viewport Fit (Complete 16-Channel Visibility)**:
  - Compact, height-optimized Transport Deck and 16-Channel Mixer cards saving over 220px of vertical screen space.
  - All 16 channels (CH 1 through CH 16) now fit gracefully on 720p, 800p (Steam Deck), and 1080p @ 150% Windows scaling without slicing off Channels 9–16.
  - High-visibility, touch-friendly scrollbar styling with cyan hover glow.
- **Roland GS & Yamaha XG Drum Bank Detection (Fixes *Children*)**:
  - Pre-scans for Bank Select `CC 0 == 127` or `128` (standard GS/XG drum bank declaration).
  - Prevents auxiliary drum channels (such as Channel 16 TR-909 dance kits in *Children.mid*) from being misclassified as melodic tracks and converted into twangy steel guitar notes.
  - Automatically merges auxiliary drum tracks onto Channel 16 with Chart 1 note translation (punchy kick & snare drums).
- **Physical Multisample Range Octave Folding (C2–C7 / Notes 36–96)**:
  - Folds melodic notes outside the PSS-790's physical 61-key multisample range by octaves (`note < 36` folds up, `note > 96` folds down).
  - Preserves harmonic pitch class while preventing sub-audible dropouts on low bass notes (e.g., note 29 in *Everytime* & *Children*) and high-frequency FM aliasing squeals (e.g., note 115 in *Everytime*).
- **Acoustic Orchestral Celesta Voicing (Fixes *Everytime*)**:
  - Remapped GM 8 (Celesta) to PSS-790 Voice 43 (`GLOCKENSPIEL`), eliminating the harsh 2-operator FM buzzer of Voice 7 and providing a warm, delicate acoustic chime for piano ballad intros.

## [1.8.2] - 2026-11-16

### Added
- **Authentic Yamaha PSS-790 Windows Application Icon & Favicon**:
  - High-resolution multi-frame `.ico` (`app.ico`) with 7 standard mipmapped resolutions (`256x256`, `128x128`, `64x64`, `48x48`, `32x32`, `24x24`, `16x16`).
  - Embedded into the native Windows Win32 PE header for Windows Explorer, Desktop shortcuts, Taskbar, and Alt-Tab switcher.
  - Safe in-memory manifest resource stream loading in WPF (`MainWindow.xaml.cs`) to prevent single-file XAML URI resolution crashes.
  - Dedicated browser favicon for WebView2.
- **Library Alignment & Sync System (Sync Folders)**:
  - Dedicated **Sync** button in the sidebar footer right beside **Refresh**.
  - Interactive diff analysis modal scanning both directories to detect:
    - 📥 **Missing PSS Files**: Newly added GM songs awaiting conversion.
    - 🔄 **Outdated PSS Files**: GM source files modified after their PSS conversion.
    - 🗑️ **Orphan PSS Files**: Ghost files in `PSS-790 Midi` whose GM original was renamed or deleted.
  - Incremental, non-destructive execution with live progress reporting, automatic pruning of orphaned keys in `VoiceOverrideStore`, and cleanup of empty orphan directories.
  - Optional checkbox to force re-convert the entire library with the latest hardware rules.
- **Real-Hardware Serial DIN Buffer & Voice Protections**:
  - **Foreign SysEx Stripping**: Filters Roland GS and Yamaha XG System Exclusive reset dumps (which can burst 250+ messages at once), preventing receive FIFO buffer overruns (`bu full` lockups) across 31,250 baud serial DIN cables.
  - **Dynamic RPN 0,0 Pitch Bend Sensitivity**: Pre-scans controller streams for Registered Parameter Number pitch bend sensitivity declarations. Retains full 1:1 scale factor for $\pm 12$-semitone octave slides (e.g., *The Moon.mid* intro), while scaling standard $\pm 2$-semitone GM bends by 1/6 for the PSS-790's fixed 12-semitone pitch wheel.
  - **Missing Program Change Auto-Initialization**: Injects `ProgramChangeEvent(3)` (Voice 00: `PIANO`) at Tick 0 on active melodic channels lacking an initial voice assignment, preventing voice bleeding from prior songs.
  - **Extended Percussion Fallbacks**: Musical translation for Roland GS / GM extended percussion notes outside the 35–81 range (slaps &rarr; rimshots, sticks &rarr; woodblocks, shakers &rarr; maracas, bell trees &rarr; triangles, surdos &rarr; bass drums).
  - **Overlapping Same-Pitch Note Clamping**: Automatically truncates earlier same-pitch notes on identical channels if their duration overlaps a subsequent Note-On, preventing vintage voice-stealing circuit desynchronization.
  - **Zero-Duration Clamping**: Enforces a minimum note length of 1 tick to prevent hardware hanging notes.
- **Format-Aware 16-Channel Mixer & Voice Inspector**:
  - Inspecting native PSS-790 files correctly displays true Chart 2 hardware voices (e.g., `PIANO`, `VIOLIN 1`, `ELEC BASS 1`) and identifies Channel 16 as fixed rhythm, while GM files display General MIDI instrument labels.
- **Single-File Self-Sufficiency & Asset Cache Clearing**:
  - Embedded all WebUI assets as embedded resources inside `PSS790Player.exe` with automatic fallback extraction, ensuring the `.exe` is 100% standalone and portable.
  - Added automatic WebView2 HTTP disk cache clearing on startup and asset cache-busting so updates load immediately without stale browser cache retention.

## [1.8.1] - 2026-11-16

### Added
- **1-Click Windows SmartScreen Unblocker & Setup Guide**:
  - Added `Launch-PSS790.bat` to eliminate Microsoft Defender SmartScreen prompts on Windows 11 / Asus ROG Ally by automatically clearing the browser "Mark of the Web" (`Zone.Identifier`) before launching.
  - Added `ASUS_ROG_ALLY_SETUP.txt` companion quick-start guide explaining 1-tap launching, manual unblock, and Micro-SD / USB transfer tips.
  - Updated GitHub Actions automated release pipeline to bundle both files inside `PSS790Player-win-x64.zip` and publish them as standalone release assets.

## [1.8.0] - 2026-11-16

### Added
- **Asus ROG Ally Z1 Extreme & Handheld Touch Optimizations**:
  - **Fixed Viewport Architecture (`h-screen overflow-hidden`)**: Eliminated outer page scrolling completely. The app operates as a locked, full-viewport audio workstation matching standard professional DAWs.
  - **Independent Two-Pane Scrolling**:
    - **Left Sidebar**: 100% height pane (`h-full flex flex-col`) where only the tree container scrolls internally. The sidebar header, search input, docked batch action bar (`📦 Move`, `🗑️ Delete`), and refresh footer remain **100% visible on screen at all times without window scrolling**.
    - **Right Workspace**: Dedicated scrollable deck (`flex-1 min-w-0 h-full overflow-y-auto`) for the transport deck, 16-channel mixer, and inbound signal monitor. Scrolling the mixer never shifts or conceals the library sidebar.
  - **Compact Single-Row Header**: Redesigned navigation header (~46px) with responsive icon badges that cleanly fit on $1097\text{px}$–$1280\text{px}$ screens without wrapping.
  - **Touch Hit Target Optimization**:
    - Checkbox hit zones enlarged to $\ge 36\text{px}$ and automatically displayed on touchscreens without requiring hover.
    - Mixer and tempo range slider thumbs enlarged to $22\text{px}$ for effortless finger dragging.
    - Kinetic 120Hz smooth scrolling enabled via `touch-action: pan-y`.
    - Modal dialogs fitted with `max-h-[90vh] overflow-y-auto` to prevent off-screen clipping when on-screen touch keyboards appear.
  - **WPF Handheld Display Scaling**: Updated `MainWindow.xaml` startup defaults to `Width="1280" Height="720" MinWidth="960" MinHeight="480" WindowState="Maximized"`, preventing titlebar/taskbar clipping on 7-inch 150% scaled displays.

## [1.7.1] - 2026-11-16

### Fixed
- **Persistent Viewport-Pinned Quick-Pick Library & Batch Bar**:
  - Pinned the quick-pick library file browser to viewport height (`h-[calc(100vh-6.5rem)] sticky top-[80px]`).
  - Added flexbox shrink-protection (`shrink-0`) to the sidebar header, search bar, batch operations bar (`#sidebarBatchBar`), and bottom refresh/status footer.
  - Set the tree container (`#treeContainer`) to `flex-1 min-h-0 overflow-y-auto`, ensuring the multi-select move and delete options and library footer are always immediately visible on screen regardless of monitor resolution, laptop screen height, or Windows display scaling, eliminating window scrolling.

## [1.7.0] - 2026-11-16

### Added
- **Interactive Drag & Drop File & Folder Management**:
  - Drag individual songs or multiple selected songs directly into any folder header, root library group, or category root.
  - Drag entire folders (and all nested subtrees) into other folders or root directories with instant reorganizational drops.
  - Active drop targets illuminate with cyan outlines (`ring-2 ring-cyan-400 bg-cyan-950/60`) for intuitive visual feedback.
  - Automatic circular drag prevention: moving a folder into itself or its own descendant subfolder is cleanly blocked.
- **Multi-Select Checkboxes & Batch Actions**:
  - Checkboxes added to song rows, supporting single-click toggles and `Shift + Click` range selections.
  - New multi-select mode toggle button (`☑`) in the sidebar header to reveal checkboxes across all files.
  - Docked batch action bar showing selected count, `All` (toggle select all visible), `Clear`, `📦 Move`, and `🗑️ Delete`.
- **Batch Move & Batch Delete with Mirrored Counterparts**:
  - **Batch Move**: Relocate multiple selected songs simultaneously to any folder, with optional mirrored relocation of linked counterpart files and automatic `VoiceOverrideStore` key migrations.
  - **Batch Delete**: Permanently delete multiple selected songs in one operation, with detection and optional removal of matching counterpart songs in the mirrored library.

## [1.6.1] - 2026-11-16

### Fixed
- **Quick-Pick Tree Population & Asset Synchronization**:
  - Restored full backward compatibility for `tree.folders` in library data serialization, populating `.files` and `.count` on flat folder entries to prevent undefined property errors.
  - Ensured WebUI distribution assets (`app.js`, `index.html`) synchronize cleanly into the release distribution folder.
  - By default on initial launch, root library songs are expanded and immediately playable while custom game subfolders remain neatly collapsed.

## [1.6.0] - 2026-11-16

### Added
- **Hierarchical Recursive Subfolder Tree**:
  - Replaced flat directory lists with true nested recursive folder trees.
  - Subfolders (e.g. `Video Games\Amiga` and `Video Games\Arcade`) now nest cleanly beneath parent folders (`Video Games`).
  - Collapsing a parent folder cleanly conceals its entire subtree, keeping large libraries tidy.
- **Collapsible Root Library Songs Group**:
  - Direct songs in the root of `GM Midi` or `PSS-790 Midi` are neatly grouped into a collapsible `📁 (Root Library Songs)` node, preventing dozens of root songs from cluttering the sidebar.
- **Collapse All / Expand All Quick Toggle**:
  - Added dedicated `⊟` / `⊞` button in the sidebar header to collapse all or expand all folders with one click.
- **Persistent Folder State**:
  - Folders start cleanly collapsed on initial launch, with open/closed states preserved in `localStorage` across sessions.
- **Symmetrical Folder Mirroring between GM and PSS-790**:
  - Symmetrical two-way synchronization ensures directory structures in `GM Midi` and `PSS-790 Midi` remain in parity.
  - Creating a new folder in either category automatically creates the matching folder in the other.
  - Renaming a folder updates the counterpart folder on both sides of the mirror.
- **Linked Song Relocation across Mirrored Folders**:
  - When moving a song in `GM Midi`, the system automatically detects the matching optimized PSS-790 version and offers: `[x] Also move matching linked version to mirrored folder`.
  - Moving relocates both files to their respective mirrored destinations and automatically migrates relative keys in `Music\Midi\.pss790\overrides.json` for both songs.

## [1.5.0] - 2026-11-16

### Added
- **Right-Click Library File Management & Context Menu**:
  - Floating dark-mode context menu accessible via right-click across all songs, folders, category headers, and empty space in the Quick-Pick tree.
  - **Add Folder**: Create new subdirectories directly within `GM Midi` or `PSS-790 Midi` (or nested inside existing folders). Empty folders are preserved and visible in the tree for easy organization.
  - **Move to Folder**: Reorganize songs into any existing subfolder or back to the category root via a dedicated destination picker modal.
  - **Rename (Songs & Folders)**: Fast in-place renaming dialog. For song files, the `.mid` extension is hidden during editing to prevent accidental loss, automatically re-attaching upon save.
  - **Delete with Linked PSS-790 Pair Detection**:
    - Delete songs and folders with clear confirmation dialogs.
    - When deleting a General MIDI song, the system automatically checks `PSS-790 Midi` for matching optimized counterparts (exact name or `_PSS790` suffix) and presents a checkbox: `[x] Also delete matching PSS-790 version`.
    - Deleting purges corresponding custom voice assignments from `overrides.json` to prevent orphaned metadata.
  - **Automatic Voice Override Migration**:
    - Moving or renaming songs or folders dynamically transposes relative library keys in `Music\Midi\.pss790\overrides.json`, ensuring custom instrument tweaks are never lost during reorganization.
  - **Reveal in File Explorer**:
    - Context menu option instantly opens Windows Explorer with the target file or folder selected.

## [1.4.0] - 2026-11-16

### Added
- **Quick-Pick Folder Tree Sidebar & Jukebox Mode**:
  - Docked collapsible folder tree sidebar (290px) docked to the left of the Player & Remapper tab, with smooth animated transitions.
  - Recursive library scanning of both `Music\Midi\GM Midi` and `Music\Midi\PSS-790 Midi`, supporting game OST folders and nested subdirectories (e.g., `Doom\`, `Monkey Island\`, `Duke Nukem\`).
  - Real-time search filter with instant matching across song titles and subfolder names, automatic expansion of folders containing matches, and a 1-click clear button.
  - Split-click interaction: Single-click loads song metadata, duration, and channel strips in idle state for inspection/tweaking; double-click or `Enter` plays immediately.
  - Visual status cues: Active song highlighted with playing indicator (`🔊`), selected song with inspection indicator (`▶`), and format tags (`[PSS]` emerald / `[GM]` indigo).
- **Portable Per-Song Voice Override Memory**:
  - Persistent storage in `Music\Midi\.pss790\overrides.json`, keeping custom instrument assignments portable alongside the user's MIDI library.
  - Saved voice overrides automatically restore to the mixer dropdowns whenever a song is loaded.
  - "Reset to GM Voices" action in the mixer header to instantly clear custom overrides on disk and return to automatic GM-to-PSS-790 voice remapping.
- **Media Player Keyboard Navigation**:
  - `Space`: Play / Pause toggle.
  - `Escape`: Stop & Panic (kills sounding voices and sends All Notes Off).
  - `Arrow Up` / `Arrow Down`: Browse previous/next song in the visible library tree.
  - `Enter`: Play currently selected song.
  - `Arrow Left` / `Arrow Right`: Seek backward/forward 5 seconds.
  - `Ctrl+B`: Toggle quick-pick sidebar open/closed from anywhere.
  - Smart input guard: Arrow keys, Space, and Enter remain functional inside text fields without triggering media playback.

## [1.3.2] - 2026-11-16

### Fixed
- **Fine-Tooth Comb MIDI Audit & Reverse Remapping Corrections**:
  - Corrected `Constants.Pss790VoiceToGmMap` for Voices 36–99 against Page 41 Chart 2: Fixed critical discrepancy where Voices 36–99 previously mapped to incorrect instruments (e.g., Orchestra Hit mapping to Gunshot, Harmonica mapping to Applause, Timpani mapping to Atmosphere, Electric Bass mapping to Koto).
  - Corrected `Constants.Pss790ToGmDrumMap` for all 50 percussion sounds (Chart 1 Notes 36–85): Fixed note offsets where Note 36 (Bass Drum Reverb) and Notes 40–43 (Synth Toms) mapped to acoustic snares instead of proper kicks and toms.
  - Symmetrical Pitch Bend Scaling in ReverseRemapper: Added reverse scaling factor (6.0x, clamped to 0–16383) so recorded pitch bends from the PSS-790's +/- 1 octave wheel reproduce with standard depth on General MIDI synths (+/- 2 semitones).
  - Dual-Action Panic & Silence: Augmented `SendPanicNoteOff` with broadcast of CC 123 (All Notes Off) across all 16 channels alongside explicit Note-Off commands for active sounding voices.

## [1.3.1] - 2026-11-16

### Changed
- Streamlined GitHub release notes generation: Releases now display an isolated, focused summary of app changes for that specific version with zero links to the main changelog file or commit diffs.

## [1.3.0] - 2026-11-16

### Added
- **Native 1:1 PSS-790 Capture (`SaveNativeTake`)**:
  - Direct 1:1 preservation of takes recorded from the Yamaha PSS-790.
  - Automatically injects the non-destructive `PSS790_REMAPPED:v1` marker into Track 0.
  - Saves directly into `Music\Midi\PSS-790 Midi\`.
  - Bypasses destructive GM remapping (preserves native Channel 16 drums, Chart 1 percussion notes, Chart 2 programs, and native $\pm 1$ octave pitch bends).
- **Reverse Remapper (`ReverseRemapper.cs`)**:
  - Translates PSS-790 native takes to standard General MIDI for export to modern DAWs (Ableton, FL Studio, Logic, Reaper) and PC media players.
  - Relocates Channel 16 drums &rarr; Channel 10.
  - Translates Chart 1 percussion note numbers (36–85) &rarr; Standard GM drum notes (35–81) via `Pss790ToGmDrumMap`.
  - Translates Chart 2 Program Change bytes &rarr; Standard GM Instrument Numbers (0–127) via `Pss790MidiProgramToGmMap`.
  - Strips PSS-790 metadata markers and exports directly to `Music\Midi\GM Midi\`.
- **Refined Studio Take Actions UI**:
  - `⚡ Save Native (PSS-790 Ready)`: Direct 1:1 save without remapping.
  - `🎵 Export to General MIDI (DAW/PC)`: Reverse conversion for PC/DAW compatibility.
  - `🎧 Send to Player (Audition)`: Immediate handoff to Tab 1 in Passthrough Mode.

## [1.2.0] - 2026-11-16

### Added
- **MIDI Recording Studio (2nd Tab)**: Dedicated recording workstation transforming the player into a bidirectional DAW for the Yamaha PSS-790.
- **Top-Level Tab Switcher**: Seamless switching between `Player & Remapper` and `MIDI Studio` with live recording status badges.
- **Live MIDI Input Discovery**: Real-time port discovery and selection for external USB-MIDI keyboards, controllers, or the Yamaha PSS-790's MIDI OUT.
- **Recording Transport**:
  - Sample-accurate recording engine powered by `Melanchall.DryWetMidi.Multimedia.Recording`.
  - Prominent glowing record button with pulsing animation during live capture.
  - Digital timer displaying elapsed time (`00:00:00.0`) and musical bar/beat counters (`BAR 01 : 1`).
  - Configurable tempo (40 to 240 BPM) with synchronized slider and number inputs.
  - 1-Bar (4 beat) visual count-in countdown banner before recording starts.
  - Integrated Web Audio metronome click track (accented high click on beat 1).
- **Anti-Feedback Loop Guard**: Software MIDI Thru is disabled by default with an explicit opt-in toggle to safeguard against destructive feedback loops when connected to the PSS-790's soft-thru merger.
- **16-Channel Inbound Signal Monitor**:
  - Live DAW-style channel meter cards across all 16 MIDI channels.
  - Real-time LED activity meters illuminating on inbound `NoteOnEvent` with velocity scaling.
  - Inbound live ticker showing active channel and note data.
- **Take Management & 1-Click Post-Recording Actions**:
  - Quick audition preview player to listen to the captured take before saving.
  - **Save to PSS-790 Midi**: Automatically remaps drum notes (Chart 1), translates voices (Chart 2), scales pitch bends (1/6), clamps percussion decays, embeds `PSS790_REMAPPED:v1`, and saves to `Music\Midi\PSS-790 Midi\`.
  - **Save to GM Midi**: Saves raw uncompressed take directly into `Music\Midi\GM Midi\`.
  - **Send to Player**: 1-click handoff transferring the recorded take into Tab 1 for immediate playback on the PSS-790 and live 16-channel voice overriding.

## [1.1.0] - 2026-11-16

### Added
- Dedicated User MIDI Library: Automatically creates and monitors `C:\Users\%USERNAME%\Music\Midi\` with subfolders:
  - `GM Midi`: Input folder for raw General MIDI files.
  - `PSS-790 Midi`: Output and storage folder for converted, PSS-790-ready files.
- One-Click "Open Library" button in the application header to instantly launch Windows Explorer to the library folder.
- Non-destructive MIDI marker (`PSS790_REMAPPED:v1`) embedded into converted files.
- Smart Format Detection and Idempotent Passthrough: Automatically detects if a file is already formatted for the PSS-790, bypassing remapping to prevent destructive double pitch-bend scaling and voice translation.
- UI Format Indicators & Badging:
  - Song header displays format badges: `🎵 GM (Auto-Remapping Active)` or `⚡ PSS-790 Native (Direct Passthrough)`.
  - Library dropdown categorizes songs into distinct optgroups with format icons.
- Automated library rescan on launch and immediately following file conversions.

## [1.0.0] - 2026-11-16

### Added
- Standalone Windows desktop player and remapper for the PSS-790 keyboard synthesizer.
- High-performance .NET 8 multimedia MIDI playback engine utilizing low-latency hardware USB-MIDI scheduling.
- Automatic channel routing: remaps General MIDI percussion from Channel 10 to Channel 16.
- Percussion note conversion from General MIDI drum map to PSS-790 percussion map (Chart 1).
- Melodic voice translation: maps General MIDI instruments (0-127) to PSS-790 preset voices (00-99) via non-linear Program Change mapping (Chart 2).
- Real-time 16-channel voice override selector to customize instrument assignments on the fly.
- Pitch bend 1/6 scaling to match the fixed +/- 1 octave pitch bend range of the PSS-790.
- Smart Polyphony Optimizer: protects melody and harmonic parts by clamping percussion decay and culling incidental percussion during dense passages.
- Unsupported controller filtering (CC whitelist: 1, 7, 91) and aftertouch stripping to prevent buffer overruns (`bu full`).
- Active note tracking and explicit individual Note-Off panic execution on stop/pause to prevent hanging notes.
- Export functionality to save remapped MIDI files for standalone storage or playback.
- Batch remapper utility for processing folders of MIDI files.
- Modern dark-mode DAW-inspired user interface styled with Tailwind CSS, glowing real-time note meters, and custom volume faders.
