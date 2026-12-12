using System.IO;
using UnityEngine;

// The real storage for SaveSlots: files in one folder (Application.persistentDataPath in the game).
public class FileSaveStorage : ISaveStorage
{
    readonly string folder;

    public FileSaveStorage(string folder) { this.folder = folder; }

    string PathOf(string name) => Path.Combine(folder, name);

    public bool Exists(string name) => File.Exists(PathOf(name));
    public string Read(string name) => File.ReadAllText(PathOf(name));
    public void Write(string name, string text) => File.WriteAllText(PathOf(name), text);
    public void Delete(string name) => File.Delete(PathOf(name));
    public void Move(string from, string to) => File.Move(PathOf(from), PathOf(to));
}

// Snapshots as JSON with Unity's JsonUtility (which throws ArgumentException on bad JSON).
public class UnityJsonSnapshotSerializer : ISnapshotSerializer
{
    public string ToText(RunSnapshot snapshot) => JsonUtility.ToJson(snapshot, true);
    public RunSnapshot FromText(string text) => JsonUtility.FromJson<RunSnapshot>(text);
}
