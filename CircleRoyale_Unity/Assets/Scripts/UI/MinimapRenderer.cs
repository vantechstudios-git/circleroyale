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
        private readonly List<GameObject> _poiLabels = new List<GameObject>();
        private RawImage _targetImage;
        private Font _font;
        private Texture2D _baseMapTex;
        private Texture2D _liveTex;
        private Color32[] _basePixels;
        private Color32[] _workPixels;
        private const int Res = 180;
        private float _mapSize = 310f;
        private float _refreshTimer;
        private float[] _worldAxisCoords;

        public void Initialize(RawImage targetImage, Font font = null)
        {
            _targetImage = targetImage;
            _font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _baseMapTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            _liveTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            _liveTex.filterMode = FilterMode.Bilinear;
            _basePixels = new Color32[Res * Res];
            _workPixels = new Color32[Res * Res];
            _worldAxisCoords = new float[Res];
            _targetImage.texture = _liveTex;
        }

        public void BakeStaticMap(ProceduralMapGenerator map)
        {
            if (map == null || _basePixels == null) return;
            _pings.Clear();
            _mapSize = map.mapSize;
            float half = _mapSize * 0.5f;
            for (int i = 0; i < Res; i++)
                _worldAxisCoords[i] = Mathf.Lerp(-half, half, i / (float)(Res - 1));

            Color32 grass = new Color32(62, 108, 56, 255);
            Color32 road = new Color32(118, 104, 82, 255);
            Color32 plaza = new Color32(84, 88, 95, 255);
            Color32 house = new Color32(165, 152, 136, 255);
            Color32 tree = new Color32(34, 72, 32, 255);

            for (int i = 0; i < _basePixels.Length; i++)
                _basePixels[i] = grass;

            // POI plazas
            foreach (var r in map.PlazaRects)
            {
                int x0 = WorldToPix(r.xMin);
                int x1 = WorldToPix(r.xMax);
                int y0 = WorldToPix(r.yMin);
                int y1 = WorldToPix(r.yMax);
                for (int py = Mathf.Max(0, y0); py <= Mathf.Min(Res - 1, y1); py++)
                    for (int px = Mathf.Max(0, x0); px <= Mathf.Min(Res - 1, x1); px++)
                        _basePixels[py * Res + px] = plaza;
            }

            // Connected procedural roads
            foreach (var seg in map.RoadSegments)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(seg.a, seg.b) / 1.5f);
                for (int s = 0; s <= steps; s++)
                {
                    Vector2 p = Vector2.Lerp(seg.a, seg.b, s / Mathf.Max(1f, (float)steps));
                    int px = WorldToPix(p.x);
                    int py = WorldToPix(p.y);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (px + dx >= 0 && px + dx < Res && py + dy >= 0 && py + dy < Res)
                                _basePixels[(py + dy) * Res + (px + dx)] = road;
                }
            }

            // Houses / Tents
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
                }
            }

            _baseMapTex.SetPixels32(_basePixels);
            _baseMapTex.Apply();

            RebuildPoiLabels(map);
            RedrawLiveMinimap();
        }

        private void RebuildPoiLabels(ProceduralMapGenerator map)
        {
            for (int i = 0; i < _poiLabels.Count; i++)
                if (_poiLabels[i] != null) Destroy(_poiLabels[i]);
            _poiLabels.Clear();

            if (_targetImage == null || _font == null) return;
            RectTransform mapRt = _targetImage.rectTransform;
            Vector2 mapPixelSize = mapRt.sizeDelta;

            foreach (var poi in map.Pois)
            {
                GameObject lblObj = new GameObject($"POI_{poi.name}");
                lblObj.transform.SetParent(mapRt, false);
                var rt = lblObj.AddComponent<RectTransform>();
                float nx = Mathf.Clamp((poi.center.x + _mapSize * 0.5f) / _mapSize, 0.12f, 0.88f) - 0.5f;
                float ny = Mathf.Clamp((poi.center.y + _mapSize * 0.5f) / _mapSize, 0.10f, 0.90f) - 0.5f;
                rt.anchoredPosition = new Vector2(nx * mapPixelSize.x, ny * mapPixelSize.y);
                rt.sizeDelta = new Vector2(96, 16);

                var txt = lblObj.AddComponent<Text>();
                txt.font = _font;
                txt.text = poi.name;
                txt.fontSize = poi.type == PoiType.City ? 10 : 8;
                txt.fontStyle = poi.type == PoiType.City ? FontStyle.Bold : FontStyle.Normal;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;
                txt.color = poi.type switch
                {
                    PoiType.City => new Color(1f, 0.92f, 0.52f, 0.95f),
                    PoiType.Campsite => new Color(1f, 0.68f, 0.36f, 0.92f),
                    PoiType.ForestGrove => new Color(0.68f, 0.98f, 0.65f, 0.90f),
                    PoiType.MilitaryBase => new Color(0.62f, 0.90f, 0.45f, 0.95f),
                    PoiType.IndustrialYard => new Color(0.96f, 0.66f, 0.30f, 0.95f),
                    PoiType.AncientRuins => new Color(0.60f, 0.90f, 0.98f, 0.92f),
                    PoiType.TrainStation => new Color(0.95f, 0.55f, 0.45f, 0.95f),
                    PoiType.ResearchLab => new Color(0.45f, 0.95f, 1.0f, 0.96f),
                    _ => new Color(0.94f, 0.95f, 0.98f, 0.90f)
                };

                _poiLabels.Add(lblObj);
            }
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
            _refreshTimer = 0.11f;

            RedrawLiveMinimap();
        }

        private void RedrawLiveMinimap()
        {
            System.Array.Copy(_basePixels, _workPixels, _basePixels.Length);
            var zone = GameManager.Instance != null ? GameManager.Instance.StormZone : null;

            // Only draw storm overlay & zone rings once the initial no-zone grace period has ended
            if (zone != null && zone.IsZoneRevealed)
            {
                Vector2 curC = zone.CurrentCenter;
                float curR = zone.CurrentRadius;
                float curRSq = curR * curR;
                Vector2 nextC = zone.TargetCenter;
                float nextR = zone.TargetRadius;
                float pixelWorldWidth = _mapSize / Res;
                float curRingBand = pixelWorldWidth * 1.15f;
                float curInnerSq = Mathf.Max(0f, curR - curRingBand); curInnerSq *= curInnerSq;
                float curOuterSq = (curR + curRingBand) * (curR + curRingBand);

                float nextRingBand = pixelWorldWidth * 0.95f;
                float nextInnerSq = Mathf.Max(0f, nextR - nextRingBand); nextInnerSq *= nextInnerSq;
                float nextOuterSq = (nextR + nextRingBand) * (nextR + nextRingBand);
                bool drawNext = nextR > 0.5f;

                Color32 curRingCol = new Color32(205, 80, 255, 255);
                Color32 nextRingCol = new Color32(255, 255, 255, 255);

                for (int y = 0; y < Res; y++)
                {
                    float wy = _worldAxisCoords[y];
                    float dyCur = wy - curC.y;
                    float dyCurSq = dyCur * dyCur;
                    float dyNext = wy - nextC.y;
                    float dyNextSq = dyNext * dyNext;
                    int row = y * Res;

                    for (int x = 0; x < Res; x++)
                    {
                        float wx = _worldAxisCoords[x];
                        float dxCur = wx - curC.x;
                        float dCurSq = dxCur * dxCur + dyCurSq;

                        if (dCurSq > curRSq)
                        {
                            Color32 c = _workPixels[row + x];
                            _workPixels[row + x] = new Color32(
                                (byte)((c.r + 125) >> 1),
                                (byte)((c.g + 35) >> 1),
                                (byte)((c.b + 175) >> 1),
                                255);
                        }
                        if (dCurSq >= curInnerSq && dCurSq <= curOuterSq)
                        {
                            _workPixels[row + x] = curRingCol;
                        }

                        if (drawNext)
                        {
                            float dxNext = wx - nextC.x;
                            float dNextSq = dxNext * dxNext + dyNextSq;
                            if (dNextSq >= nextInnerSq && dNextSq <= nextOuterSq)
                            {
                                _workPixels[row + x] = nextRingCol;
                            }
                        }
                    }
                }
            }

            // Active gunfire pings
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

            // Local Player & Teammate markers
            var player = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
            if (player != null)
            {
                var all = GameManager.Instance.AllCombatants;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    if (c == null || !c.IsAlive || c == player || !player.IsSameTeam(c)) continue;
                    DrawDot(WorldToPix(c.transform.position.x), WorldToPix(c.transform.position.y), 2, new Color32(70, 215, 255, 255));
                }
            }
            if (player != null && player.IsAlive)
            {
                int px = WorldToPix(player.transform.position.x);
                int py = WorldToPix(player.transform.position.y);
                DrawDot(px, py, 3, new Color32(255, 230, 60, 255));
                Vector2 tip = (Vector2)player.transform.position + player.AimDirection.normalized * 7.5f;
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
