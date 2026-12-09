using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CircleRoyale
{
    public class MinimapRenderer : MonoBehaviour
    {
        private struct GunfirePing
        {
            public Vector2 worldPos;
            public float expireTime;
        }

        private readonly List<GunfirePing> _pings = new List<GunfirePing>();
        private RawImage _targetImage;
        private Texture2D _baseMapTex;
        private Texture2D _liveTex;
        private Color32[] _basePixels;
        private Color32[] _workPixels;
        private const int Res = 160;
        private float _mapSize = 220f;
        private float _refreshTimer;

        public void Initialize(RawImage targetImage)
        {
            _targetImage = targetImage;
            _baseMapTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            _liveTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            _liveTex.filterMode = FilterMode.Bilinear;
            _basePixels = new Color32[Res * Res];
            _workPixels = new Color32[Res * Res];
            _targetImage.texture = _liveTex;
        }

        public void BakeStaticMap(ProceduralMapGenerator map)
        {
            if (map == null || _basePixels == null) return;
            _mapSize = map.mapSize;
            float half = _mapSize * 0.5f;

            Color32 grass = new Color32(62, 108, 56, 255);
            Color32 road = new Color32(115, 102, 82, 255);
            Color32 house = new Color32(150, 140, 128, 255);
            Color32 tree = new Color32(36, 74, 34, 255);

            for (int y = 0; y < Res; y++)
            {
                float wy = Mathf.Lerp(-half, half, y / (float)(Res - 1));
                for (int x = 0; x < Res; x++)
                {
                    float wx = Mathf.Lerp(-half, half, x / (float)(Res - 1));
                    bool onRoad = Mathf.Abs(wx) < 3.5f || Mathf.Abs(wy) < 3.5f ||
                                  (Mathf.Abs(wy) < half * 0.75f && (Mathf.Abs(wx + 48f) < 2.5f || Mathf.Abs(wx - 52f) < 2.5f));
                    _basePixels[y * Res + x] = onRoad ? road : grass;
                }
            }

            // Houses
            foreach (var r in map.HouseBounds)
            {
                int x0 = WorldToPix(r.xMin);
                int x1 = WorldToPix(r.xMax);
                int y0 = WorldToPix(r.yMin);
                int y1 = WorldToPix(r.yMax);
                for (int py = Mathf.Max(0, y0); py <= Mathf.Min(Res - 1, y1); py++)
                    for (int px = Mathf.Max(0, x0); px <= Mathf.Min(Res - 1, x1); px++)
                        _basePixels[py * Res + px] = house;
            }

            // Trees
            foreach (var t in map.TreePositions)
            {
                int px = WorldToPix(t.x);
                int py = WorldToPix(t.y);
                if (px >= 1 && px < Res - 1 && py >= 1 && py < Res - 1)
                {
                    _basePixels[py * Res + px] = tree;
                    _basePixels[py * Res + px + 1] = tree;
                    _basePixels[(py + 1) * Res + px] = tree;
                }
            }

            _baseMapTex.SetPixels32(_basePixels);
            _baseMapTex.Apply();
        }

        public void AddGunfirePing(Vector2 worldPos, float duration = 1.4f)
        {
            _pings.Add(new GunfirePing { worldPos = worldPos, expireTime = Time.time + duration });
            if (_pings.Count > 24) _pings.RemoveAt(0);
        }

        private void Update()
        {
            if (_targetImage == null || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.08f;

            RedrawLiveMinimap();
        }

        private void RedrawLiveMinimap()
        {
            System.Array.Copy(_basePixels, _workPixels, _basePixels.Length);
            float half = _mapSize * 0.5f;
            var zone = GameManager.Instance.StormZone;

            if (zone != null)
            {
                Vector2 curC = zone.CurrentCenter;
                float curR = zone.CurrentRadius;
                Vector2 nextC = zone.TargetCenter;
                float nextR = zone.TargetRadius;
                float pixelWorldWidth = _mapSize / Res;

                for (int y = 0; y < Res; y++)
                {
                    float wy = Mathf.Lerp(-half, half, y / (float)(Res - 1));
                    for (int x = 0; x < Res; x++)
                    {
                        float wx = Mathf.Lerp(-half, half, x / (float)(Res - 1));
                        Vector2 wp = new Vector2(wx, wy);

                        float dCur = Vector2.Distance(wp, curC);
                        if (dCur > curR)
                        {
                            // Tint storm purple
                            Color32 c = _workPixels[y * Res + x];
                            _workPixels[y * Res + x] = new Color32(
                                (byte)((c.r + 125) / 2),
                                (byte)((c.g + 35) / 2),
                                (byte)((c.b + 175) / 2),
                                255);
                        }
                        if (Mathf.Abs(dCur - curR) < pixelWorldWidth * 1.1f)
                        {
                            _workPixels[y * Res + x] = new Color32(205, 80, 255, 255);
                        }

                        float dNext = Vector2.Distance(wp, nextC);
                        if (nextR > 0.5f && Mathf.Abs(dNext - nextR) < pixelWorldWidth * 0.9f)
                        {
                            _workPixels[y * Res + x] = new Color32(255, 255, 255, 255);
                        }
                    }
                }
            }

            // Draw active gunfire pings
            for (int i = _pings.Count - 1; i >= 0; i--)
            {
                if (Time.time >= _pings[i].expireTime)
                {
                    _pings.RemoveAt(i);
                    continue;
                }
                int gx = WorldToPix(_pings[i].worldPos.x);
                int gy = WorldToPix(_pings[i].worldPos.y);
                DrawDot(gx, gy, 2, new Color32(255, 78, 52, 255));
            }

            // Draw Local Player marker
            var player = GameManager.Instance.LocalPlayer;
            if (player != null && player.IsAlive)
            {
                int px = WorldToPix(player.transform.position.x);
                int py = WorldToPix(player.transform.position.y);
                DrawDot(px, py, 3, new Color32(255, 230, 60, 255));
                Vector2 tip = (Vector2)player.transform.position + player.AimDirection.normalized * 5.5f;
                DrawDot(WorldToPix(tip.x), WorldToPix(tip.y), 1, new Color32(255, 255, 255, 255));
            }

            _liveTex.SetPixels32(_workPixels);
            _liveTex.Apply();
        }

        private void DrawDot(int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int x = cx + dx;
                    int y = cy + dy;
                    if (x >= 0 && x < Res && y >= 0 && y < Res)
                        _workPixels[y * Res + x] = col;
                }
            }
        }

        private int WorldToPix(float worldCoord)
        {
            float t = (worldCoord + _mapSize * 0.5f) / _mapSize;
            return Mathf.Clamp(Mathf.RoundToInt(t * (Res - 1)), 0, Res - 1);
        }
    }
}
