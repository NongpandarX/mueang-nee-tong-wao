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

