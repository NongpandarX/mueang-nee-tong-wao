# Progress — เมืองนี้ต้องเว้า (Unity demo)

Updated: 2026-10-16 (Asia/Bangkok)

## Project / integration (root agent)
- Project: Unity 6000.6.0f1 at `E:\ProjectCS`; build scene is `Assets/Scenes/SampleScene.unity`.
- Done: copied the newer export from `D:\Download\unity_export\whisper_isan` into `Assets/StreamingAssets/Models/whisper_isan/`; preserved the legacy `MySpeechModel` files and existing scene asset.
- Done: `DemoRuntimeBootstrap` starts the primitive world, player, speech provider, and shop UI when the existing scene loads; old sample canvas/cameras are disabled at runtime. Build settings already include `SampleScene`.
- Done: runtime UI uses the Thai TMP SDF font copied to Resources. Scene movement, dialogue lock/unlock, mic toggle, status/transcript, text-test route, reset and shop transaction state are wired. STT is abstracted behind `ISpeechToTextProvider`.
- Done: added root `README.md` with setup, play controls, rules, model note, test checklist, and unverified items.
- Model caveat: `whisper_isan` and `whisper_central_thai` encoder/decoder/tokenizer SHA-256 values are identical in the supplied exports; config metadata alone does not establish separately fine-tuned Isan weights.
- Environment limitation: no usable Unity Editor executable/process was available, so Unity compilation, Play Mode, real microphone/ONNX inference, and Windows build remain unverified.
- Unity follow-up (2026-10-16): user screenshot showed Safe Mode due to compilation errors. Project `Logs/Editor.log` identified `ShopDemoController.cs(386,9)` using obsolete `TMP_Text.enableWordWrapping` (CS0619); changed to `textWrappingMode = TextWrappingModes.Normal`, confirmed this API is used by the project TMP examples. The already-open Editor has not yet logged a new compile pass, so this fix still needs confirmation in Safe Mode.
- Final static check: expected scripts/model files and build-scene entry are present; agent-reported pure C# shop logic cases passed. No Unity runtime result is claimed.

- Screenshot follow-up: Unity Console showed 0 errors and 7 CS0618 obsolete-API warnings, confirming the original compiler error was resolved. Updated those calls to Unity 6 object-search APIs. A batch compile of the first API migration exited successfully; its diagnostics then identified the newer overload without `FindObjectsSortMode`, which is now used. Final import/compile after that last small API adjustment remains unconfirmed.

- Gameplay screenshot follow-up: transcript repeated `ฮัก` until the decoder token limit, matching the long dialect word-list `initial_prompt`. Reduced the copied model prompt to a neutral short Thai/Isan context; added a greedy-token repeated-pattern stop to both decoder paths and reject truncated/looping transcripts before they reach the shopping interpreter. Microphone clip limit is now 10 seconds; transcript, NPC reply, and status labels are clipped to fixed lines to stop UI overlap.
- Validation pending: changes were made while the user was in Play Mode; this environment has no matching active editor window for a fresh Play Mode or microphone retest. Reopen/reimport, test a short sentence, and confirm the transcript and layout. Model exports still have identical weights across the provided Isan/Central folders, so this mitigates loops but does not establish Isan accuracy.

- Latest screenshot follow-up: the UI reports the new repeated-output guard, while Console still shows Whisper repeating `ขอบคุณ` and an earlier sequence reaching the token limit. This confirms the safety guard works, not that speech recognition is accurate. Prompt shortening, a 10-second capture cap, and UI clipping were applied after that capture; real microphone retest is still needed.

- Added a Console diagnostic for each capture (`duration`, native sample rate, RMS and peak) to separate a silent/quiet microphone from model/decoder failure on the next retest. Final compile and voice retest remain pending; ask the user for that one Console line if repetition continues.

## Agent 1 — scene and controls
- Files created: `Assets/Scripts/Demo/PlayerAndWorldController.cs`.
- Done: idempotent runtime primitive world builder (Plane, player/NPC Capsules, counter/obstacle Cubes, five papaya Spheres, directional light); WASD movement with CharacterController collision; third-person mouse orbit camera; E interaction radius and `InteractionRequested`/`OnInteract` events; `SetLocked(bool)` pauses movement/camera and unlocks the cursor for dialogue UI.
- Done: root integration is complete; `DemoRuntimeBootstrap` attaches/builds this controller and connects `InteractionRequested` to dialogue opening plus dialogue open/close to `SetLocked(true/false)`.
- Remaining: Unity compile and Play Mode verification are pending.
- Test method: in Unity 6000.6.0f1, open `Assets/Scenes/SampleScene.unity` and press Play; verify the blue player walks with WASD, the camera orbits with the mouse, and the counter/obstacles block movement. Walk within 3.2 units of the orange NPC and press E; verify the dialogue opens, cursor is visible, and movement/camera stop. Close dialogue, verify cursor locks and controls resume; repeat E outside the radius and verify no interaction event fires.

## Agent 2 — speech / export model
- Files copied by root: `Assets/Scripts/Speech/WhisperOnnx.cs`, `Assets/Scripts/Speech/OfflineOnnxSpeech.cs`; added `Assets/Scripts/Speech/ISpeechToTextProvider.cs`.
- Done: loader detects the flat `StreamingAssets/Models/whisper_isan/` export and the original export's `onnx/` subfolder, while retaining compatibility with the existing split Tiny layout. It uses the merged decoder's 12-layer KV cache, reads language/task and the dialect `initial_prompt` via tokenizer BPE merges, and validates session names/shapes with actionable missing-file errors.
- Done: `ISpeechToTextProvider` defines the swappable transcript/status/recording/processing contract; `OfflineOnnxSpeech` implements it. The concrete component also exposes `Configure(TMP_Text, TMP_Text)` and `RecognizedText`. It captures at the microphone's supported rate, converts multichannel PCM to mono, resamples to 16 kHz, and leaves preview playback disabled by default. Root can wire `Configure`, `TranscriptReady`, and `StatusChanged` to the runtime UI.
- Remaining: Unity compilation, Play Mode microphone capture, and actual ONNX inference are unverified. A local .NET compile check was blocked at NuGet restore because network access is disabled; no source compile result is claimed.
- Test method: open Unity 6000.6.0f1, allow model load, record a short utterance, stop, and confirm model/status plus one transcript callback. Also verify speech works with a device reporting a non-16-kHz rate. Compare Central Thai and Isan utterances, but do not claim dialect-distinct weights: the two export folders' ONNX and tokenizer hashes are identical.

