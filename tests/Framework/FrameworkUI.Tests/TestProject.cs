using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Media;
using FrameworkInterfaces;

namespace FrameworkUI.Tests;

/// <summary>
/// An in-memory project for the shell's tests: element collections of <see cref="TestElement"/>s, with
/// the layout strings and dirty flags a project file keeps, and a log of the calls the shell makes. Its
/// "file" is the elements of each collection when it was created or last saved: <see cref="Close"/>
/// empties the collections and <see cref="Open"/> fills them from the file, as a project file does.
/// </summary>
public sealed class TestProject : IProject
{
    private string _name = "Test Project";
    private string _fullFileName;
    private string _avalonDockLayout = string.Empty;
    private string _projectExplorerLayout = string.Empty;
    private readonly Dictionary<TestElementCollection, IElement[]> _file = [];

    /// <summary>Creates a project with collections of the given names, each with its elements.</summary>
    public TestProject(string fullFileName, params (string Collection, string[] Elements)[] collections)
    {
        _fullFileName = fullFileName;
        var list = new List<IElementCollection>();
        foreach ((string name, string[] elements) in collections)
        {
            var collection = new TestElementCollection(name, this);
            foreach (string element in elements)
            {
                collection.Add(new TestElement(element, collection));
            }
            list.Add(collection);
            _file[collection] = [.. collection];
        }
        ElementCollections = new ReadOnlyCollection<IElementCollection>(list);
    }

    /// <summary>The calls the shell has made, in order: Open, Save, Close, CreateNew, SaveAs.</summary>
    public List<string> Calls { get; } = [];

    public string Name { get => _name; set { _name = value; Changed(nameof(Name)); } }

    public string Description { get; set; } = "A project for the tests.";

    public DateTime CreationDate { get; } = new(2026, 10, 30, 9, 0, 0);

    public DateTime LastModified { get; } = new(2026, 10, 30, 10, 0, 0);

    public bool IsDirty { get; set; }

    public string NameOnDisk => _name;

    public string FullFileName { get => _fullFileName; set { _fullFileName = value; Changed(nameof(FullFileName)); } }

    public ReadOnlyCollection<IElementCollection>? ElementCollections { get; }

    public string SoftwareVersion => "1.0.0";

    public string? FileDirectory => Path.GetDirectoryName(FullFileName);

    public string AvalonDockLayout { get => _avalonDockLayout; set { if (_avalonDockLayout != value) { _avalonDockLayout = value; LayoutDirty = true; } } }

    public string ProjectExplorerLayout { get => _projectExplorerLayout; set { if (_projectExplorerLayout != value) { _projectExplorerLayout = value; LayoutDirty = true; } } }

    public bool LayoutDirty { get; set; }

    public string AvalonDockLayoutPrevious { get; set; } = string.Empty;

    public string ProjectExplorerLayoutPrevious { get; set; } = string.Empty;

    public IImage ProjectImage => null!;

    public event PreviewObjectSavedEventHandler? PreviewObjectSaved;

    public event ObjectSavedEventHandler? ObjectSaved;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The collection with <paramref name="name"/>.</summary>
    public TestElementCollection Collection(string name) => (TestElementCollection)ElementCollections!.First(c => c.Name == name);

    public void Open()
    {
        Calls.Add(nameof(Open));
        foreach ((TestElementCollection collection, IElement[] elements) in _file)
        {
            collection.Load(elements);
        }
        IsDirty = false;
    }

    /// <summary>A file that can't be written.</summary>
    public string? ReadOnlyFile { get; set; }

    public void Save()
    {
        Calls.Add(nameof(Save));
        if (FullFileName == ReadOnlyFile)
        {
            throw new IOException("It's read-only.");
        }
        bool cancel = false;
        PreviewObjectSaved?.Invoke(this, ref cancel);
        foreach (TestElementCollection collection in _file.Keys)
        {
            _file[collection] = [.. collection];
        }
        IsDirty = false;
        LayoutDirty = false;
        ObjectSaved?.Invoke(this);
    }

    public void CreateNew(string newFullFileName) => Calls.Add($"{nameof(CreateNew)} {newFullFileName}");

    public void Close()
    {
        Calls.Add(nameof(Close));
        foreach (TestElementCollection collection in _file.Keys)
        {
            collection.Clear();
        }
    }

    public void SaveAs(string newFullFileName) => Calls.Add($"{nameof(SaveAs)} {newFullFileName}");

    public void ZipProject(string zipFileName) => Calls.Add($"{nameof(ZipProject)} {zipFileName}");

    public bool IsValid() => true;

    public void Compact() => Calls.Add(nameof(Compact));

    public void Optimize() => Calls.Add(nameof(Optimize));

