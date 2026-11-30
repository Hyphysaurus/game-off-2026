# Simulated opening playtest — 29 November 2026

The opening's timing safeguards work in the tested route. Readability still needs a focused pass before a fresh-player demonstration: the interaction outline cannot load, the flashlight's floating discovery label is missing at a tested usable position, and the monster reveal is obstructed from the starting area.

## Method and limits

Three editor Play Mode runs in Greybox, including two at 1920×1080. Tested New Game, the initial growth, idle/pause timing, monster sequence, flashlight and paper-plane collection, save progression and intro skip. Used the current yellow-shirt character. Reviewed captured frames separately from automated assertions.

This is a scripted integration playtest, not an independent first-time human playtest. The script awakens the first core directly and invokes its normal interaction; it does not solve the flashlight-turntable puzzle. It waits at the starting area for the encounter. Pickup checks teleport the player and set a fixed camera; enemies are disabled for those isolated checks. The flashlight uses the normal Interactor.OnInteract dispatch, but no physical keyboard press. Plane collection calls its component directly. The away-from-bed check moves the player temporarily and queries eligibility rather than walking a route. These tests cannot establish how easily a new player discovers the mechanics or how aiming feels during ordinary movement.

Raceway, Flat Zone, sustained gliding, combat, controller input, star celebrations and a standalone build were not retested in this pass. Editor timing is not a performance benchmark. Only test tooling and this report were changed during this review; gameplay fixes remain for assessment.

## Findings, in recommended patch order

### 1. High priority: the interaction outline is unavailable

Confirmed by both Unity's import log and a runtime Resources.Load<Material>("InteractionOutline") check. The material's metadata has a 33-character GUID; Unity rejects it and ignores the asset. InteractionOutline then silently skips rendering when loading fails. This is a concrete reason the intended stronger outline does not appear.

Recommendation: repair the metadata identifier, reimport, then verify actual rendered edges on a flashlight, paper plane and life-size floor pickup. A successful material-load assertion alone is not visual verification.

Evidence: Assets/_Game/Resources/InteractionOutline.mat.meta; Logs/Onboarding-editor.log; first assertion in Logs/onboarding-playtest.txt.

### 2. High priority: the monster reveal can trigger from an obstructed starting view

The encounter correctly waits for quiet play, but the player can remain beside the initial box and still satisfy its proximity rule. Captures roughly two and four seconds into the reveal show cardboard covering most of the monster. The second image has the line announcing the monster while only a small dark shape/red glow is visible. The ordinary “E — TOO BIG TO HOLD” prompt also remains on-screen during the cinematic.

Recommendation: retain the delay, but require a deliberate approach into a clear viewing area or use a verified clear camera pose. Suppress ordinary interaction prompts during the reveal. Simply adding more delay will not repair this framing.

Evidence: [early reveal](../Logs/onboarding-monster.png), [later reveal](../Logs/onboarding-monster-late.png). The normal camera remained active through this sequence; the fixed pickup camera is installed afterward.

### 3. Medium priority: flashlight discovery and interaction disagree

At the life-size fixture position, the camera centers the opening flashlight and the normal interaction selects it with “Pick up flashlight.” Dispatching that interaction successfully picks it up. However, PickupGuide.VisibleTarget remains null, so its floating object label is absent. A nearby “Dark. Shine your light on it.” message initially suppresses labels intentionally. The missing label persisted when checked one second after that message stopped rendering; the toast system was still in its spacing interval. That is longer than the guide's 0.2-second scan interval. The guide's exact rejection condition is not yet isolated, and ordinary walking/camera configurations need comparison before broadening the claim.

Recommendation: diagnose the discovery guide's eligibility/line-of-sight decision against the successful interaction target. Make both systems agree on which visible object is usable. Do not increase pickup reach based on this test: pickup succeeded here.

Reproduction fixture: player approximately (-1, 0.41, -51.01), camera (9, 20.12, -56), looking toward the flashlight's bounds center. The camera overlaps part of the life-size character in this artificial setup; do not treat that obstruction as an independently reproduced normal-camera bug.

Evidence: [flashlight before pickup](../Logs/onboarding-flashlight-quiet.png), diagnostics in Logs/onboarding-timeline.txt. The earlier portrait pass selected a different object and is not sufficient evidence of a general targeting failure.

### 4. Medium priority: the plane's words are clearer than the plane

The floating “PAPER PLANE / Pick up to glide” label and ordinary “Take the paper plane” prompt both identify the correct object at the tested bed position. Collection grants gliding and removes the display. Visually, however, the plane is a dark brown silhouette on dark bedding, while the nearby glowing core dominates the frame. The caption succeeds; the physical prop still reads poorly.

Recommendation: make the paper noticeably lighter, verify the material actually receives the intended readability treatment, and compare it beside the core with the repaired outline. Prefer a clear paper silhouette over adding another tutorial message.

Evidence: [plane before pickup](../Logs/onboarding-paper-plane.png). This screenshot uses a fixed test camera; the darkness and contrast are observed, while natural approach/discovery remains untested.

## What worked

- New Game starts small with a dormant core, with no monster interruption during wake-up.
- The growth objective appears before the under-bed objective; the first growth completes it.
- Growth arms the encounter without immediately taking the camera.
- A three-second simulated pause does not advance its eligible-play timer. The away-from-bed eligibility check rejects a distant player.
- The monster waits for at least twelve eligible play seconds and does not interrupt the shift lesson. In both instrumented runs it started approximately 31.5 seconds after growth verification, including the intentional pause and intervening lessons; this is not a fixed promised duration for all players.
- No more than one toast card was active at once. This does not mean only one total HUD element was visible; the cinematic interaction prompt is a counterexample.
- The encounter completes and makes the under-bed dart gun available.
- Normal flashlight interaction succeeds from the landscape fixture. Its temporary discovery materials restore after pickup.
- Plane discovery and collection work in the fixture.
- A synthetic save with a later objective completed recognizes the new earlier growth step as done. This is not a complete Continue/load regression test.
- Intro skip returns control, and a second New Game resets the encounter and opening objective.
- All three save slots' stored progress/seen keys and active slot were restored and verified after each run. The backup was removed only after successful verification; Play Mode was stopped.

## Evidence and test interpretation

The final run records 26 passing checks and two failures. These checks are not independent measures of overall game quality: several cover the same flow, and visual problems such as the blocked monster shot are separate findings. The two failed assertions are outline material loading and flashlight label recovery.

- Latest assertions: Logs/onboarding-playtest.txt
- Timed state changes and pickup diagnostics: Logs/onboarding-timeline.txt
- Earlier runs: Logs/OnboardingReview-pass1 and Logs/OnboardingReview-pass2
- Reusable editor test: Assets/Editor/OnboardingPlaytest.cs
- Scene audit/request entry point: Assets/Editor/OnboardingReview.cs

The test tooling compiled successfully. Unity also logged existing Fast Script Reload editor exceptions about button-text length and licensing/network warnings; those were not treated as gameplay failures. No release-performance claim is made.

Suggested next batch: repair the outline, fix the reveal's sightline and prompt suppression, reconcile flashlight discovery, then brighten the plane. Repeat this same opening test afterward, followed by an ordinary movement/input pass. Keep the current pacing changes unless the next observation provides a reason to change them.