## Agent 3 — game state and UI
- Files: `Assets/Scripts/Demo/ShopDemoController.cs`, `PapayaShopState.cs`, and `ShopConversationInterpreter.cs`.
- Done: runtime Thai TMP Canvas loads `ThaiFont SDF` from Resources; HUD, E-interaction dialogue, mic toggle with a disabled `กำลังประมวลผล...` state, transcript/status display, text-test fallback, and reset. UI depends on `ISpeechToTextProvider`; `DemoRuntimeBootstrap` supplies the provider and wires player interaction. Economy/checkout validation and stateful Thai/Isan parsing are in separate pure C# classes.
- Verification: pure C# classes compiled in memory and passed one-utterance purchase, multi-turn purchase, price-only/no mutation, insufficient-funds/no mutation, out-of-stock/no mutation, cancellation/no mutation, unclear/no mutation, reset, and duplicate transaction checks. Unity project compilation, Canvas/play interaction, microphone capture, and real voice recognition are still unverified.
- Text-test procedure (reset between independent cases): (1) enter `ขอซื้อบักหุ่งหนึ่งลูก`; expect success, cash 30, bag 1, stock 4, quest complete. (2) enter `ขอซื้อบักหุ่ง`, then `หนึ่งลูก`; expect the same success and state. (3) enter `มะละกอราคาเท่าไหร่`; expect 20-baht reply and unchanged state. (4) enter `ขอซื้อบักหุ่งสามลูก`; expect insufficient-funds reply and unchanged state. (5) enter `ขอซื้อบักหุ่งหกลูก`; expect out-of-stock reply and unchanged state. (6) enter `ขอซื้อบักหุ่ง`, then `ยกเลิก`; expect cancellation and no state change. (7) enter an unclear phrase; expect a repeat prompt and no state change. (8) press restart; expect 50 baht, 0 papayas, 5 stock, and pending quest. Repeated identical STT completion within two seconds should be ignored.

## Verification record
- Pure C# shop state/interpreter checks were run by Agent 3 and passed: one-turn purchase, multi-turn purchase, price query without mutation, insufficient funds, out-of-stock, cancellation, unclear input, reset, and duplicate-result guard.
- Static integration review confirms the runtime bootstrap adds the world, speech provider, and UI; the speech component implements `ISpeechToTextProvider`; `SampleScene` is enabled in build settings; and all six selected export assets are present under `StreamingAssets/Models/whisper_isan`.
- Unity compiled after the TMP fix and the user screenshot showed 0 errors; deprecated object-search calls were migrated. A batch-mode compile succeeded after the first API migration and reported the newly deprecated sort-mode overload; source now uses the recommended overload without that parameter, but final recompile is pending.
- Not verified in Unity: Play Mode scene/UI/input, microphone permission and capture, actual ONNX inference/audio transcription, platform performance, and Windows build.
- Continue by opening `E:\ProjectCS` with Unity `6000.6.0f1`, resolving any compile errors first, then follow the README text-test checklist before checking microphone and model inference.










- Follow-up to latest real-mic screenshot: capture is non-silent (2.80 s, 48 kHz, RMS 0.01716, peak 0.10571), but decoder still trips the repetition guard. The provided Isan export contains the same encoder/decoder/tokenizer hashes as the Central Thai export; disabled its optional initial_prompt in the copied dialect_config.json for a clean inference comparison. Retest after Unity reimports; real transcription is still not confirmed.

- Latest retest after clearing initial_prompt: 2.89 s of non-silent audio still produced กลับมากันที่สุดที่สุด... until the decoder token limit. Prompt was not the root cause; the decoder is looping on a short clip. Widened the token-pattern loop guard from 4 to 24 tokens so multi-token Thai words can be caught and changed status text to identify model repetition rather than ask for a shorter recording. Must retest after Unity recompiles; STT accuracy remains unresolved.

- Compared the newly supplied D:\Download\unity_export\unity_export bundle against the previously used D:\Download\unity_export package: Isan encoder INT8 SHA-256 2601C9EB...C2C7DB75, decoder INT8 EC07C3CB...F741E0C9, tokenizer/config files all match; Central Thai ONNX hashes also match. The new path is a repackaged copy, not a new set of model weights. No recopy/swap was made; project remains on the matching Isan weights with initial_prompt blank for clean testing. The loader already supports nested onnx/ layout if a genuinely different export is supplied.

- New `D:\Download\unity_onnx_files` is a distinct Whisper Tiny multilingual export (config d_model=384, 4 decoder layers, 6 heads), unlike the previous Small model. Added the minimal export under `Assets/StreamingAssets/Models/whisper_tiny_thai/`, extended model resolution to accept `decoder_model_merged_quantized.onnx` and read model dimensions from `config.json`, and switched runtime default to Tiny while retaining Isan Small folder unchanged. Inspected ONNX graph signatures: encoder output `[batch,1500,384]`; merged decoder has 4 layers, 6 heads, float KV cache, bool `use_cache_branch`; signatures match the dynamic merged-cache path. README updated. Still requires Unity reimport/compile and microphone inference test; do not claim recognition fixed or Isan-trained weights.
- ONNX validation for the copied Tiny pair completed with onnx.checker: encoder OK (1 input/1 output), merged quantized decoder OK (19 inputs/17 outputs). This validates graph structure only; Unity import, C# compile, ORT session creation, and end-to-end audio inference remain pending.

