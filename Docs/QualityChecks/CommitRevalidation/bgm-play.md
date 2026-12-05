# bgm-play

원본 파일 `Docs/QualityChecks/CommitRevalidation/bgm-play.txt`

원본 SHA256 `BA9C571D0B5BE2331D4C0B534FF2C1647A2A62EF26E2FC378ACC2FE6C50E322C`

```text
PASS Exactly one persistent BGM instance
PASS Music starts in LoginScene before login
PASS Assigned clip loops in 2D
PASS Saved volume applied at startup
PASS Exactly one persistent BGM instance
PASS Duplicate removed without restarting; playback advances
PASS Exactly one persistent BGM instance
PASS Same AudioSource continues after real login scene transition
PASS Exactly one persistent BGM instance
PASS Existing BGM and SFX UI sliders available
PASS Settings slider shows saved startup value
PASS Slider event immediately changes actual BGM volume
PASS Mute button silences BGM while preserving playback
PASS Volume can change while muted without unmuting
PASS Unmute restores selected volume
PASS Zero slider volume silences BGM
PASS Full slider volume reaches maximum
PASS SFX slider does not change BGM
PASS Mute label localized in Korean
PASS Language refresh preserves actual BGM settings 0
PASS Mute label localized in English
PASS Language refresh preserves actual BGM settings 1
PASS Mute label localized in Chinese
PASS Language refresh preserves actual BGM settings 2
PASS Mute label localized in Japanese
PASS Language refresh preserves actual BGM settings 3
PASS Close/reopen preserves BGM settings
PASS No runtime exceptions during login/settings BGM verification
PASS Exactly one persistent BGM instance
PASS Second Play login applies persisted volume and mute before playback
PASS No runtime exceptions after second Play startup
PASS BGM verification complete; original BGM preferences restored

```
