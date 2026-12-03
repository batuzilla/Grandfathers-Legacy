using UnityEngine;

// Ana menüde kamerayı kalenin üzerinde yavaşça gezdirir (sinematik, hafif yakınlaşıp uzaklaşan).
public class MenuCamera : MonoBehaviour
{
    public Vector2 center = new Vector2(-0.5f, 0.5f);
    public Vector2 range = new Vector2(4.5f, 2.5f);
    public float speed = 0.035f;
    public float size = 7.6f;
    public float sizeRange = 0.5f;

    Camera cam;

    void Start() { cam = GetComponent<Camera>(); }

    void LateUpdate()
    {
        float t = Time.time * speed * Mathf.PI * 2f;
        Vector2 p = center + new Vector2(Mathf.Sin(t) * range.x, Mathf.Sin(t * 0.63f + 0.8f) * range.y);
        transform.position = new Vector3(p.x, p.y, -10f);
        if (cam != null) cam.orthographicSize = size + Mathf.Sin(t * 0.41f) * sizeRange;
    }
}
