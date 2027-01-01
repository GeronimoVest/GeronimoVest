using System;
using System.IO;
using Microsoft.Win32;

// OpenXR 1.0.25 checks the 64-bit current-user hive for non-elevated x64 games.
// Only the manifest value is ours. Other layers and the key itself are shared.
public sealed class Registration : IDisposable
{
    const string KeyPath = @"SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit";
    readonly string path;
    readonly Func<IValues> open;
    readonly object gate = new object();
    bool owned;

    internal interface IValues : IDisposable
    {
        object Read(string name);
        void Enable(string name);
        void Remove(string name);
    }

    sealed class Values : IValues
    {
        readonly RegistryKey key;
        internal Values()
        {
            using (var hive = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                key = hive.CreateSubKey(KeyPath);
            if (key == null) throw new IOException("Cannot open the OpenXR layer registry key.");
        }
        public object Read(string name)
        {
            // Unrecognized registry types can also return null. Check the name
            // separately so those values cannot be mistaken for free slots.
            foreach (string existing in key.GetValueNames())
                if (String.Equals(existing, name, StringComparison.OrdinalIgnoreCase))
                    return key.GetValue(existing, null, RegistryValueOptions.DoNotExpandEnvironmentNames) ?? DBNull.Value;
            return null;
        }
        public void Enable(string name) { key.SetValue(name, 0, RegistryValueKind.DWord); }
        public void Remove(string name) { key.DeleteValue(name, false); }
        public void Dispose() { key.Dispose(); }
    }

    public Registration(string manifestPath) : this(manifestPath, () => new Values()) {}

    internal Registration(string manifestPath, Func<IValues> openValues)
    {
        path = Path.GetFullPath(manifestPath);
        if (!String.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(path))
            throw new FileNotFoundException("Missing OpenXR layer manifest.", path);
        if (path.Length >= 1023) throw new PathTooLongException("Extract the mod to a shorter path.");
        open = openValues;
        using (var key = open())
        {
            object previous = key.Read(path);
            if (previous != null)
            {
                // A REG_DWORD is returned as Int32. Never adopt an existing value.
                if (Object.Equals(previous, 0)) return;
                throw new InvalidOperationException("This OpenXR manifest already has a disabled or conflicting registry value. It was left unchanged.");
            }
            key.Enable(path);
            owned = true;
        }
        AppDomain.CurrentDomain.ProcessExit += OnExit;
    }

    void OnExit(object sender, EventArgs args)
    {
        try { Dispose(); }
        catch (Exception ex) { Console.Error.WriteLine("OpenXR cleanup failed for " + path + ": " + ex.Message); }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (!owned) return;
            using (var key = open())
                if (Object.Equals(key.Read(path), 0)) key.Remove(path);
            owned = false;
            AppDomain.CurrentDomain.ProcessExit -= OnExit;
        }
    }
}
