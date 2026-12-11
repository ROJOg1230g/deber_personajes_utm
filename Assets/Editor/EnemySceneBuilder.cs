#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menú "Tarea > Crear escena del enemigo": arma la escena completa y asigna referencias.
/// </summary>
public static class EnemySceneBuilder
{
    [MenuItem("Tarea/Crear escena del enemigo")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Suelo
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Suelo";
        ground.transform.localScale = new Vector3(4f, 1f, 4f);
        SetColor(ground, new Color(0.35f, 0.4f, 0.35f));

        // Puntos de patrulla (objetos vacíos independientes)
        var posA = new GameObject("posA").transform;
        posA.position = new Vector3(-6f, 0.5f, 0f);
        var posB = new GameObject("posB").transform;
        posB.position = new Vector3(6f, 0.5f, 0f);

        // Personaje
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Personaje";
        player.transform.position = new Vector3(0f, 1f, 9f);
        SetColor(player, new Color(0.2f, 0.5f, 1f));
        player.AddComponent<PlayerMovement>();

        // Enemigo
        var enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
        enemy.name = "Enemigo";
        enemy.transform.position = new Vector3(-6f, 0.5f, 0f);
        SetColor(enemy, new Color(0.85f, 0.2f, 0.2f));

        // "Nariz" para ver hacia dónde mira el enemigo
        var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nose.name = "Frente";
        Object.DestroyImmediate(nose.GetComponent<Collider>());
        nose.transform.SetParent(enemy.transform, false);
        nose.transform.localPosition = new Vector3(0f, 0.2f, 0.6f);
        nose.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
        SetColor(nose, Color.yellow);

        var ai = enemy.AddComponent<EnemyAI>();
        var so = new SerializedObject(ai);
        so.FindProperty("posA").objectReferenceValue = posA;
        so.FindProperty("posB").objectReferenceValue = posB;
        so.FindProperty("targetCharacter").objectReferenceValue = player.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Cámara cenital-inclinada
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 18f, -12f);
            cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        }

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/EnemigoInteligente.unity");
        Selection.activeGameObject = enemy;
        Debug.Log("Escena 'EnemigoInteligente' creada. Pulsa Play y mueve al personaje con WASD.");
    }

    private static void SetColor(GameObject go, Color c)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        r.sharedMaterial = mat;
    }
}
#endif
