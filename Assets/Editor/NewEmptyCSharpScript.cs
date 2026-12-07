using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class GitBranchTitle
{
    static GitBranchTitle()
    {
        EditorApplication.updateMainWindowTitle -= UpdateTitle;
        EditorApplication.updateMainWindowTitle += UpdateTitle;
        EditorApplication.UpdateMainWindowTitle();
    }

    static void UpdateTitle(ApplicationTitleDescriptor desc)
    {
        string headPath = Path.Combine(Directory.GetCurrentDirectory(), ".git", "HEAD");
        if (!File.Exists(headPath)) return;

        string headContent = File.ReadAllText(headPath).Trim();
        string branchName = headContent.StartsWith("ref: refs/heads/")
            ? headContent.Substring("ref: refs/heads/".Length)
            : headContent.Substring(0, 7);

        desc.title += $"  |  Branch: {branchName}";
    }
}
