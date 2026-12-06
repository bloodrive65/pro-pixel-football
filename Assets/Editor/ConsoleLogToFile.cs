using System;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace ProPixelFootball.EditorTools
{
    /// <summary>
    /// Copies Unity Console warnings and errors (and "[PPF]" messages) into Logs/PPF_Console.txt
    /// inside the project, so an AI helper can read what went wrong without screenshots.
    /// The Logs folder is not uploaded to GitHub.
    /// Menu: Pro Pixel Football > Open Console Log
    /// </summary>
    [InitializeOnLoad]
    public static class ConsoleLogToFile
    {
        static readonly object Gate = new object();
        public static readonly string LogPath =
            Path.Combine(Directory.GetCurrentDirectory(), "Logs", "PPF_Console.txt");
        const long MaxBytes = 2 * 1024 * 1024;

        static ConsoleLogToFile()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            if (!SessionState.GetBool("PPF_LogStarted", false))
            {
                SessionState.SetBool("PPF_LogStarted", true);
                Write("==== Unity editor session started " + DateTime.Now + " (Unity " + Application.unityVersion + ") ====");
            }
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            CompilationPipeline.assemblyCompilationFinished -= OnCompiled;
            CompilationPipeline.assemblyCompilationFinished += OnCompiled;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            bool ours = message != null && message.StartsWith("[PPF]");
            if (type == LogType.Log && !ours) return;
            string text = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + type + ": " + message;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                text += "\n" + stack;
            Write(text);
        }

        static void OnCompiled(string assembly, CompilerMessage[] messages)
        {
            foreach (var m in messages)
            {
                if (m.type != CompilerMessageType.Error && m.type != CompilerMessageType.Warning) continue;
                Write("[" + DateTime.Now.ToString("HH:mm:ss") + "] Compile " + m.type + " (" + Path.GetFileName(assembly) + "): " +
                      m.file + "(" + m.line + "," + m.column + "): " + m.message);
            }
        }

        static void Write(string line)
        {
            try
            {
                lock (Gate)
                {
                    var info = new FileInfo(LogPath);
                    if (info.Exists && info.Length > MaxBytes)
                    {
                        string old = LogPath + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(LogPath, old);
                    }
                    File.AppendAllText(LogPath, line + Environment.NewLine);
                }
            }
            catch { /* never let logging break the editor */ }
        }

        [MenuItem("Pro Pixel Football/Open Console Log", priority = 100)]
        static void Open()
        {
            if (!File.Exists(LogPath)) Write("(log created)");
            EditorUtility.RevealInFinder(LogPath);
        }
    }
}
