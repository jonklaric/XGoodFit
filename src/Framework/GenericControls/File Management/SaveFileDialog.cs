#nullable enable
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using GenericControls;

namespace WpfCompat;

/// <summary>
/// A dialog to choose where to save a file: WPF's <c>Microsoft.Win32.SaveFileDialog</c>. It's here, not beside
/// WpfCompat's other file dialogs, because it asks with <see cref="MessageBox"/>.
/// </summary>
public sealed class SaveFileDialog : FileDialog
{
    /// <summary>Whether to ask before overwriting an existing file.</summary>
    public bool OverwritePrompt { get; set; } = true;

    /// <summary>Kept for source compatibility: whether to ask before creating a new file.</summary>
    public bool CreatePrompt { get; set; }

    /// <inheritdoc/>
    protected override async Task<string[]> PickAsync(Window owner)
    {
        IStorageProvider storage = owner.StorageProvider;
        IReadOnlyList<FilePickerFileType> types = FileTypes();
        // Avalonia's Linux pickers add an extension after their dialog has closed, and none to a name with a dot in it.
        // Without a default one, and with a first pattern that has none, they return the name as typed.
        bool onLinux = OperatingSystem.IsLinux();
        FilePickerFileType[] choices = types.Select(t => !onLinux ? t : new FilePickerFileType(t.Name) { Patterns = ["*.", .. t.Patterns!] }).ToArray();
        SaveFilePickerResult result = await storage.SaveFilePickerWithResultAsync(new FilePickerSaveOptions
        {
            Title = Title,
            SuggestedFileName = string.IsNullOrEmpty(FileName) ? null : Path.GetFileName(FileName),
            DefaultExtension = onLinux ? null : DefaultExtension(),
            FileTypeChoices = choices.Length == 0 ? null : choices,
            SuggestedFileType = choices.ElementAtOrDefault(FilterIndex - 1),
            ShowOverwritePrompt = OverwritePrompt,
            SuggestedStartLocation = await StartFolderAsync(storage),
        });
        if (result.File?.TryGetLocalPath() is not { } path)
        {
            return [];
        }
        int chosen = Array.IndexOf(choices, result.SelectedFileType);
        if (chosen >= 0)
        {
            FilterIndex = chosen + 1;
        }
        if (onLinux)
        {
            string typed = path;
            path = WithExtension(typed, types);
            // The system's dialog has asked about the name as typed. After a No, it opens again, as on Windows.
            if (OverwritePrompt && path != typed && File.Exists(path)
                && MessageBox.Show(owner, $"{Path.GetFileName(path)} already exists.\nDo you want to replace it?", "Confirm Save As",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                FileName = path;
                InitialDirectory = Path.GetDirectoryName(path);
                return await PickAsync(owner);
            }
        }
        return [path];
    }

    /// <summary>
    /// <paramref name="path"/> with the chosen type's extension added, unless it ends in one of the offered ones.
    /// Text after another dot isn't an extension: "Flow at St. Louis", "Site 2.5".
    /// </summary>
    private string WithExtension(string path, IReadOnlyList<FilePickerFileType> types)
    {
        static IEnumerable<string> Extensions(FilePickerFileType type) =>
            type.Patterns!.Where(p => p.StartsWith("*.") && p != "*.*").Select(p => p[1..]);

        if (types.SelectMany(Extensions).Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
        {
            return path;
        }
        string? extension = types.Skip(FilterIndex - 1).Take(1).SelectMany(Extensions).FirstOrDefault();
        if (extension is null && !Path.HasExtension(path) && DefaultExtension() is { } defaultExtension)
        {
            extension = "." + defaultExtension;
        }
        return path + extension;
    }
}
