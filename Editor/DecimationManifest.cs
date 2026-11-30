using System.Collections.Generic;
using UnityEngine;

public class DecimationManifest : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public string baseName;
        public string originalGuid;
        public string decimatedGuid;
    }

    public List<Entry> entries = new List<Entry>();

    public void Upsert(string baseName, string originalGuid, string decimatedGuid)
    {
        foreach (var e in entries)
        {
            if (e.decimatedGuid == decimatedGuid)
            {
                e.baseName = baseName;
                e.originalGuid = originalGuid;
                return;
            }
        }
        entries.Add(new Entry { baseName = baseName, originalGuid = originalGuid, decimatedGuid = decimatedGuid });
    }

    public bool TryGetOriginal(string decimatedGuid, out string originalGuid)
    {
        foreach (var e in entries)
        {
            if (e.decimatedGuid == decimatedGuid)
            {
                originalGuid = e.originalGuid;
                return true;
            }
        }
        originalGuid = null;
        return false;
    }
}
