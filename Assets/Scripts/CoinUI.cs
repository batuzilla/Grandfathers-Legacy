using UnityEngine;
using UnityEngine.UI;

public class CoinUI : MonoBehaviour
{
    public Text coinText;

    void OnEnable() { Coin.OnTotalChanged += Refresh; }
    void OnDisable() { Coin.OnTotalChanged -= Refresh; }
    void Start() { Refresh(Coin.Total); }

    int shown = -1;
    float punch;

    void Refresh(int total)
    {
        if (shown >= 0 && total > shown) punch = 1f;   // altın artınca sayı zıplasın
        shown = total;
        coinText.text = total.ToString();
    }

    void Update()
    {
        if (punch <= 0f) return;
        punch = Mathf.Max(0f, punch - Time.unscaledDeltaTime * 5f);
        float s = 1f + 0.35f * punch;
        coinText.rectTransform.localScale = new Vector3(s, s, 1f);
    }
}