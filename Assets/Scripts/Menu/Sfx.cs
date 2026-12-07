using UnityEngine;

// Yeni sistemlerin sesleri (Ninja Adventure ses paketi, CC0). Klipler SkillAssets'te "sfx/<ad>" anahtarıyla durur.
// Kullanım: Sfx.Play("anvil");  Sfx.PlayAt("anvil", pos, 9f) — oyuncu uzaksa sessiz
public static class Sfx
{
    public static AudioClip Clip(string key) { return SkillAssets.Get<AudioClip>("sfx/" + key); }

    public static void Play(string key, float volume = 1f, float pitch = 1f)
    {
        var c = Clip(key);
        if (c != null) AudioManager.Instance.PlaySfxPitched(c, volume, pitch);
    }

    // Konumlu: oyuncuya uzaklığa göre kısılır, menzil dışında çalmaz
    public static void PlayAt(string key, Vector2 pos, float range = 10f, float volume = 1f, float pitch = 1f)
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        float d = Vector2.Distance(p.transform.position, pos);
        if (d > range) return;
        Play(key, volume * Mathf.Lerp(1f, 0.25f, d / range), pitch);
    }
}
