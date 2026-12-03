# Audio agent — progress

**Status: DONE.** `SoundGenerator.GenerateAll` gives 86 WAV files with 0 QC issues. `Verify` gives `[FENER] Audio OK 86 clips (76 ids)`.

## Files
- Runtime (`Assets/Game/Scripts/Audio/`, namespace Fener.Audio): SfxLibrary.cs (SoundCategory, SfxEntry), AudioManager.cs (SoundHandle), MusicController.cs, AmbienceController.cs (AudioMood), AudioZone.cs, FootstepSurface.cs (SurfaceType)
- Editor (`Assets/Game/Scripts/Editor/Audio/`): Synth.cs (DSP toolkit), AudioPipeline.cs (normalize/limit/QC/WAV; Unity-free), Recipes{Kit,Player,Gameplay,Creatures,Ambience,Music}.cs, SoundGenerator.cs (menu Fener/Audio/..., GenerateAll, Verify), AudioImportRules.cs (AssetPostprocessor)
- Assets: Assets/Game/Audio/{SFX, SFX/UI, SFX/Stings, Ambience, Music}/*.wav, Assets/Game/Settings/SfxLibrary.asset, Assets/Game/Prefabs/Audio/AudioManager.prefab
- QC report: oyundeneme/Library/FenerAudioReport.txt

## Ids (76)
footstep_sand/wood/stone (4 variations each), jump, land, ragdoll, grab, throw, drop, impact_wood, impact_metal, impact_glass, break_glass, lantern_click, flare_ignite, flare_loop*, wrench_hit, slap, ghost_whoosh, ghost_boo, ghost_push, ping, revive, emote_wave, ui_click, ui_hover, ui_type, ui_stamp, ui_paper, player_join, player_leave,
coin, deposit, fuel_pour, crank_ratchet*, wipe*, wrench_tighten, valve_squeak, shift_bell, spirit_bell, ship_horn, fog_horn, wave_warning, wave_crash, ship_crash, breakdown_alarm, lamp_on, lamp_off, fuel_low_warning, purchase, modifier_select, quota_reached, night_start, dawn, success_jingle, fail_jingle, fired, countdown_tick,
wraith_whisper*, wraith_freeze, wraith_scream, gull_caw (2 variations), gull_flap, crab_click, crab_pinch, bird_chirp,
amb_ocean*, amb_wind*, amb_crickets*, amb_stove_crackle*, amb_rain*, amb_lamp_hum*, music_hub*, music_night*, music_menu*, music_results*  (* = seamless loop)

## Known limitations
- There is no AudioMixer asset. Volume groups work in code: master goes through AudioListener.volume, and each category has its own PlayerPrefs key (vol_*). Ambience uses vol_sfx.
- I could not listen to the sounds. They were checked by analysis only: peak/RMS/DC, loop seams, band-energy balance and pluck tuning.
- If a scene with no AudioManager prefab is played in the editor, the prefab is created automatically. Builds need the prefab in the MainMenu scene.
- Nothing calls AmbienceController.SetMood automatically. Gameplay or UI code must call it when the game phase changes.