- Regression investigation: the project still contains the original `StreamingAssets/MySpeechModel` Tiny FP32 pair, which was the earlier recognized model. Its decoder SHA-256 exactly matches the newly supplied Tiny FP32 decoder, but its encoder hash differs from the new package's encoder; the new quantized Tiny is therefore not equivalent to the previously tested weights. Switched runtime default back to `MySpeechModel` (legacy two-graph path; Thai language prefix and no prompt) while retaining `whisper_tiny_thai` and `whisper_isan` as alternatives. README updated. Need reimport, compile, and repeat the known `สวัสดี` audio; Unity inference not yet verified.
- Confirmed the restored MySpeechModel encoder and decoder pass ONNX checker. Its decoder is the non-merged two-input graph and outputs 384-wide logits; this matches the legacy decoder path. Export status text now identifies MySpeechModel explicitly so the next Play Mode check confirms the selected files.

- Corrected reading of latest real-microphone screenshot: Unity Console reports 2.06 s at 48 kHz (RMS 0.01662, peak 0.18143); transcript is สวัสบีครับ, not สวัสดีครับ. No repetition marker appears, but recognition is still inaccurate (one consonant/syllable error). This does not confirm the regression fixed. Next compare the MySpeechModel feature/decode path against the previously working version and test the actual purchase utterance only after correcting this output.

- Real-microphone domain utterance retest: user reports Whisper recognizes ขอซื้อบักหุ่ง; screenshot capture is 2.15 s at 48 kHz (RMS 0.01927, peak 0.16626), with Console transcript beginning ขอซื้อบัก.... This confirms the current Tiny model is not failing all speech; greeting recognition remains imperfect. Next gameplay voice check: say หนึ่งลูก after the NPC asks quantity, then verify cash=30, bag=1, stock=4, quest complete exactly once. Do not mark full voice purchase complete until that is shown.

- Quantity transcript screenshot: two real captures yielded นึน and หนึ่ง. The parser accepted หนึ่ง but did not recognize common ASR variants นึง/นึน; added both as quantity 1. Compiled the pure C# shop classes with PowerShell Add-Type and verified multi-turn ขอซื้อบักหุ่ง → หนึ่ง, นึง, or นึน each produces one purchase: cash 30, bag 1, stock 4, quest complete. This verifies parser logic, not a full Unity voice-triggered checkout yet.

- User requested trying the first model again; interpreted as Whisper Isan Small from `unity_export`. Switched runtime default from `MySpeechModel` to `Models/whisper_isan`; Tiny assets are preserved. Isan dialect prompt remains blank. README updated. Must restart Play Mode to reload ONNX and test real speech; current model weights are known to have repeated the decoder on earlier samples, so this is an A/B retest, not a claimed fix.
- Isan Small A/B voice test failed on มะละกอ: the decoder returned unrelated Thai words and hit repetition guard; the screenshot does not show capture duration or signal levels. No transcript was sent to the shop interpreter, so no accidental purchase. Reverted runtime default to MySpeechModel; kept Isan Small files for further investigation. README updated. Next Unity reload should show MySpeechModel and compare one known utterance; Isan voice support remains unverified/poor.


## 2026-10-26 — Persistent main scene
- Inspected Unity 6000.6.0f1, runtime world/UI builders, speech provider, economy, interpreter, README and existing scene settings.
- In progress: save BanBuaMarket as an editable scene with serialized world/UI references, restrict legacy bootstrap to SampleScene, wire main scene lifecycle, persist materials and set build entry.
- Remaining: Unity compilation, scene creation/reload validation and gameplay tests. Voice accuracy remains unresolved; no new voice result claimed.

- Implemented serialized world/UI bindings and MarketSceneController. Added MarketSceneBuilder with persistent materials, shop structure, boundaries, Thai sign and saved-scene validation. Batch launch could not acquire the already-open project; using a one-shot Editor setup that skips Play Mode and unsaved scenes instead.

- Unity compilation and scene creation succeeded in the running Editor. BanBuaMarket saved and reloaded with serialized player/NPC/camera/UI references; no missing scripts. Saved-scene text checks passed single/multi-turn purchase, price, funds, stock, cancellation/reset and dialogue locking. Main build scene now BanBuaMarket; SampleScene preserved disabled in build list. Play Mode UI validation next.

