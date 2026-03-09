using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class TerminalProcessHandler : IDisposable
    {
        public string CurrentDirectory { get; set; }

        private Process _activeProcess;
        private CancellationTokenSource _cts;



        public async Task Execute(string cmd, Action<string, Color> onOutput, Color normalColor, Color errorColor)
        {
            if (ExecuteSpecialCommand(cmd, onOutput, normalColor, errorColor))
                return;

            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            await Task.Run(async () =>
            {
                try
                {
                    ProcessStartInfo startInfo = new()
                    {
#if UNITY_EDITOR_WIN
                        FileName = "cmd.exe",
                        Arguments = $"/c {cmd}",
#else
                        FileName = File.Exists("/bin/zsh") ? "/bin/zsh" : 
                                    File.Exists("/bin/bash") ? "/bin/bash" : "/bin/sh",
                        Arguments = $"-c \"{cmd}\"",
#endif
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WorkingDirectory = CurrentDirectory
                    };

                    BridgePath(startInfo);

                    using (_activeProcess = Process.Start(startInfo))
                    {
                        using (token.Register(ForceKill))
                        {
                            _activeProcess.OutputDataReceived += (s, a) => { if (a.Data != null) onOutput(a.Data, normalColor); };
                            _activeProcess.ErrorDataReceived += (s, a) => { if (a.Data != null) onOutput(a.Data, errorColor); };
                            _activeProcess.BeginOutputReadLine();
                            _activeProcess.BeginErrorReadLine();

                            // Instead of blocking WaitForExit(), we poll
                            while (!_activeProcess.HasExited)
                            {
                                if (token.IsCancellationRequested)
                                    break;

                                await Task.Delay(50);
                            }

                            // Flush final logs
                            _activeProcess.WaitForExit(100);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                        onOutput($"[ERR] {ex.Message}", errorColor);
                }
                finally
                {
                    _activeProcess = null;
                }
            }, token);
        }

        private void ForceKill()
        {
            Process snapshotProcess = _activeProcess;
            if (snapshotProcess == null || snapshotProcess.HasExited)
                return;

            try
            {
                int pid = snapshotProcess.Id;
                snapshotProcess.Kill();

#if UNITY_EDITOR_WIN
                // /F = Force, /T = Tree (children), /PID = Process ID
                Process.Start(new ProcessStartInfo("taskkill", $"/F /T /PID {_activeProcess.Id}")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
#else
                // On Unix (Mac/Linux), use 'pkill -P' or 'kill' with the negative PID to kill the process group.
                Process.Start(new ProcessStartInfo("pkill", $"-P {pid}")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
#endif
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("Failed to kill process. Exception: " + e);
            }
        }

        private bool ExecuteSpecialCommand(string cmd, Action<string, Color> onOutput, Color normalColor, Color errorColor)
        {
            string trimmed = cmd.Trim();
            return cd_command(trimmed, onOutput, normalColor, errorColor)
               || cls_command(trimmed, onOutput, normalColor, errorColor);
        }

        private bool cd_command(string trimmedCmd, Action<string, Color> onOutput, Color normalColor, Color errorColor)
        {
            if (trimmedCmd.StartsWith("cd ", StringComparison.OrdinalIgnoreCase) || trimmedCmd == "cd")
            {
                // Get the target path (remove "cd" and trim)
                string path = trimmedCmd.Length > 2 ? trimmedCmd[3..].Trim() : "";

                // Handle special cases like 'cd ..' or empty 'cd'
#if UNITY_EDITOR_WIN
                // On Windows, it shows the current dir.
                if (string.IsNullOrEmpty(path))
                    return false;
#else
                // On Unix/Mac, 'cd' usually goes to Home.
                if (string.IsNullOrEmpty(path))
                    path = "~";

                // Expand the Tilde immediately
                if (path.StartsWith("~"))
                {
                    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    // Replace the first '~' with the actual home path
                    path = home + path[1..];
                }
#endif
                try
                {
                    string newPath = Path.GetFullPath(Path.Combine(CurrentDirectory, path));
                    if (Directory.Exists(newPath))
                    {
                        CurrentDirectory = newPath;
                        onOutput($"Moved to: {CurrentDirectory}", normalColor);
                        return true;
                    }
                    else
                    {
                        onOutput($"Directory not found: {path}", errorColor);
                    }
                }
                catch (Exception e)
                {
                    onOutput($"Error changing directory: {e.Message}", errorColor);
                }
            }

            return false;
        }

        private bool cls_command(string trimmedCmd, Action<string, Color> onOutput, Color normalColor, Color errorColor)
        {
            if (trimmedCmd == "cls" || trimmedCmd == "clear")
            {
                onOutput("Use Ctrl/Cmd + L to clear the terminal instead!", normalColor);
                return true;
            }
            return false;
        }

        private static void BridgePath(ProcessStartInfo info)
        {
#if !UNITY_EDITOR_WIN
            // Unix systems often need explicit paths for Homebrew, local bins, etc.
            string extraPaths = "/usr/local/bin:/usr/bin:/bin:/usr/sbin:/sbin:/opt/homebrew/bin";
            string currentPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            
            if (!string.IsNullOrEmpty(currentPath))
            {
                info.EnvironmentVariables["PATH"] = $"{currentPath}:{extraPaths}";
            }
            else
            {
                info.EnvironmentVariables["PATH"] = extraPaths;
            }
#endif
        }

        public bool Kill()
        {
            if (_activeProcess != null && !_activeProcess.HasExited)
            {
                _cts?.Cancel();
                return _activeProcess.HasExited;
            }
            return _activeProcess == null || _activeProcess.HasExited;
        }

        public bool IsRunning() => _activeProcess != null && !_activeProcess.HasExited;

        public void Dispose()
        {
            Kill();
            _cts?.Dispose();
            _cts = null;
            _activeProcess?.Dispose();
            _activeProcess = null;
        }
    }
}