using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerDeath : MonoBehaviour
{
    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        health.OnDied += Die;
    }

    void OnDisable()
    {
        health.OnDied -= Die;
    }

#if UNITY_EDITOR
    // Test kısayolu: sadece Unity editöründe çalışır, build'de yok.
    void Update()
    {
        #if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.F9)) health.TakeDamage(10f);   // K artık skill ağacı   // sadece editörde test için
#endif
    }
#endif

    void Die()
    {
        GetComponent<PlayerController>().enabled = false;
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        GetComponent<Animator>().SetFloat("Speed", 0f);
        Debug.Log("Öldün!");
    }
}