- Play Mode validation PASSED in Unity 6000.6.0f1: exactly one camera and Canvas, no DemoRuntimeBootstrap, loaded-scene UI listeners, shop range, dialogue lock/unlock, single/multi-turn purchases, price, insufficient cash/stock, cancellation, restart, and stock display. Screenshot: Logs/MarketPlayValidation.png. Model initialized and status reported ready; no real-microphone transcription test performed.
- Removed unsupported checkmark glyph from quest completion text. Mouse orbit now pauses when cursor is released with Escape. Removed completed one-shot setup script; future scene edits are preserved. Final repeat compilation/Play check pending these two small fixes.
- Files created: Assets/Scenes/BanBuaMarket.unity, Assets/Materials/Market/*.mat, Assets/Scripts/Game/MarketSceneController.cs, Assets/Editor/MarketSceneBuilder.cs, Assets/Editor/MarketPlayValidation.cs (and Unity metadata). Updated existing world/UI/bootstrap scripts, EditorBuildSettings, README and this log.

- Final verification: refreshed scripts and repeated Play Mode checks after glyph/camera fixes. MARKET_PLAY_VALIDATION_PASSED again (23:07 Asia/Bangkok); Unity Console shows 0 warnings and 0 errors. Editor left outside Play Mode with BanBuaMarket open, initial saved state. README updated. Voice model loads, but microphone accuracy and manual WASD/mouse/collision playtesting remain unverified this round; no Windows executable built. All requested persistent scene/source/material files are saved.

## 2026-10-26 — Typhoon Isan model integration
- Inspected new export: medium architecture, d_model 1024, 24 layers/16 heads, 80 mel bins, vocab 51865. INT8 encoder and non-cache decoder are self-contained; graph inputs/outputs match the legacy inference path. Copying INT8 pair/config/tokenizer to StreamingAssets/Models/whisper_typhoon_isan_v1. Original models retained. Pending: explicit scene selection, Unity load check. No speech accuracy claim.

- Completed Typhoon integration: copied self-contained INT8 encoder/decoder and sidecars, SHA-256 matches source for graphs/tokenizer/configs. Updated OfflineOnnxSpeech default and persisted BanBuaMarket modelFolder via Unity SerializedObject; added accurate Typhoon status in WhisperOnnx (old Isan/Central hash warning does not apply to this export). Preserved supplied initial_prompt; no transcript replacement or rejection-markers filtering added.
- Unity compiled and TYPHOON_MODEL_LOAD_PASSED: actual ONNX encoder/decoder sessions plus tokenizer initialization succeeded. Evidence Logs/TyphoonModelLoad.txt; serialized scene verified modelFolder Models/whisper_typhoon_isan_v1. No real microphone or accuracy inference test this turn. Next: restart Play, verify Typhoon status, compare สวัสดี / มะละกอ / ขอซื้อบักหุ่งหนึ่งลูก. README updated. Original model folders retained. Added Assets/Editor/TyphoonModelSetup.cs for requested one-shot selection/load validation; request consumed.

## 2026-10-26 — Remove unused ONNX models
- Removed Assets/StreamingAssets/MySpeechModel, Models/whisper_isan (legacy Small export), and Models/whisper_tiny_thai, including Unity .meta files. Only Models/whisper_typhoon_isan_v1 ONNX graphs remain in project StreamingAssets.
- Removed legacy auto-fallbacks in OfflineOnnxSpeech.ResolveModelFolder; runtime now resolves only the scene-selected model path, avoiding an accidental silent switch to an old export. Current saved BanBuaMarket scene remains configured to Typhoon.
- README updated. Source copy under E:/models remains outside Unity project.
- Validation: searched StreamingAssets ONNX inventory: exactly Typhoon encoder and decoder remain. Unity reimport/compilation after cleanup pending.


- Cleanup follow-up: the current BanBuaMarket scene and runtime code no longer refer to the deleted model folders. The outside-project source at E:/models/whisper_typhoon_isan_v1 was retained. No Unity Editor window was available for a post-cleanup reimport/compile check; cleanup inventory and scene path were checked on disk.

## 2026-10-26 — Git ignore large model assets
- Added repository .gitignore rules for ONNX graph/model-weight files under StreamingAssets (Typhoon and any future model folders), preserving config/tokenizer files and Unity .meta files.
- Added /Library/ so Unity-generated ArtifactDB and cache data are excluded from commits.
- Verified git check-ignore: Typhoon encoder/decoder and Library/ArtifactDB are ignored; model config and ONNX .meta remain trackable.


## 2026-10-27 — Expand village map
- In progress: enlarge saved BanBuaMarket scene, retain existing player/shop/UI/model, add village houses, trees and paths using editable Unity primitives. Applying only to the saved main scene when it has no unsaved edits. Next: create materials and scene objects through Unity Editor and verify scene opens.
- Added Assets/Editor/VillageMapExpansion.cs: one-shot scene expansion for 80x80 ground, existing boundary relocation, 8 houses, 34 trees, connected paths and a well. Material assets created by the Editor. Awaiting Unity script import and scene save; no gameplay test claimed.

- Done: Unity 6000.6.0f1 compiled editor tool and saved Assets/Scenes/BanBuaMarket.unity with 80x80 terrain, 8 decorative houses, 34 trees, connected roads, a well, and moved boundary walls. Objects are organized under Village Expansion with persistent Materials/Village assets. Existing Market Systems, NPC, player, shop, UI and Typhoon model selection retained.
- Checked saved scene and Unity Console: VILLAGE_EXPANSION_SAVED; no compile errors visible. Entered Play Mode, observed the expanded village and HUD render, then returned to Edit Mode. Walking, collision and voice purchase were not manually exercised in this pass. Houses have collision and decorative doorways, no interiors.
- Files: updated Assets/Scenes/BanBuaMarket.unity and README.md; added Assets/Editor/VillageMapExpansion.cs and Assets/Materials/Village/*.mat plus Unity metadata. To inspect: open BanBuaMarket in Unity, expand Village Expansion in Hierarchy, press Play and walk with WASD; E near shop opens dialogue.


## 2026-10-27 — Accept and turn in quest
- In progress: add a separate quest giver, explicit accept and turn-in interaction, and quest state tied to inventory. Purchasing is gated until the quest is accepted; completing the quest consumes one papaya. Keep the shop's speech and text paths. Next: implement UI, persist NPC in scene, validate state transitions and Unity compile.
 - Implemented explicit quest state, gating purchases before accept, one-papaya turn-in, closest-NPC interaction, quest dialogue/buttons and changing HUD. Added Editor setup for quest giver in the saved village. Unity import, scene save and quest-flow verification pending.
- Pure C# quest-state check passed: purchase blocked before acceptance, turn-in rejected without an item, two-turn purchase sets ready state, turn-in consumes one fruit, repeated turn-in blocked, reset restores initial state. Unity scene/Play Mode verification still pending.
- Unity compiled quest scripts and saved Quest Giver NPC in BanBuaMarket (QUEST_GIVER_SCENE_SAVED). Adjusting placement to be visible from the player starting view; updated existing Play Mode validation to check acceptance, gated purchase and delivery. Retest pending.
- Quest giver saved in starting area at (-3, 1, -2), with Thai label and yellow capsule; scene compiled. Triggering updated existing Play Mode check for quest flow and shop UI.
- Updated and ran Unity Play Mode quest-flow validation successfully (MARKET_PLAY_VALIDATION_PASSED): acceptance, pre-accept purchase refusal, buy, turn-in, no double turn-in, reset, price/cash/stock/cancel. Follow-up checks quest UI button listeners as well. Microphone accuracy not tested.

- Final Unity Play Mode validation passed again after invoking actual Quest action UI button listeners for accept and turn-in; shop text submit, reset, price, insufficient cash/stock, cancel and dialogue lock also passed. Unity Console showed no errors. NPC is saved and visible near starting path; tests used simulated text, not real microphone speech. Manual WASD/E and real-voice purchase remain to be exercised by a player. Updated README with exact sequence and new quest state.
- Files changed: Assets/Scripts/Demo/PapayaShopState.cs, PlayerAndWorldController.cs, ShopConversationInterpreter.cs, ShopDemoController.cs, Assets/Editor/MarketPlayValidation.cs, Assets/Scenes/BanBuaMarket.unity, README.md, PROGRESS.md. Added QuestGiverSceneSetup.cs, QuestGiverPositionSetup.cs and Assets/Materials/Village/Quest Giver.mat and Unity metadata. UI is created at runtime on the existing Canvas.


## 2026-10-28 — Village visual polish
- In progress: preserve existing map, player, quest, shop and collision while adding stylized roofs, house details, tree foliage, shop dressing, scenery and softer lighting using primitive meshes and persistent materials. Apply in Unity Editor only when the scene is saved and not in Play Mode. Next: inspect actual scene and verify no effect on quest flow.
- Added VillageVisualPolish Editor tool: authored palette/materials, pitched roof and timber details, layered tree crowns, striped market awning, flowers/benches/props and softer lighting/fog. All additional visual geometry is collider-free; existing collision is retained. Waiting for Unity import, scene save and visual/play validation.
- Saved first visual pass in Unity: roofs, layered foliage, dressed shop, flowers and atmospheric light. Added character visual polish tool to give the three existing capsule characters heads, hands, hair and clothing details while preserving their colliders and identity. Final visual and quest-flow verification pending.
- Unity saved visual pass and character details. Observed initial Game view and adjusted head height/quest label for readability. Visual pieces have no added gameplay colliders, original player/shop/quest components and scene references are retained. Re-running existing Play Mode quest-flow check after artwork changes.

- Final: Unity 6000.6.0f1 saved stylized village art and character details into BanBuaMarket; verified Game view visually, fixed character head/quest label height, and passed existing MARKET_PLAY_VALIDATION_PASSED after changes (quest accept, purchase, turn-in, reset, UI and dialogue lock). Console reported no new compile errors. No real microphone or manual walking/collision test performed.
- Files: updated Assets/Scenes/BanBuaMarket.unity and README.md; added Assets/Editor/VillageVisualPolish.cs, VillageCharacterPolish.cs, VillageCharacterHeadAdjustment.cs and Assets/Materials/VisualPolish/*.mat plus Unity metadata. Existing colliders retained; decoration has no collider. Scene backup before visual pass: E:/Codex/2026-09-16/BanBuaMarket-before-visual-polish.unity.


## 2026-10-28 — Fix house gables and improve UI
- In progress: preserve existing house roof panels, colliders and scene wiring; add persistent closed gable mesh to the front and back of each house. Restyle existing uGUI HUD and shop controls in place, and style the runtime quest window consistently. Next: import scene changes, inspect roof/UI and verify quest-flow interactions.
- Added VillageRoofRepair Editor tool to insert shared, saved front/back gable mesh under each existing roof, matching the house wall color and preserving collisions. Unity import/save and visual review pending.
- House gable repair saved in Unity for all 8 homes. Implemented VillageUiTheme to style existing uGUI HUD, shop dialog and runtime quest dialog without replacing elements/listeners; editor scene styling and Play Mode checks remain.
- Unity saved HUD/shop styling in place and runtime quest panel theme. Starting Play Mode validation with front-of-house roof view and quest/shop UI captures, plus button and quest state checks.

- Done: added Assets/Art/HouseGable.asset, applied closed front/back gable walls to all 8 houses, matching wall materials and preserving existing collision. Saved scene in Unity; viewed Logs/RoofRepairPreview.png from Play Mode and confirmed the opening is closed.
- Updated existing HUD/shop uGUI in place and applied matching theme to runtime quest panel with Assets/Scripts/Game/VillageUiTheme.cs; quest/shop callbacks and references preserved. Added Assets/Editor/VillageUiThemeSetup.cs, VillageRoofRepair.cs and UiRoofPlayValidation.cs plus Unity metadata.
- Unity Play Mode validation passed at 1280x720: exactly one EventSystem, Canvas GraphicRaycaster, quest acceptance button, text purchase, quest turn-in and dialogue unlock. Logs/QuestUiPreview.png and Logs/ShopUiPreview.png were visually inspected for readability/layout. No real microphone speech or other aspect ratios tested; actual speech accuracy remains unverified. Scene backup: E:/Codex/2026-09-16/BanBuaMarket-before-roof-ui.unity.


## 2026-10-28 — New asset-based village scene
- Inspected newly imported RPGPP_LT environment/building/props and Polytope Studio nature/character packs; existing project uses URP. In progress: create a separate playable scene using imported prefabs and compatible material copies while preserving BanBuaMarket and quest/speech systems. Next: assemble and verify actual Unity rendering, collisions and quest flow.
- Extracted three URP 17 shader copies from the imported Polytope package into Assets/Art/AssetVillageShaders with renamed shader identifiers, preserving original imported assets. Planning material copies for RPGPP atlas and Polytope prefab instances so source packages remain untouched.
- Added AssetVillageSceneBuilder to copy the existing scene to BanBuaVillageAssets, instantiate imported houses/trees/market props and character prefabs, create URP-compatible material copies, and preserve quest/player/UI/speech systems. Pending Unity import, material/scale inspection, collision and quest-flow checks.
- BanBuaVillageAssets saved and set as first enabled build scene; original BanBuaMarket retained. Unity Game view confirms imported RPGPP houses, Polytope trees/characters and URP shader copies render without magenta. Character prefabs have no animation controller and currently use T-pose; adjusting their idle pose and removing old primitive obstacles in the new scene before validation.
- Saved natural idle poses for imported characters, removed gray primitive obstacles and moved the quest giver for visibility in the new scene. Added existing Play Mode regression checks for new scene asset references, blocking house collider and walkable road; quest/voice UI checks retained.

- Completed and saved Assets/Scenes/BanBuaVillageAssets.unity as a separate scene and the first enabled Build Settings scene. The prior BanBuaMarket remains intact and disabled in build. Asset Village includes 8 RPGPP house prefabs, 26 Polytope fruit trees, RPGPP market props, three Polytope humanoid prefabs, adapted URP material copies and three URP shader copies extracted from the user's package. Existing player/shop/quest/UI/speech components and Typhoon model selection retained.
- Unity Play Mode MARKET_PLAY_VALIDATION_PASSED for new scene: imported character references, a house collider blocks movement, a road is walkable, quest acceptance, gated purchase, price, funds, stock, cancel, quest turn-in and reset. Game view and Logs/MarketPlayValidation.png inspected; materials display normally after shader compilation. Test used typed input; microphone speech was not retested.
- Imported humanoid prefabs lack animation controllers; arms were posed down so they do not T-pose, but characters still move without walk animation. The prefabs depict a generic stylized village, not verified culturally specific Isan architecture.
- Added Assets/Editor/AssetVillageSceneBuilder.cs and AssetVillageCharacterPose.cs, Assets/Art/AssetVillageShaders/*.shader, Assets/Materials/AssetVillage/*.mat and Unity metadata; updated MarketPlayValidation.cs, README.md and Build Settings. Scene is open in Unity Edit Mode.


## 2026-10-28 — Player walk animation
- Inspected imported Polytope humanoid rig. No .anim clips or Animator Controller are present for the character; model was saved in a posed idle state with its Animator disabled. Implementing a procedural walk cycle on the existing bones, driven by actual character displacement, with idle blending and no extra root movement. Scene attachment and Play Mode motion/collision/dialogue verification pending.
- Added PlayerWalkAnimator (actual displacement-based procedural arm/leg/knee gait, idle blending, dialogue lock and teleport guard) and a scene setup tool. Unity compile, component attachment, visual gait and movement/collision/quest regression remain pending.
- Unity saved PlayerWalkAnimator on the imported player rig. Starting Play Mode checks for leg motion while moving, return to idle, paused dialogue, stopping against a building, and a screenshot of the moving pose.
- Unity Play Mode PLAYER_WALK_VALIDATION_PASSED: actual controller movement rotates leg bones, idle returns to rest, locked dialogue suppresses walking, and pushing against a house collider returns animation to idle. Screenshot Logs/WalkAnimationPreview.png inspected. Starting existing shop/quest regression check.

- Done: attached Assets/Scripts/Game/PlayerWalkAnimator.cs to the saved player in BanBuaVillageAssets. Procedural arm, upper-leg and knee rotations use actual horizontal displacement, blend to idle, and suppress movement cycles during dialogue or teleport. No root motion or collider changes.
- Unity Play Mode PLAYER_WALK_VALIDATION_PASSED for gait/bone movement, idle, dialogue lock and wall collision; walking pose inspected in Logs/WalkAnimationPreview.png. Existing MARKET_PLAY_VALIDATION_PASSED again for quest accept, buy, turn-in, reset and collision/road. Simulated controller movement was tested; manual WASD and real microphone audio were not exercised in this pass.
- Files: Assets/Scripts/Game/PlayerWalkAnimator.cs, Assets/Editor/PlayerWalkSetup.cs, Assets/Editor/WalkAnimationPlayValidation.cs and metadata; updated BanBuaVillageAssets.unity, MarketPlayValidation.cs, README.md and PROGRESS.md. NPC characters remain static; this gait is generated by code rather than an imported animation clip.


## ระบบภาษาและบทสนทนา
- วางข้อมูลคำศัพท์และบทสนทนาสี่ตัวเลือกภาษาที่ Assets/Resources/VillageLanguage.json แล้ว เหลือเชื่อมหน้าร้านและคลังคำศัพท์ ทดสอบผ่านภารกิจเดิมหลังเชื่อมระบบ

- เชื่อมตัวเลือกซื้อของและเรียนคำเข้ากับภารกิจเดิมแล้ว ปิด ASR ในฉากและยกเลิกการเริ่มโมเดลจากตัวควบคุมฉาก เปิดคลังและเปลี่ยนภาษาด้วย K
- ไฟล์หลัก VillageLanguage.cs, VillageLanguage.json, ShopDemoController.Language.cs และ ShopDemoController.cs เหลือตรวจคอมไพล์และทดลองใน Unity

- เสร็จแล้ว: โหนดบทสนทนาและตัวเลือกจาก JSON, OpenConversation สำหรับ NPC เพิ่มเติม, คลังคำศัพท์ถาวรแยกตามภาษา, สลับภาษาอีสาน/เหนือ/ใต้/ไทยกลาง, การรับ-ซื้อ-ส่งภารกิจ และการปิด ASR ใน 3 ฉาก
- ตรวจผ่าน: คอมไพล์ Assembly-CSharp และ Assembly-CSharp-Editor ด้วย Roslyn ของ Unity และตรวจ JSON ว่า ID ไม่ซ้ำ ทางเชื่อมและคำปลดล็อกมีปลายทาง
- วิธีทดสอบ: เปิด BanBuaVillageAssets แล้วใช้เมนู เมืองนี้ต้องเว้า > Validate Main Scene in Play Mode หรือกด Play รับภารกิจ คุยกับพี่บัว และกด K ตรวจคลังและสลับภาษา
- เหลือยืนยัน Play Mode และ UI จริง: การเรียก Unity batch ปิดตัวก่อนเข้าฉากด้วย exit code 1 โดย log ไม่แจ้งสาเหตุ คำศัพท์แต่ละภาษาถิ่นเป็นชุดเริ่มต้นสำหรับเพิ่มเนื้อหาต่อ

## มื้อแรกในเมืองใหม่ ตามสตอรีบอร์ด
- ใช้ภาคผนวก ก ของเค้าโครงพร้อมสตอรีบอร์ด เชื่อมเจ็ดเหตุการณ์ใน BanBuaVillageAssets
- FirstMeal.json เก็บบทพูดและตัวเลือก ShopDemoController.FirstMeal.cs เชื่อม NPC แผนที่ สถานะ เงิน วัตถุดิบ อาหาร ประตู และการบันทึกจุดคืบหน้า
- เหลือคอมไพล์และเดินทดสอบใน Play Mode ผ่าน Unity MCP

- เพิ่มการตรวจ 7 ตอนใน MarketPlayValidation.cs ผ่านเมนู เมืองนี้ต้องเว้า > Validate Main Scene in Play Mode ตรวจคำใบ้ การยกเลิกก่อนซื้อ การหักเงิน การส่งของ และการปลดล็อกประตูพร้อมคืนค่าบันทึกของผู้เล่นหลังเทสต์
- README.md อัปเดตเส้นเรื่อง ปุ่มควบคุม และตำแหน่งไฟล์แก้บทพูด

- ตรวจผ่านใน Unity 6000.6.0f1 ผ่าน MCP และเมนู Play Mode: FIRST_MEAL_VALIDATION_PASSED ใน Logs/Editor.log ครบเจ็ดเหตุการณ์ รวมตัวเลือกผิด คำใบ้ ยกเลิกก่อนซื้อ ซื้อจริง ส่งวัตถุดิบ จ่ายค่าอาหาร คลังคำศัพท์ และบันทึกเปิดประตู
- ตรวจคอมไพล์ runtime/editor และการอ้างอิงโหนดกับคำศัพท์ผ่าน ชุดตรวจย้ายตัวละครไปแต่ละจุดและเรียกปุ่มจริง ยังไม่ได้เดินด้วยมือหรือทดสอบภาพทุกจุด

## ฉากและการนำเสนอบทแรก
- Unity MCP จัดและบันทึก Storyboard Locations ใน BanBuaVillageAssets.unity มีชานบ้าน ทางแยกลุงมี ร้านป้าแสง และสะพานท่าน้ำ
- เพิ่มหน้าเริ่ม/เล่นต่อ หน้าจบบทเมื่อเดินถึงท่าน้ำ แสงช่วงเย็นและกลับเป็นกลางวัน อาหารบนเคาน์เตอร์ และรถเข็นพี่บัวใน ShopDemoController.ChapterPresentation.cs
- เพิ่มขั้นทดสอบหน้าเริ่มและการเดินถึงจุดจบใน MarketPlayValidation.cs กำลังตรวจคอมไพล์และ Play Mode

- แก้การเริ่มบทใหม่ให้กลับจุดเริ่มต้น และเพิ่มชุดทดสอบการชนประตูที่ปิดกับการเดินขึ้นสะพานหลังปลดล็อก

- ยืนยันแล้ว: Storyboard Locations ถูกบันทึกในฉากจริงผ่าน MCP และสคริปต์ Runtime/Editor คอมไพล์ผ่านหลังแก้ไฟล์ที่การบันทึกไม่ครบ
- วิธีตรวจฉบับนี้: เปิด BanBuaVillageAssets ใน Edit Mode แล้วเรียก เมืองนี้ต้องเว้า > Validate Main Scene in Play Mode เพื่อทดสอบหน้าเริ่ม เส้นเรื่อง ประตูก่อน/หลังปลดล็อก และหน้าจบบท
- สถานะขณะบันทึก: ฉบับก่อนหน้าผ่าน Play Mode ครบเจ็ดเหตุการณ์ ฉบับปรับฉากและหน้าจบยังรอทดสอบเพราะหน้าต่าง Unity ถูกย่อและ MCP ไม่พบ Editor หลังบันทึกฉาก


## 2026-12-02 — Pure Nature 2: Asian Valley Master Edition & Partner Handoff (Branch: `thananchai`)
- เปลี่ยนฉากหลัก `Assets/Scenes/BanBuaVillageAssets.unity` มาใช้ **Pure Nature 2: Asian Valley 100%** ผ่าน `Assets/Editor/ThaiRuralVillageBuilder.cs` (เมนู `เมืองนี้ต้องเว้า > Build Thai Rural Village Map`) และจัด Hierarchy เป็น 9 โซนแบบ Modular (`00_Atmosphere_And_Lighting` ถึง `08_Chapter2_Expansion_Anchors`)
- ปั้น Unity Terrain จริงขนาด `220×220m` ที่ `Assets/Art/ThaiValleyTerrain.asset` (6 `TerrainLayer`: Grass, Dirt, GrassDirt, Gravel, Mud, Grass_darker) พื้นหมู่บ้านเรียบ `y = 0.00m` พร้อมร่องแม่น้ำ `BK/Water` (`WaterValley.mat`), แอ่งนาข้าวขั้นบันได (`WaterRicefield.mat` + ต้นข้าวหนาแน่น), กอบัว (`Lotus`), แพไม้ไผ่ (`Bamboo_raft`), ภูเขาหินปูน `AsianHill` ฝังฐานลึกและป่าฝั่งตรงข้าม
- เปิดใช้ระบบบรรยากาศของ Pure Nature 2 ครบชุด: `BK_EnvironmentManager` (ลม + เมฆ 3 มิติ โดยปิด `overrideSunColor` เพื่อไม่ชนกับแสงเย็นฉากที่ 6), `Sky_AsianValley`, `Valley_PostProcess.asset` (ACES HDR + Bloom + Vignette) และ SMAA บน `Player Camera`
- สร้างสถาปัตยกรรมและตลาดพื้นถิ่นไทย-อีสาน Master Edition (`PURE_NATURE_MASTER_EDITION_SAVED` บันทึกลง `BanBuaVillageAssets.unity` แล้ว):
  - ซุ้มประตูไม้ `"ตลาดเก่าบ้านบัว"` และ `"ตลาดริมน้ำบ้านบัว"`, ศาลาริมน้ำ, เถียงนาอีสาน 2 หลังพร้อมสะพานไม้ไผ่
  - เรือนไม้ใต้ถุนสูง (ตอม่อปูน, แคร่ไม้ไผ่ใต้ถุน, หน้าต่างบานเกล็ดเปิดค้ำ, ราวบันได, ปั้นลมจั่ว)
  - เรือนแถวร้านชำยายคำแบบเชียงคาน (ประตูไม้บานเฟี้ยม, กันสาดสังกะสี, ขนมปี๊บ, โหลลูกอม)
  - ร้านผักพี่บัวและร้านป้าแสงวาง Prop แนบเคาน์เตอร์ทุกชิ้น (มะละกอ 5 ลูก, ตาชั่ง, ผัก 3 มิติ `Cabbage`/`Pakchoi`/`Radish`, ครกสาก, ป้าย 2 บรรทัด)
  - เรือหางยาวพร้อมผ้าผูกหัวเรือสามสี + รถกระบะมีไฟหน้า/กันชน/ลังของ
- เขียนเอกสารแผนผังฉากและคู่มือส่งต่อคู่โปรเจกต์ที่ `MAP_DESIGN_AND_HANDOFF.md` พร้อมหมุด 5 จุดใน `08_Chapter2_Expansion_Anchors` และเพิ่มสคริปต์จับภาพตรวจ 6 มุม `Assets/Editor/RuralMapVerify.cs`
- สถานะ Git & สิ่งที่เหลือเมื่อกลับมาทำต่อ:
  - ผูกโฟลเดอร์เข้ากับ `https://github.com/NongpandarX/mueang-nee-tong-wao.git` บนกิ่ง `thananchai` + เปิด Git LFS และ Commit งานล่าสุดไว้ครบแล้ว
  - ขั้นตอนถัดไปเมื่อกลับมาทำต่อ: (1) กด `Push origin` ใน GitHub Desktop เพื่อส่งกิ่ง `thananchai` ขึ้น GitHub, (2) กด `เมืองนี้ต้องเว้า > Validate Main Scene in Play Mode` / `Capture Rural Village Views` ตรวจฉบับ Master Edition หลังบิลด์ล่าสุด, และ (3) พัฒนาเควสต์/NPC บทที่ 2 ตามหมุดใน `08_Chapter2_Expansion_Anchors`


## 2026-12-15 — ฉากในบ้านป้าคำ `PaKhamHouseInterior.unity` & เชื่อมต่อหมู่บ้าน (Branch: `thananchai`)
- สร้างฉากภายในบ้านไทยอีสานแบบเต็มรูปแบบ `Assets/Scenes/PaKhamHouseInterior.unity` ผ่าน `Assets/Editor/PaKhamHouseInteriorBuilder.cs` (เมนู `เมืองนี้ต้องเว้า > Build Pa Kham House Interior Scene`) เชื่อมเรื่องราว **ฉากที่ 1 (ย้ายเข้าบ้านใหม่)** และ **ฉากที่ 6 (กินตำซั่วช่วงเย็นกับป้าคำ)**
- นำเข้าโมเดลเฟอร์นิเจอร์และพร็อพ PBR สัญญาอนุญาต **CC0** จาก Poly Haven จำนวน **55 โมเดล** + พื้นผิว PBR **7 ชุด** (`Assets/Art/PaKhamHouse/PolyHaven/`) พร้อมสร้างพร็อพไทยเฉพาะทาง **6 ชิ้น** (`thai_kratip`, `thai_food_cover`, `thai_triangle_pillow`, `thai_somtam_platter`, `thai_water_jar_ong`, `thai_buddha_statue`) และงานศิลปะไทย **4 ชิ้น** (ผ้าลายขิดอีสาน, ภาพสีน้ำหมู่บ้านบ้านบัว, เสื่อกกอีสาน, ปฏิทินไทยย้อนยุค)
- พัฒนาระบบเล่นจริงสำหรับฉากในบ้านครบชุด:
  - `IndoorHouseController.cs`: เดิน WASD (`PlayerWalkAnimator`), กล้อง 3rd-Person กันทะลุผนังด้วย `SphereCast`, สลับมุมมอง 1st-Person (`[V]`), สำรวจสิ่งของวัฒนธรรมไทย/คำศัพท์อีสาน 15 จุด (`[E]`) พร้อม HUD ภาษาไทย, และประตูกลับหมู่บ้าน
  - `HouseAmbientLife.cs`: พัดลมเพดานหมุนจริง, โคมไฟแสงอุ่นกระพริบเบาๆ, ปุ่ม `[L]` สลับแสงช่วงบ่าย ↔ ช่วงเย็นกินตำซั่ว
  - `VillageHouseDoorPortal.cs`: เพิ่มจุด `[F] เข้าบ้านป้าคำ` ที่หน้าบันไดบ้านป้าคำใน `BanBuaVillageAssets.unity` (ไม่รบกวนเควส `[E]` เดิม) และลงทะเบียนทั้ง 2 ฉากใน `EditorBuildSettings`
- ผลการตรวจสอบอัตโนมัติและการตรวจภาพทั้ง 8 มุม (`Logs/House_01..08.png`) ผ่าน 100%:
  - `HOUSE_STATIC_AUDIT_PASSED`: 0 missing scripts, 0 broken/magenta shaders, 16/16 hero furniture full-size & grounded (`minY = -0.002`), 2/2 characters grounded (`1.72–1.76m`), 0 foliage clipping inside house
  - `HOUSE_PLAY_VALIDATION_PASSED`: เดินได้ครบทั้ง 5 โซน, ชนผนังไม่ทะลุ, 15 interactive props, สลับแสงบ่าย/เย็นสำเร็จ
  - `FIRST_MEAL_GAME_PASSED`: ยืนยันเควสหลักใน `BanBuaVillageAssets.unity` ยังผ่านครบ 100% หลังเพิ่มจุดเข้าบ้าน
- เขียนคู่มือส่งต่อคู่โปรเจกต์ที่ `HOUSE_INTERIOR_GUIDE.md` และคอมมิตงานทั้งหมดลงกิ่ง `thananchai`
