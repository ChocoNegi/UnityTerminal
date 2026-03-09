# 🖥️ Common Git Alias Commands
This sample adds Git integration and intelligent **Autocomplete** support to your Unity Terminal.

## 🛠️ Requirements
* **Git Installed:** Git must be available in your System Path (verify by typing `git --version` in your OS or Unity Terminal).

## 📜 Autocomplete & Included Commands
The terminal uses these handlers to provide real-time suggestions as you type:

| Command | Description |
| :--- | :--- |
| `git status` | Displays modified files in the current branch. |
| `git branch` | Lists all local branches. |
| `git log`    | Shows commit history. |
| `gs`         | Shorthand alias for `git status`. |

## 🚀 How to Customize Autocomplete
1. **Inherit:** Create a script that inherits from the `FetchCommandBaseHandler` class.
2. **Attribute:** Add the `[CreateAssetMenu]` attribute to your new class.
3. **Instance:** Create a ScriptableObject asset of your new class.
4. **Register:** Once created, your new command and its unique logic will automatically be indexed by the **Autocomplete** system.

> **Tip:** Refer to `FetchGitCommandHandler.cs` or `FetchGitAliasCommandHandler.cs` in this folder for implementation examples.