    private void Changed(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

/// <summary>An in-memory element collection.</summary>
public sealed class TestElementCollection(string name, IProject project) : IElementCollection
{
    private readonly List<IElement> _elements = [];

    public string Name { get; } = name;

    public IProject ParentProject { get; } = project;

    public ReadOnlyCollection<IElementCollection> ElementCollections { get; set; } = new([]);

    public bool IsDirty => _elements.Any(e => e.IsDirty);

    public string NameOnDisk => Name;

    public int Count => _elements.Count;

    public bool IsReadOnly => false;

    public IElement this[int index] { get => _elements[index]; set => _elements[index] = value; }

    public event ElementAddedEventHandler? ElementAdded;

    /// <summary>How many handlers listen to <see cref="ElementAdded"/>.</summary>
    public int ElementAddedListeners => ElementAdded?.GetInvocationList().Length ?? 0;

    public event ElementRemovedEventHandler? ElementRemoved;

    public event EventHandler? ElementIsDirtyChanged;

    public event PreviewObjectSavedEventHandler? PreviewObjectSaved;

    public event ObjectSavedEventHandler? ObjectSaved;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Add(IElement item)
    {
        _elements.Add(item);
        ElementAdded?.Invoke(item);
    }

    public void Insert(int index, IElement item)
    {
        _elements.Insert(index, item);
        ElementAdded?.Invoke(item);
    }

    public bool Remove(IElement item)
    {
        bool removed = _elements.Remove(item);
        if (removed) ElementRemoved?.Invoke(item);
        return removed;
    }

    public void RemoveAt(int index) => Remove(_elements[index]);

    public void Clear() => _elements.Clear();

    /// <summary>Replaces the elements, as opening a project file does, without raising events.</summary>
    public void Load(IEnumerable<IElement> elements)
    {
        _elements.Clear();
        _elements.AddRange(elements);
    }

    public bool Contains(IElement item) => _elements.Contains(item);

    public void CopyTo(IElement[] array, int arrayIndex) => _elements.CopyTo(array, arrayIndex);

    public int IndexOf(IElement item) => _elements.IndexOf(item);

    public IEnumerator<IElement> GetEnumerator() => _elements.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Sort(IComparer<IElement> sortAction) => _elements.Sort(sortAction);

    public void MoveElement(IElement element, int startIndex, int endIndex)
    {
        _elements.RemoveAt(startIndex);
        _elements.Insert(endIndex, element);
    }

    public void Delete() => _elements.Clear();

    public void InsertFromExternalProject(int index, string elementName, string elementType, string fullFileName) =>
        Insert(index, new TestElement(elementName, this));

    public void Open()
    {
    }

    public void Save()
    {
        bool cancel = false;
        PreviewObjectSaved?.Invoke(this, ref cancel);
        ObjectSaved?.Invoke(this);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
        ElementIsDirtyChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>An in-memory element, which counts its saves and opens.</summary>
public sealed class TestElement(string name, IElementCollection collection) : IElement
{
    private string _name = name;
    private bool _isDirty;

    public string Name { get => _name; set { _name = value; Changed(nameof(Name)); Changed(nameof(DisplayName)); } }

    public string Description { get; set; } = $"The element {name}.";

    public DateTime CreationDate { get; } = new(2026, 10, 30, 9, 0, 0);

    public DateTime LastModified { get; } = new(2026, 10, 30, 10, 0, 0);

    public string DisplayName => Name;

    public IElementCollection ParentCollection { get; } = collection;

    public IImage ElementImage => null!;

    public string? ElementImageResourceKey => "ProjectPropertiesImage";

    public bool CanCopyFromExternal => true;

    public bool IsValid => true;

    public bool IsDirty { get => _isDirty; set { _isDirty = value; Changed(nameof(IsDirty)); } }

    public string NameOnDisk => Name;

    public int Saves { get; private set; }

    /// <summary>How many times the element was opened (reverted).</summary>
    public int Opens { get; private set; }

    /// <summary>Whether opening it changes it, as opening an element of an older version does.</summary>
    public bool ChangesWhenOpened { get; init; }

    public event PreviewDeletedEventHandler? PreviewDeleted;

    public event DeletedEventHandler? Deleted;

    public event PreviewObjectSavedEventHandler? PreviewObjectSaved;

    public event ObjectSavedEventHandler? ObjectSaved;

    public event PropertyChangedEventHandler? PropertyChanged;

    public IElement Copy(string? newName = null) => new TestElement(newName ?? Name, ParentCollection);

    public IElement CopyFromExternal(string itemName, string fullFileName) => new TestElement(itemName, ParentCollection);

    public void Delete()
    {
        bool cancel = false;
        PreviewDeleted?.Invoke(this, ref cancel);
        if (cancel) return;
        ParentCollection.Remove(this);
        Deleted?.Invoke(this);
    }

    public void Open()
    {
        Opens++;
        IsDirty = ChangesWhenOpened;
    }

    public void Save()
    {
        bool cancel = false;
        PreviewObjectSaved?.Invoke(this, ref cancel);
        Saves++;
        IsDirty = false;
        ObjectSaved?.Invoke(this);
    }

    private void Changed(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
