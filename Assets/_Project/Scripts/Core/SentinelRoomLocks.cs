using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public sealed class SentinelRoomLocks : MonoBehaviour
{
    private sealed class Room
    {
        public string name;
        public float minX;
        public float maxX;
        public Health[] guards;
        public GameObject[] gates;
        public bool cleared;
    }

    private readonly List<Room> rooms = new List<Room>();
    private Transform player;
    private Health playerHealth;
    private Room activeRoom;
    private Material gateMaterial;

    public void Initialize(Health hero, SentinelTrialRoster roster)
    {
        if (hero == null || roster == null || roster.sentinels == null) return;
        StartCoroutine(PrepareRooms(hero, roster));
    }

    private IEnumerator PrepareRooms(Health hero, SentinelTrialRoster roster)
    {
        yield return null;
        GameObject expansion = GameObject.Find("AetherWorldExpansion");
        if (expansion == null) { Debug.LogError("Áreas da provação não encontradas para os selos.", this); yield break; }
        playerHealth = hero;
        player = hero.transform;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            gateMaterial = new Material(shader);
            gateMaterial.color = new Color(0.45f, 0.025f, 0.035f);
        }
        AddRoom(expansion.transform, roster, "Oficina", -49f, -27f, new[] { -24.5f });
        AddRoom(expansion.transform, roster, "Guarnição", 27f, 49f, new[] { 24.5f, 51f });
        AddRoom(expansion.transform, roster, "Reator", 53f, 75f, new[] { 51f });
    }

    private void AddRoom(Transform root, SentinelTrialRoster roster, string roomName, float minX, float maxX, float[] entrances)
    {
        Transform area = root.Find(roomName);
        SentinelAlertGroup group = area != null ? area.GetComponent<SentinelAlertGroup>() : null;
        if (group == null) { Debug.LogError("Grupo de sentinelas ausente: " + roomName, this); return; }
        List<Health> guards = new List<Health>();
        foreach (Health guard in roster.sentinels)
        {
            SentinelAI ai = guard != null ? guard.GetComponent<SentinelAI>() : null;
            if (ai != null && ai.alertGroup == group && !guards.Contains(guard)) guards.Add(guard);
        }
        if (guards.Count == 0) { Debug.LogError("Nenhuma sentinela registrada: " + roomName, this); return; }
        Room room = new Room { name = roomName, minX = minX, maxX = maxX, guards = guards.ToArray(), gates = new GameObject[entrances.Length] };
        for (int i = 0; i < entrances.Length; i++)
        {
            GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "Selo de combate - " + roomName;
            int boundaryLayer = LayerMask.NameToLayer(PlayerBoundaryPhysics.LayerName);
            if (boundaryLayer >= 0) gate.layer = boundaryLayer;
            else Debug.LogError("Layer PlayerBoundary ausente; confira as colisões dos selos.", this);
            gate.transform.SetParent(transform, false);
            gate.transform.position = new Vector3(entrances[i], 3.5f, 50f);
            gate.transform.localScale = new Vector3(1f, 9f, 22f);
            if (gateMaterial != null) gate.GetComponent<Renderer>().sharedMaterial = gateMaterial;
            gate.SetActive(false);
            room.gates[i] = gate;
        }
        rooms.Add(room);
    }

    private void Update()
    {
        if (player == null || playerHealth == null || playerHealth.Current <= 0)
        {
            if (activeRoom != null) SetGates(activeRoom, false);
            activeRoom = null;
            return;
        }
        if (activeRoom != null)
        {
            bool alive = false;
            foreach (Health guard in activeRoom.guards)
                if (guard != null && guard.Current > 0) { alive = true; break; }
            if (!alive)
            {
                activeRoom.cleared = true;
                SetGates(activeRoom, false);
                activeRoom = null;
            }
            return;
        }
        Vector3 position = player.position;
        if (position.z < 40f || position.z > 60f) return;
        foreach (Room room in rooms)
        {
            if (room.cleared || position.x < room.minX || position.x > room.maxX) continue;
            bool alive = false;
            foreach (Health guard in room.guards)
                if (guard != null && guard.Current > 0) { alive = true; break; }
            if (!alive) { room.cleared = true; continue; }
            activeRoom = room;
            SetGates(room, true);
            break;
        }
    }

    private static void SetGates(Room room, bool active)
    {
        foreach (GameObject gate in room.gates)
            if (gate != null) gate.SetActive(active);
    }

    private void OnDestroy()
    {
        if (gateMaterial != null) Destroy(gateMaterial);
    }
}
