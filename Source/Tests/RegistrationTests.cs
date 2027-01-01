using System;
using System.Collections.Generic;
using System.IO;

static class RegistrationTests
{
    sealed class Fake : Registration.IValues
    {
        public Dictionary<string,object> entries = new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
        public int writes, removes;
        public object Read(string name) { object value; entries.TryGetValue(name, out value); return value; }
        public void Enable(string name) { entries.Add(name, 0); ++writes; }
        public void Remove(string name) { entries.Remove(name); ++removes; }
        public void Dispose() {}
    }

    static void Check(bool result) { if (!result) throw new Exception("Registration assertion failed"); }
    static void Main()
    {
        string name = Path.GetFullPath("fixture layer.json");
        Fake key = new Fake();
        key.entries["another layer"] = 0;
        var lease = new Registration("fixture layer.json", () => key);
        Check(Object.Equals(key.Read(name), 0) && key.writes == 1);
        using (new Registration(name.ToUpperInvariant(), () => key)) {}
        Check(key.writes == 1 && key.removes == 0);
        lease.Dispose();
        lease.Dispose();
        Check(key.Read(name) == null && key.removes == 1 && key.entries.Count == 1);
        foreach (object disabled in new object[] { 1, "0", 0L, DBNull.Value })
        {
            key.entries[name] = disabled;
            try { using (new Registration(name, () => key)) {} throw new Exception("Accepted conflict"); }
            catch (InvalidOperationException) {}
            Check(Object.Equals(key.Read(name), disabled) && key.writes == 1 && key.removes == 1);
        }
        key.entries.Remove(name);
        using (new Registration(name, () => key)) key.entries[name] = 1;
        Check(Object.Equals(key.Read(name), 1) && key.removes == 1);
        key.entries.Remove(name);
        using (new Registration(name, () => key)) key.entries.Remove(name);
        Check(key.entries.Count == 1 && key.removes == 1 && key.writes == 3);
        try { using (new Registration("missing.json", () => { throw new Exception("Opened registry"); })) {} }
        catch (FileNotFoundException) { Console.WriteLine("PASS registration mock, conflict, external edit, double disposal, missing manifest"); return; }
        throw new Exception("Missing file accepted");
    }
}
