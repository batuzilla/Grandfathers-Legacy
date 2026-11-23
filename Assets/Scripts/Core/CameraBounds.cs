using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

// Kamerayı harita sınırları içinde tutar (Cinemachine Confiner 2D).
// Sınır, "Ignore Raycast" katmanında bir tetikleyici çokgendir; fizik sorgularını etkilemez.
public static class CameraBounds
{
    public static void Setup(GameObject cinemachineCamera, Scene scene, Rect worldRect)
    {
        var go = GameObject.Find("CameraBounds");
        if (go == null || go.scene != scene)
        {
            go = new GameObject("CameraBounds");
            SceneManager.MoveGameObjectToScene(go, scene);
        }
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        go.transform.position = Vector3.zero;

        var poly = go.GetComponent<PolygonCollider2D>();
        if (poly == null) poly = go.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.points = new[]
        {
            new Vector2(worldRect.xMin, worldRect.yMin), new Vector2(worldRect.xMax, worldRect.yMin),
            new Vector2(worldRect.xMax, worldRect.yMax), new Vector2(worldRect.xMin, worldRect.yMax),
        };

        var confiner = cinemachineCamera.GetComponent<CinemachineConfiner2D>();
        if (confiner == null) confiner = cinemachineCamera.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = poly;
        confiner.InvalidateBoundingShapeCache();
    }
}
