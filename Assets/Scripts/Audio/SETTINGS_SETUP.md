# Settings Panel Integration Guide

This guide shows you how to integrate your settings panel (SFX toggle, Music toggle, Volume slider) with AudioManager.

## 🚀 Quick Setup

### Step 1: Add SettingsPanelManager Component

1. **Select your Settings Panel GameObject** (the one with `settingPanel` reference in MainmenuManager)
2. **Add Component** → Search for **SettingsPanelManager**
3. **Assign References:**
   - **SFX Toggle** → Drag your SFX Toggle component
   - **Music Toggle** → Drag your Music Toggle component
   - **Volume Slider** → Drag your Volume Slider component
4. **Enable "Save To Player Prefs"** (recommended) to persist settings

### Step 2: That's It!

The component will automatically:
- ✅ Integrate SFX toggle with AudioManager
- ✅ Integrate Music toggle with AudioManager
- ✅ Integrate Volume slider with AudioManager
- ✅ Add panel open/close sounds
- ✅ Add button click sounds to all buttons in the panel
- ✅ Add toggle click sounds (same as button click)
- ✅ Save/load settings from PlayerPrefs

---

## 🎯 How It Works

### SFX Toggle
- **ON**: Restores SFX volume and plays SFX sounds
- **OFF**: Mutes SFX (saves current volume to restore later)
- **Click Sound**: Plays button click sound when toggled

### Music Toggle
- **ON**: Starts playing background music
- **OFF**: Stops background music (saves current volume)
- **Click Sound**: Plays button click sound when toggled

### Volume Slider
- Controls both SFX and Music volume simultaneously
- Range: 0 (silent) to 1 (full volume)
- Updates AudioManager in real-time

### Panel Sounds
- **Panel Opens**: Automatically plays panel open sound
- **Panel Closes**: Automatically plays panel close sound

### Button Sounds
- All buttons in the panel automatically get click sounds
- No manual setup needed!

### Toggle Sounds
- All toggles play button click sound when toggled
- Same sound as buttons for consistency

---

## 📋 Inspector Setup

### SettingsPanelManager Component

```
SettingsPanelManager
├── UI References
│   ├── SFX Toggle → [Your SFX Toggle]
│   ├── Music Toggle → [Your Music Toggle]
│   └── Volume Slider → [Your Volume Slider]
└── Settings
    └── Save To Player Prefs ✓ (checked)
```

---

## 💾 PlayerPrefs Keys

Settings are automatically saved with these keys:
- `audio.sfx.enabled` - SFX enabled (0 or 1)
- `audio.music.enabled` - Music enabled (0 or 1)
- `audio.sfx.volume` - SFX volume (0-1)
- `audio.music.volume` - Music volume (0-1)
- `audio.master.volume` - Master volume (0-1)

---

## ✅ Testing Checklist

- [ ] SettingsPanelManager component added to settings panel
- [ ] SFX Toggle assigned
- [ ] Music Toggle assigned
- [ ] Volume Slider assigned
- [ ] "Save To Player Prefs" enabled
- [ ] Test SFX toggle → Should mute/unmute SFX
- [ ] Test Music toggle → Should start/stop music
- [ ] Test Volume slider → Should adjust volume
- [ ] Test panel open → Should hear panel open sound
- [ ] Test panel close → Should hear panel close sound
- [ ] Test button clicks → Should hear button click sound
- [ ] Test toggle clicks → Should hear button click sound
- [ ] Restart game → Settings should persist

---

## 🎉 Done!

Your settings panel is now fully integrated with AudioManager. All sounds are automatic - just assign the references and you're good to go!

