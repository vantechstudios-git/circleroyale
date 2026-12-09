using System;
using UnityEngine;

namespace CircleRoyale
{
    public class StormZoneController : MonoBehaviour
    {
        [Serializable]
        public struct ZonePhase
        {
            public float waitDuration;
            public float shrinkDuration;
            public float targetRadiusRatio; // Relative to initial map radius
            public float damagePerSecond;
        }

        public ZonePhase[] phases = new ZonePhase[]
        {
            new ZonePhase { waitDuration = 28f, shrinkDuration = 26f, targetRadiusRatio = 0.68f, damagePerSecond = 1.5f },
            new ZonePhase { waitDuration = 22f, shrinkDuration = 24f, targetRadiusRatio = 0.44f, damagePerSecond = 3.0f },
            new ZonePhase { waitDuration = 18f, shrinkDuration = 20f, targetRadiusRatio = 0.25f, damagePerSecond = 5.5f },
            new ZonePhase { waitDuration = 15f, shrinkDuration = 18f, targetRadiusRatio = 0.12f, damagePerSecond = 9.0f },
            new ZonePhase { waitDuration = 12f, shrinkDuration = 15f, targetRadiusRatio = 0.04f, damagePerSecond = 14.0f },
            new ZonePhase { waitDuration = 10f, shrinkDuration = 14f, targetRadiusRatio = 0.00f, damagePerSecond = 20.0f }
        };

        public Vector2 CurrentCenter { get; private set; }
        public float CurrentRadius { get; private set; }
        public Vector2 TargetCenter { get; private set; }
        public float TargetRadius { get; private set; }

        public int CurrentPhaseIndex { get; private set; }
        public bool IsShrinking { get; private set; }
        public float PhaseTimer { get; private set; }
        public float CurrentDamagePerSecond => phases[Mathf.Clamp(CurrentPhaseIndex, 0, phases.Length - 1)].damagePerSecond;

        private Vector2 _shrinkStartCenter;
        private float _shrinkStartRadius;
        private float _initialRadius;
        private bool _active;

        private LineRenderer _currentRing;
        private LineRenderer _nextRing;
        private MeshRenderer _stormMaskRenderer;
        private Mesh _stormMaskMesh;
        private const int RingSegments = 96;

        public void Initialize(float mapHalfSize)
        {
            _initialRadius = mapHalfSize * 1.18f;
            CurrentCenter = Vector2.zero;
            CurrentRadius = _initialRadius;
            CurrentPhaseIndex = 0;
            IsShrinking = false;
            _active = true;

            SetupVisuals();
            PlanNextPhase();
        }

        public void StopZone()
        {
            _active = false;
        }

        private void PlanNextPhase()
        {
            if (CurrentPhaseIndex >= phases.Length)
            {
                TargetCenter = CurrentCenter;
                TargetRadius = 0f;
                PhaseTimer = 0f;
                IsShrinking = false;
                return;
            }

            ZonePhase phase = phases[CurrentPhaseIndex];
            TargetRadius = _initialRadius * phase.targetRadiusRatio;
            float maxShift = Mathf.Max(0f, CurrentRadius - TargetRadius) * 0.72f;
            TargetCenter = CurrentCenter + UnityEngine.Random.insideUnitCircle * maxShift;
            PhaseTimer = phase.waitDuration;
            IsShrinking = false;
        }

        private void Update()
        {
            if (!_active || CurrentPhaseIndex >= phases.Length) return;

            ZonePhase phase = phases[CurrentPhaseIndex];
            PhaseTimer -= Time.deltaTime;

            if (!IsShrinking)
            {
                if (PhaseTimer <= 0f)
                {
                    IsShrinking = true;
                    PhaseTimer = phase.shrinkDuration;
                    _shrinkStartCenter = CurrentCenter;
                    _shrinkStartRadius = CurrentRadius;
                }
            }
            else
            {
                float progress = 1f - Mathf.Clamp01(PhaseTimer / Mathf.Max(0.01f, phase.shrinkDuration));
                CurrentCenter = Vector2.Lerp(_shrinkStartCenter, TargetCenter, progress);
                CurrentRadius = Mathf.Lerp(_shrinkStartRadius, TargetRadius, progress);

                if (PhaseTimer <= 0f)
                {
                    CurrentCenter = TargetCenter;
                    CurrentRadius = TargetRadius;
                    CurrentPhaseIndex++;
                    PlanNextPhase();
                }
            }

            UpdateVisuals();
        }

        public bool IsInsideSafeZone(Vector2 position)
        {
            return Vector2.Distance(position, CurrentCenter) <= CurrentRadius;
        }

        public bool IsInsideNextZone(Vector2 position)
        {
            return Vector2.Distance(position, TargetCenter) <= TargetRadius;
        }

        private void SetupVisuals()
        {
            if (_currentRing == null)
            {
                _currentRing = CreateRing("CurrentStormRing", new Color(0.75f, 0.28f, 0.96f, 0.95f), 0.45f, 40);
                _nextRing = CreateRing("NextZoneRing", new Color(1f, 1f, 1f, 0.65f), 0.22f, 39);

                GameObject stormMeshObj = new GameObject("StormOverlay");
                stormMeshObj.transform.SetParent(transform);
                var mf = stormMeshObj.AddComponent<MeshFilter>();
                _stormMaskMesh = new Mesh();
                mf.mesh = _stormMaskMesh;
                _stormMaskRenderer = stormMeshObj.AddComponent<MeshRenderer>();
                Shader shader = Shader.Find("Sprites/Default");
                Material mat = new Material(shader);
                mat.color = new Color(0.45f, 0.12f, 0.68f, 0.34f);
                _stormMaskRenderer.material = mat;
                _stormMaskRenderer.sortingOrder = 38;
            }
            UpdateVisuals();
        }

        private LineRenderer CreateRing(string name, Color color, float width, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = RingSegments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = color;
            lr.endColor = color;
            lr.sortingOrder = sortingOrder;
            return lr;
        }

        private void UpdateVisuals()
        {
            if (_currentRing != null)
                DrawCircle(_currentRing, CurrentCenter, CurrentRadius);
            if (_nextRing != null)
                DrawCircle(_nextRing, TargetCenter, TargetRadius);

            UpdateStormDonutMesh();
        }

        private void DrawCircle(LineRenderer lr, Vector2 center, float radius)
        {
            for (int i = 0; i < RingSegments; i++)
            {
                float a = (i / (float)RingSegments) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, 0f));
            }
        }

        private void UpdateStormDonutMesh()
        {
            if (_stormMaskMesh == null) return;
            float outerR = _initialRadius * 3.0f;
            Vector3[] verts = new Vector3[RingSegments * 2];
            int[] tris = new int[RingSegments * 6];

            for (int i = 0; i < RingSegments; i++)
            {
                float a = (i / (float)RingSegments) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                verts[i * 2] = CurrentCenter + dir * Mathf.Max(0.1f, CurrentRadius);
                verts[i * 2 + 1] = CurrentCenter + dir * outerR;

                int next = (i + 1) % RingSegments;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = i * 2 + 1;
                tris[t + 2] = next * 2 + 1;

                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2 + 1;
                tris[t + 5] = next * 2;
            }

            _stormMaskMesh.Clear();
            _stormMaskMesh.vertices = verts;
            _stormMaskMesh.triangles = tris;
            _stormMaskMesh.RecalculateBounds();
        }
    }
}
