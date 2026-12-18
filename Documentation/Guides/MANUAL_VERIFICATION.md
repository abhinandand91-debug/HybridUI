# Manual verification (Phase 1)

The automated suites run in batchmode, which cannot check real pointer and keyboard input, what is drawn on screen, or Profiler and Frame Debugger data. This checklist covers those gaps with the verification scene. Record a run in `Documentation/Technical/TEST_RESULTS.md` only after you have done it: Unity version, platform, date, and pass or fail per step.

## Setup
1. Open the project in Unity 6000.3.10f1, or in 2022.3.62f3 for the compatibility run.
2. Open `Assets/HybridUI/Samples/HybridVerification/HybridVerification.unity`. If the scene is missing, run **Tools > HybridUI > Build Hybrid Verification Scene**. Rebuilding replaces the scene after asking and keeps the assets in `Generated/`.
3. Check the scene contents:
   - `HybridUIRoot` has the `uGUI` and `UI Toolkit` backends, each with a `Layer screen` and a `Layer dialog`.
   - `EventSystem` uses `StandaloneInputModule` (the project uses the old Input Manager).
   - `Verification Panel` has **Install = Both**.
4. Enter Play Mode. The IMGUI control panel appears at the top left. It belongs to neither backend.

Key to the views: the **uGUI** view has an orange panel titled "uGUI"; the **UI Toolkit** view has a blue panel titled "UI Toolkit". Both have a dimmed full-screen backdrop.

## Checklist
| # | Action | Expected |
|---|---|---|
| 1 | Backend **Auto**, **Open screen** | The orange uGUI view fades in. Decision shows `ProjectDefault`. Hooks show `Created, Bound, Showing, Visible`. |
| 2 | Click **Confirm** with the mouse | The view fades out. Result is `Completed (True)`. Hooks end with `Hiding, Hidden, Unbinding, Destroyed`. |
| 3 | Backend **Auto**, **Open dialog** | The blue UI Toolkit view fades in. Decision shows `CategoryDefault`. |
| 4 | Click **Cancel** with the mouse | Result is `Completed (False)`. |
| 5 | Open the dialog, then press Tab or the arrow keys and Enter on its buttons | Keyboard and navigation work on UI Toolkit buttons. *Expected gap:* focus can move into a view while it is non-interactable during a fade (see Known limits). |
| 6 | Open the screen twice with **Complete** in between | The second open reuses the pooled view (CacheOne). No flash of the old message. |
| 7 | **uGUI**, Open screen; then **UI Toolkit**, Open dialog | The blue dialog is drawn **above** the orange screen, and clicks reach only the dialog. |
| 8 | Dismiss both. **UI Toolkit**, Open screen; then **uGUI**, Open dialog | The orange dialog is drawn **above** the blue screen, and clicks reach only the dialog. |
| 9 | **uGUI**, Open screen; then **UI Toolkit**, Open screen | Console shows **one** warning that layer 'screen' has uGUI and UI Toolkit views. Draw order between the two is not defined. |
| 10 | Open the screen, click **Confirm** quickly during the fade-in | Nothing happens until the fade ends (input is blocked while showing). |
| 11 | Open the dialog, press **Cancel lifetime** | Result is `Cancelled`. The view disappears without errors. |
| 12 | Open the screen and the dialog, press **Destroy root** | Both close and the panel shows "HybridUIRoot destroyed". No errors in the Console. |
| 13 | Exit Play Mode, set **Install = UGUIOnly**, repeat 1–4 | Everything uses uGUI. Decision shows `OnlyCandidate`. |
| 14 | Set **Install = ToolkitOnly**, repeat 1–4 | Everything uses UI Toolkit. |
| 15 | Frame Debugger with steps 7 and 8 open | Record the draw order of Canvas and panel batches. This is the first evidence for drawing order (ADR-0009). |
| 16 | Profiler (Deep Profile off), open and close the dialog 20 times | Record GC Alloc per open and close on each backend. Phase 1 makes no performance claim; this is a baseline for Phase 3. A scripted counterpart is `ProfilerBaselineTests` (explicit; run with `-testFilter HybridUI.Tests.ProfilerBaselineTests`, without `-nographics`): 20 cycles per backend plus an idle control sample, counters logged with the prefix `[HybridUI baseline]`. Batchmode records no draw-call or SetPass counters. |

## Phase 2 step 1: screen stack and back (ADR-0010)
| # | Action | Expected |
|---|---|---|
| 17 | **uGUI**, Push screen; **UI Toolkit**, Push screen | The first screen fades out as the second fades in. Stack shows 2. Console: **no** same-layer warning (the hidden screen does not count). |
| 18 | Press Escape (or Back) | The top screen fades out, the first one fades in with the same message as before. Stack shows 1. The panel's Hooks line shows the dismissed top screen (last created controller): it ends with `Hiding, Hidden, Unbinding, Destroyed`. The first screen's re-show hooks are checked by `NavigationPlayModeTests`. |
| 19 | Press Escape again | Nothing happens (bottom screen). |
| 20 | From an empty stack push twice (or from step 19, push once), then Open dialog, then Escape three times | The dialog closes first, then the top screen, then nothing more happens on the bottom screen. |
| 21 | Push three screens, Replace, then Pop to root | Replace swaps the top at once; Pop to root removes the screens above at once and fades the bottom screen in. |

## Known limits
- While a view is non-interactable, pointer input is blocked: uGUI uses `CanvasGroup.blocksRaycasts`, UI Toolkit a blocker element. Keyboard and navigation focus are not blocked on either backend.
- The automated tests check input order across backends with `EventSystem.RaycastAll` and `IPanel.Pick`, not with real clicks. Steps 7–8 are the real-input check.
- Equal sorting orders put the UI Toolkit panel first for input (spike 7a). On Unity 6 the Frame Debugger also showed the panel drawn after the Canvas at an equal order (2026-12-17); not checked on 2022.3.
- The sample views have full-screen backdrops that take pointer input on both backends, so this scene cannot show whether a non-modal view lets clicks through beside it.
