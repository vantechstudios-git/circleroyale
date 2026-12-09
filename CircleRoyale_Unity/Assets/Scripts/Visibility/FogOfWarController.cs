using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// 2D Raycast Line-of-Sight Fog of War.
    /// Shadows areas behind walls, obstacles, and smoke clouds, and hides out-of-LOS enemies.
    /// </summary>
    public class FogOfWarController : MonoBehaviour
    {
        public float visionRadius = 25f;
        public int rayCount = 240;
        public Color fogColor = new Color(0.04f, 0.05f, 0.08f, 0.78f);

        private Transform _viewer;
        private Mesh _fogMesh;
        private MeshRenderer _fogRenderer;

        public void Initialize(Transform viewer)
        {
            _viewer = viewer;

            GameObject meshGo = new GameObject("FogOfWarMesh");
            meshGo.transform.SetParent(transform);
            meshGo.transform.position = Vector3.zero;
            var mf = meshGo.AddComponent<MeshFilter>();
            _fogMesh = new Mesh();
            _fogMesh.MarkDynamic();
            mf.mesh = _fogMesh;

            _fogRenderer = meshGo.AddComponent<MeshRenderer>();
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = fogColor;
            _fogRenderer.material = mat;
            _fogRenderer.sortingOrder = 35;
        }

        private void LateUpdate()
        {
            if (_viewer == null || !_viewer.gameObject.activeInHierarchy) return;

            UpdateFogMesh();
            UpdateEnemyVisibility();
        }

        private void UpdateFogMesh()
        {
            Vector2 origin = _viewer.position;
            float outerRadius = visionRadius * 2.5f;

            Vector3[] verts = new Vector3[rayCount * 2];
            int[] tris = new int[rayCount * 6];

            for (int i = 0; i < rayCount; i++)
            {
                float angle = (i / (float)rayCount) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                float dist = visionRadius;
                RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, visionRadius);
                foreach (var h in hits)
                {
                    if (h.collider == null) continue;
                    if (h.collider.gameObject == _viewer.gameObject) continue;
                    if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                    {
                        dist = Mathf.Min(dist, h.distance + 0.15f);
                        break;
                    }
                }

                verts[i * 2] = origin + dir * dist;
                verts[i * 2 + 1] = origin + dir * outerRadius;

                int next = (i + 1) % rayCount;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = i * 2 + 1;
                tris[t + 2] = next * 2 + 1;

                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2 + 1;
                tris[t + 5] = next * 2;
            }

            _fogMesh.Clear();
            _fogMesh.vertices = verts;
            _fogMesh.triangles = tris;
            _fogMesh.RecalculateBounds();
        }

        private void UpdateEnemyVisibility()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            Vector2 origin = _viewer.position;

            List<CharacterEntity> all = gm.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || !c.IsAlive || c.IsHumanPlayer) continue;

                Vector2 toEnemy = (Vector2)c.transform.position - origin;
                float dist = toEnemy.magnitude;
                bool visible = dist <= visionRadius;

                if (visible && dist > 0.3f)
                {
                    RaycastHit2D[] hits = Physics2D.RaycastAll(origin, toEnemy / dist, dist);
                    foreach (var h in hits)
                    {
                        if (h.collider == null) continue;
                        if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                        {
                            visible = false;
                            break;
                        }
                    }
                }

                c.SetVisibleInFog(visible);
            }
        }
    }
}
