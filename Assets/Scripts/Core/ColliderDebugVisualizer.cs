using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Draws Physics2D BoxCollider2D outlines directly in the Game view during Play Mode (URP-compatible).
    /// </summary>
    public class ColliderDebugVisualizer : MonoBehaviour
    {
        [SerializeField] private bool showInPlayMode = true;
        [SerializeField] private Color floorColor = new Color(0.2f, 0.9f, 1f, 0.9f);
        [SerializeField] private Color playerColor = new Color(0.2f, 1f, 0.3f, 1f);
        [SerializeField] private Color hitboxActiveColor = new Color(1f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color wallBounceColor = new Color(1f, 0.85f, 0.2f, 0.9f);
        [SerializeField] private Color enemyColor = new Color(1f, 0.35f, 0.85f, 0.95f);
        [SerializeField] private Color legGapColor = new Color(1f, 0.65f, 0.1f, 0.95f);

        private Material _lineMaterial;

        private void OnEnable() => RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        private void OnDisable() => RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
                showInPlayMode = !showInPlayMode;
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (!Application.isPlaying || !showInPlayMode || cam.cameraType != CameraType.Game)
                return;

            EnsureMaterial();
            if (_lineMaterial == null) return;

            GL.PushMatrix();
            _lineMaterial.SetPass(0);
            GL.LoadProjectionMatrix(cam.projectionMatrix);
            GL.modelview = cam.worldToCameraMatrix;
            GL.Begin(GL.LINES);

            var boxes = FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < boxes.Length; i++)
            {
                var box = boxes[i];
                if (box == null || !box.gameObject.activeInHierarchy) continue;

                Color c = ClassifyColor(box);
                if (c.a <= 0.01f) continue;

                DrawBox(box, c);
            }

            var circles = FindObjectsByType<CircleCollider2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < circles.Length; i++)
            {
                var circle = circles[i];
                if (circle == null || !circle.gameObject.activeInHierarchy || !circle.enabled) continue;

                Color c = ClassifyColor(circle);
                if (c.a <= 0.01f) continue;

                DrawCircle(circle, c);
            }

            GL.End();
            GL.PopMatrix();
        }

        private Color ClassifyColor(Collider2D col)
        {
            string n = col.gameObject.name;
            if (n.Contains("Hitbox"))
                return col.enabled ? hitboxActiveColor : new Color(1f, 0.15f, 0.15f, 0.22f);
            if (!col.enabled)
                return Color.clear;
            if (n.Contains("Inertia") || n == "Player")
                return playerColor;
            if (n.Contains("WallBounce"))
                return wallBounceColor;
            if (n.Contains("LegGap"))
                return legGapColor;
            if (n.Contains("Armoured"))
                return new Color(0.55f, 0.7f, 0.9f, 0.85f);
            if (n.Contains("Vulnerable"))
                return new Color(0.2f, 1f, 0.75f, 0.95f);
            if (n.Contains("Colossus") || n.Contains("Enemy"))
                return enemyColor;
            return floorColor;
        }

        private static void DrawCircle(CircleCollider2D circle, Color color)
        {
            const int segments = 24;
            Transform t = circle.transform;
            Vector2 center = circle.offset;
            float r = circle.radius;

            GL.Color(color);
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p0 = t.TransformPoint(center + new Vector2(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r));
                Vector3 p1 = t.TransformPoint(center + new Vector2(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r));
                GL.Vertex(p0);
                GL.Vertex(p1);
            }
        }

        private static void DrawBox(BoxCollider2D box, Color color)
        {
            Vector2 half = box.size * 0.5f + new Vector2(box.edgeRadius, box.edgeRadius);
            Vector2 center = box.offset;
            Transform t = box.transform;

            Vector3 p0 = t.TransformPoint(center + new Vector2(-half.x, -half.y));
            Vector3 p1 = t.TransformPoint(center + new Vector2(half.x, -half.y));
            Vector3 p2 = t.TransformPoint(center + new Vector2(half.x, half.y));
            Vector3 p3 = t.TransformPoint(center + new Vector2(-half.x, half.y));

            GL.Color(color);
            GL.Vertex(p0); GL.Vertex(p1);
            GL.Vertex(p1); GL.Vertex(p2);
            GL.Vertex(p2); GL.Vertex(p3);
            GL.Vertex(p3); GL.Vertex(p0);
        }

        private void EnsureMaterial()
        {
            if (_lineMaterial != null) return;
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return;
            _lineMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _lineMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            _lineMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            _lineMaterial.SetInt("_Cull", (int)CullMode.Off);
            _lineMaterial.SetInt("_ZWrite", 0);
        }
    }
}
