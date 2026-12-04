using System.Collections.Generic;
using UnityEngine;

// GEÇİCİ TEST: diyalogları geçer, oyuncuyu ayakta tutar, en yakın ayıya / yuvaya ok atar. Test bitince silinecek.
public class TestPilot : MonoBehaviour
{
    public static TestPilot Instance;
    public static readonly List<string> Log = new List<string>();
    public bool fire = true;
    public bool godMode = true;
    float next;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        DialogueUI.TestAutoAdvance = true;
        Application.logMessageReceived += (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception) Log.Add(type + ": " + msg); };
    }

    void OnDestroy() { if (Instance == this) DialogueUI.TestAutoAdvance = false; }

    void Update()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        if (godMode) { var h = p.GetComponent<Health>(); if (h != null && !h.IsDead && h.Current < h.maxHealth * 0.6f) h.Heal(h.maxHealth); }
        if (!fire || Time.time < next) return;
        var bs = p.GetComponent<BowShooter>();
        if (bs == null || bs.arrowPrefab == null || !bs.enabled) return;
        var inv = InventoryController.Instance;
        if (inv == null || inv.weaponPivot == null || !inv.weaponPivot.activeInHierarchy) return;

        Vector2 from = p.transform.position;
        Vector2 best = Vector2.zero; float bestD = 9f; bool found = false;
        foreach (var e in Enemy.All) if (e != null && !e.IsDead) { float d = Vector2.Distance(from, e.transform.position); if (d < bestD) { bestD = d; best = e.transform.position; found = true; } }
        if (!found) foreach (var den in BearDen.All) if (den != null && !den.Closed) { Vector2 c = (Vector2)den.transform.position + Vector2.up * 0.7f; float d = Vector2.Distance(from, c); if (d < bestD) { bestD = d; best = c; found = true; } }
        if (!found) return;
        next = Time.time + 0.25f;
        Vector2 dir = (best - from).normalized;
        var a = Instantiate(bs.arrowPrefab, from + dir * 0.5f, Quaternion.identity);
        a.Launch(dir);
    }
}
