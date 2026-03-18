# Unity Terminal
![UT_Sample](https://github.com/ChocoNegi/UnityTerminal/blob/media-assets/readme-assets/UT_Sample.gif)

A modular, interactive terminal integrated directly into the Unity Editor. Designed for speed, it replaces external shell windows with a unified interface powered by a high-performance autocomplete engine.

## ✨ Core Features
- **Intelligent Autocomplete**: Instantaneous command discovery and flag suggestions as you type.
- **Universal Command Support**: Execute system-level commands (CMD/Bash), internal shell built-ins, and custom tool-specific scripts seamlessly.
- **Fully Extensible**: Add your own command providers using ScriptableObject-based handlers.
- **Cross-Platform**: Support running on Windows/macOS/Linux. (Editor-only for now; Runtime support planned for future updates).

## 🚀 Installation (via UPM)
1. Open the **Package Manager** in Unity (`Window > Package Manager`).
2. Click the **+** icon and select **Add package from git URL...**.
3. Paste the following:
```text
https://github.com/ChocoNegi/UnityTerminal.git
```

## 🛠 Quick Start
- **Open**: Press `F1` or go to `Window > Unity Terminal`.
- **Customization**: Import the samples (`Window > Package Manager > Unity Terminal > Samples`) from the Package Manager to see how to add custom commands and aliases.
