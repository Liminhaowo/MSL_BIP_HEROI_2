using System.Collections.Generic;
using UnityEngine;

public sealed class SentinelAlertGroup : MonoBehaviour
{
    private readonly List<SentinelAI> members = new List<SentinelAI>();
    private readonly Dictionary<SentinelAI, int> slots = new Dictionary<SentinelAI, int>();

    public int Register(SentinelAI member)
    {
        if (member == null) return -1;
        if (slots.TryGetValue(member, out int existing)) return existing;
        int slot = 0;
        while (slots.ContainsValue(slot)) slot++;
        members.Add(member);
        slots.Add(member, slot);
        return slot;
    }

    public void Unregister(SentinelAI member)
    {
        members.Remove(member);
        slots.Remove(member);
    }

    public void Alert(SentinelAI source, Vector3 lastPosition)
    {
        foreach (SentinelAI member in members)
            if (member != null && member != source && member.isActiveAndEnabled)
                member.ReceiveAlert(lastPosition);
    }
}
