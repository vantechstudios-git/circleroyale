using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public enum PoiType
    {
        City,
        Village,
        Campsite,
        ForestGrove,
        MilitaryBase,
        IndustrialYard,
        AncientRuins,
        TrainStation,
        ResearchLab
    }

    public class PoiZone
    {
        public string name;
        public PoiType type;
        public Vector2 center;
        public float radius;
    }

    public struct RoadSegment
    {
        public Vector2 a;
        public Vector2 b;
        public float width;
    }

    public class ProceduralMapGenerator : MonoBehaviour
    {
        [Header("Map Dimensions")]
        public float mapSize = 310f;
        public int rockCount = 85;
        public int treeCount = 230;
        public int extraWildChests = 18;
        public int looseLootCount = 95;

        public float HalfSize => mapSize * 0.5f;

        public List<PoiZone> Pois { get; } = new List<PoiZone>();
        public List<Rect> PlazaRects { get; } = new List<Rect>();
        public List<Rect> HouseBounds { get; } = new List<Rect>();
        public List<RoadSegment> RoadSegments { get; } = new List<RoadSegment>();
        public List<Vector2> TreePositions { get; } = new List<Vector2>();
        public List<Vector2> Waypoints { get; } = new List<Vector2>();

        private struct TreeCanopyEntry
        {
            public Vector2 pos;
            public SpriteRenderer sr;
            public float alpha;
        }

        private Transform _mapRoot;
        private readonly List<TreeCanopyEntry> _treeCanopies = new List<TreeCanopyEntry>();

        public void ClearMap()
        {
            if (_mapRoot != null) Destroy(_mapRoot.gameObject);
            Pois.Clear();
            PlazaRects.Clear();
            HouseBounds.Clear();
            RoadSegments.Clear();
            TreePositions.Clear();
            Waypoints.Clear();
            _treeCanopies.Clear();
        }

        public void GenerateMap()
        {
            ClearMap();
            _mapRoot = new GameObject("GeneratedMap").transform;
            _mapRoot.SetParent(transform);

            CreateGroundAndBorders();
            GeneratePois();
            ConnectPoisWithRoads();
            BuildAllPois();
            CreateWildernessHouses();
            CreateIntermediateLandmarks();
            CreateRocks();
            CreateTrees();
            CreateExtraChestsAndLooseLoot();
            BuildNavigationWaypoints();
        }

        private void Update()
        {
            if (_treeCanopies.Count == 0) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.LocalPlayer == null) return;

            Vector2 playerPos = gm.LocalPlayer.transform.position;
            const float fadeDistSq = 2.6f * 2.6f;
            float step = Time.deltaTime * 5f;

            for (int i = 0; i < _treeCanopies.Count; i++)
            {
                var entry = _treeCanopies[i];
                if (entry.sr == null) continue;

                float dSq = (playerPos - entry.pos).sqrMagnitude;
                float targetAlpha = dSq < fadeDistSq ? 0.32f : 1.0f;
                if (Mathf.Abs(entry.alpha - targetAlpha) > 0.005f)
                {
                    entry.alpha = Mathf.MoveTowards(entry.alpha, targetAlpha, step);
                    Color c = entry.sr.color;
                    c.a = entry.alpha;
                    entry.sr.color = c;
                    _treeCanopies[i] = entry;
                }
            }
        }

        private void CreateGroundAndBorders()
        {
            GameObject ground = new GameObject("Ground");
            ground.transform.SetParent(_mapRoot);
            var sr = ground.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = new Color(0.27f, 0.48f, 0.24f);
            sr.sortingOrder = -50;
            ground.transform.localScale = new Vector3(mapSize + 50f, mapSize + 50f, 1f);

            // Subtle biome patches
            for (int i = 0; i < 60; i++)
            {
                GameObject patch = new GameObject("BiomePatch");
                patch.transform.SetParent(_mapRoot);
                float x = Random.Range(-HalfSize + 12f, HalfSize - 12f);
                float y = Random.Range(-HalfSize + 12f, HalfSize - 12f);
                float w = Random.Range(18f, 44f);
                float h = Random.Range(18f, 44f);
                patch.transform.position = new Vector3(x, y, 0f);
                patch.transform.localScale = new Vector3(w, h, 1f);
                patch.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 180f));
                var psr = patch.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                psr.color = i % 2 == 0 ? new Color(0.22f, 0.41f, 0.20f, 0.42f) : new Color(0.34f, 0.53f, 0.25f, 0.34f);
                psr.sortingOrder = -49;
            }

            // World Border Walls
            float wallThickness = 4f;
            float offset = HalfSize + wallThickness * 0.5f;
            CreateStaticBox("BorderTop", new Vector2(0, offset), new Vector2(mapSize + wallThickness * 2f, wallThickness), new Color(0.15f, 0.17f, 0.20f), -10, true);
            CreateStaticBox("BorderBottom", new Vector2(0, -offset), new Vector2(mapSize + wallThickness * 2f, wallThickness), new Color(0.15f, 0.17f, 0.20f), -10, true);
            CreateStaticBox("BorderLeft", new Vector2(-offset, 0), new Vector2(wallThickness, mapSize), new Color(0.15f, 0.17f, 0.20f), -10, true);
            CreateStaticBox("BorderRight", new Vector2(offset, 0), new Vector2(wallThickness, mapSize), new Color(0.15f, 0.17f, 0.20f), -10, true);
        }

        private void GeneratePois()
        {
            string[] cityNames = { "Neo Kreisstadt", "Stahlburg", "Zentral-Plaza", "Metropolia" };
            string[] villageNames = { "Mühlenbach", "Eichenbrück", "Sonnental", "Kiesberg", "Altdorf", "Bachheim" };
            string[] campNames = { "Silbersee-Camp", "Lagerfeuer-Bucht", "Waldrast" };
            string[] groveNames = { "Flüsterwald", "Mooslichtung", "Jäger-Dickicht", "Hirschgrund" };
            string[] militaryNames = { "Eisenwall-Basis", "Sektor-7 Bunker", "Taktik-Depot" };
            string[] industrialNames = { "Rostwerk", "Kraftwerk Süd", "Stahlhof" };
            string[] ruinsNames = { "Sonnen-Ruine", "Stein-Zitadelle", "Altes Heiligtum" };
            string[] trainNames = { "Güterbahnhof", "Nord-Bahnhof", "Gleiswerk" };
            string[] labNames = { "Bio-Labor", "Alpha-Forschung", "Cryo-Sektor" };

            int cityCount = Random.Range(2, 4);       // 2-3 Städte
            int militaryCount = Random.Range(1, 3);   // 1-2 Militärbasen
            int industrialCount = Random.Range(1, 3); // 1-2 Industriegelände
            int trainCount = Random.Range(1, 3);      // 1-2 Bahnhöfe
            int labCount = Random.Range(1, 3);        // 1-2 Forschungslabore
            int villageCount = Random.Range(3, 5);    // 3-4 Dörfer
            int campCount = Random.Range(1, 3);       // 1-2 Campingplätze
            int groveCount = Random.Range(2, 4);      // 2-3 Waldplätze
            int ruinsCount = Random.Range(1, 3);      // 1-2 Antike Ruinen

            PlacePoiGroup(cityCount, PoiType.City, 34f, cityNames, 34f, 32f);
            PlacePoiGroup(militaryCount, PoiType.MilitaryBase, 25f, militaryNames, 28f, 24f);
            PlacePoiGroup(industrialCount, PoiType.IndustrialYard, 26f, industrialNames, 28f, 24f);
            PlacePoiGroup(trainCount, PoiType.TrainStation, 25f, trainNames, 28f, 24f);
            PlacePoiGroup(labCount, PoiType.ResearchLab, 24f, labNames, 26f, 24f);
            PlacePoiGroup(villageCount, PoiType.Village, 23f, villageNames, 26f, 22f);
            PlacePoiGroup(campCount, PoiType.Campsite, 19f, campNames, 24f, 20f);
            PlacePoiGroup(groveCount, PoiType.ForestGrove, 22f, groveNames, 24f, 20f);
            PlacePoiGroup(ruinsCount, PoiType.AncientRuins, 20f, ruinsNames, 24f, 20f);
        }

        private void PlacePoiGroup(int count, PoiType type, float radius, string[] namePool, float edgeMargin, float extraSpacing)
        {
            int idxOffset = Random.Range(0, namePool.Length);
            for (int n = 0; n < count; n++)
            {
                bool placed = false;
                for (int tries = 0; tries < 80; tries++)
                {
                    Vector2 candidate = new Vector2(
                        Random.Range(-HalfSize + edgeMargin, HalfSize - edgeMargin),
                        Random.Range(-HalfSize + edgeMargin, HalfSize - edgeMargin)
                    );

                    bool overlap = false;
                    foreach (var p in Pois)
                    {
                        float minDist = p.radius + radius + extraSpacing;
                        if (Vector2.Distance(p.center, candidate) < minDist)
                        {
                            overlap = true;
                            break;
                        }
                    }
                    if (!overlap)
                    {
                        Pois.Add(new PoiZone
                        {
                            name = namePool[(idxOffset + n) % namePool.Length],
                            type = type,
                            center = candidate,
                            radius = radius
                        });
                        placed = true;
                        break;
                    }
                }
                if (!placed && Pois.Count == 0)
                {
                    Pois.Add(new PoiZone { name = namePool[0], type = type, center = Vector2.zero, radius = radius });
                }
            }
        }

        private void ConnectPoisWithRoads()
        {
            List<PoiZone> settlements = new List<PoiZone>();
            foreach (var p in Pois)
            {
                if (p.type == PoiType.City || p.type == PoiType.Village || p.type == PoiType.Campsite ||
                    p.type == PoiType.MilitaryBase || p.type == PoiType.IndustrialYard ||
                    p.type == PoiType.TrainStation || p.type == PoiType.ResearchLab)
                    settlements.Add(p);
            }
            if (settlements.Count < 2) return;

            // Connect each settlement to its closest 1-2 neighbors (clean road network without clutter)
            for (int i = 0; i < settlements.Count; i++)
            {
                int nextIdx = (i + 1) % settlements.Count;
                AddRoadSegment(settlements[i].center, settlements[nextIdx].center, 5.2f);

                // Also connect Cities to an extra nearby settlement
                if (settlements[i].type == PoiType.City && settlements.Count > 2)
                {
                    int otherIdx = (i + 2) % settlements.Count;
                    AddRoadSegment(settlements[i].center, settlements[otherIdx].center, 4.4f);
                }
            }
        }

        private void AddRoadSegment(Vector2 a, Vector2 b, float width)
        {
            RoadSegments.Add(new RoadSegment { a = a, b = b, width = width });

            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 1f) return;

            GameObject roadShoulder = new GameObject("RoadShoulder");
            roadShoulder.transform.SetParent(_mapRoot);
            roadShoulder.transform.position = (a + b) * 0.5f;
            roadShoulder.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            roadShoulder.transform.localScale = new Vector3(len, width + 1.15f, 1f);
            var ssr = roadShoulder.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralAssetFactory.SquareSprite;
            ssr.color = new Color(0.28f, 0.25f, 0.19f, 0.72f);
            ssr.sortingOrder = -47;

            GameObject road = new GameObject("Road");
            road.transform.SetParent(_mapRoot);
            road.transform.position = (a + b) * 0.5f;
            road.transform.rotation = roadShoulder.transform.rotation;
            road.transform.localScale = new Vector3(len, width, 1f);
            var sr = road.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = new Color(0.45f, 0.40f, 0.32f, 0.88f);
            sr.sortingOrder = -46;
        }

        private void BuildAllPois()
        {
            foreach (var poi in Pois)
            {
                switch (poi.type)
                {
                    case PoiType.City:
                        BuildCityPoi(poi);
                        break;
                    case PoiType.Village:
                        BuildVillagePoi(poi);
                        break;
                    case PoiType.Campsite:
                        BuildCampsitePoi(poi);
                        break;
                    case PoiType.ForestGrove:
                        BuildForestGrovePoi(poi);
                        break;
                    case PoiType.MilitaryBase:
                        BuildMilitaryBasePoi(poi);
                        break;
                    case PoiType.IndustrialYard:
                        BuildIndustrialYardPoi(poi);
                        break;
                    case PoiType.AncientRuins:
                        BuildAncientRuinsPoi(poi);
                        break;
                    case PoiType.TrainStation:
                        BuildTrainStationPoi(poi);
                        break;
                    case PoiType.ResearchLab:
                        BuildResearchLabPoi(poi);
                        break;
                }
                Waypoints.Add(poi.center);
            }
        }

        private void BuildCityPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float plazaSize = 56f;
            PlazaRects.Add(new Rect(c.x - plazaSize * 0.5f, c.y - plazaSize * 0.5f, plazaSize, plazaSize));

            int layout = Random.Range(0, 3);
            CreateStaticBox($"CityGround_{poi.name}", c, new Vector2(plazaSize, plazaSize), new Color(0.28f, 0.30f, 0.33f), -44, false);

            Vector2[] offsets;
            if (layout == 0)
            {
                // Archetype 0: Kreuz-Metropole
                CreateStaticBox("StreetH", c, new Vector2(plazaSize + 4f, 6.2f), new Color(0.22f, 0.23f, 0.26f), -43, false);
                CreateStaticBox("StreetV", c, new Vector2(6.2f, plazaSize + 4f), new Color(0.22f, 0.23f, 0.26f), -43, false);
                offsets = new[]
                {
                    new Vector2(-17f, 16f), new Vector2(17f, 16f),
                    new Vector2(-17f, -16f), new Vector2(17f, -16f),
                    new Vector2(-18f, 31f), new Vector2(18f, -31f)
                };
            }
            else if (layout == 1)
            {
                // Archetype 1: Ring-Boulevard mit zentralem Rondell
                CreateStaticBox("BoulevardRing", c, new Vector2(36f, 36f), new Color(0.23f, 0.24f, 0.27f), -43, false);
                CreateStaticBox("CentralPark", c, new Vector2(16f, 16f), new Color(0.22f, 0.38f, 0.22f), -42, false);
                offsets = new[]
                {
                    new Vector2(-21f, 0f), new Vector2(21f, 0f),
                    new Vector2(0f, 21f), new Vector2(0f, -21f),
                    new Vector2(-19f, 19f), new Vector2(19f, -19f)
                };
            }
            else
            {
                // Archetype 2: Zwillings-Avenue (2 parallele Hauptstraßen)
                CreateStaticBox("AveTop", c + new Vector2(0f, 10f), new Vector2(plazaSize + 4f, 5.5f), new Color(0.22f, 0.23f, 0.26f), -43, false);
                CreateStaticBox("AveBot", c + new Vector2(0f, -10f), new Vector2(plazaSize + 4f, 5.5f), new Color(0.22f, 0.23f, 0.26f), -43, false);
                offsets = new[]
                {
                    new Vector2(-16f, 22f), new Vector2(12f, 22f),
                    new Vector2(-12f, 0f), new Vector2(12f, 0f),
                    new Vector2(-14f, -22f), new Vector2(16f, -22f)
                };
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                float w = Random.Range(12.5f, 16.5f);
                float h = Random.Range(10.5f, 14.5f);
                Vector2 hc = c + offsets[i];
                Rect r = new Rect(hc.x - w * 0.5f, hc.y - h * 0.5f, w, h);
                if (!OverlapsAnyHouse(r, 2.5f))
                {
                    HouseBounds.Add(r);
                    BuildHouse(r, HouseBounds.Count, highTierLoot: true);
                }
            }

            // Central City Plaza Kisten & Barriers
            SpawnChest(c + new Vector2(3.5f, 3.5f));
            SpawnChest(c + new Vector2(-4.2f, -3.5f));
            SpawnFurniture(_mapRoot, c + new Vector2(0f, 5.5f), new Vector2(3.2f, 0.9f), new Color(0.46f, 0.48f, 0.52f), 140f);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, -5.5f), new Vector2(3.2f, 0.9f), new Color(0.46f, 0.48f, 0.52f), 140f);

            for (int i = 0; i < 5; i++)
                SpawnRandomLooseLoot(c + Random.insideUnitCircle * 18f, true);
        }

        private void BuildVillagePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 34f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            int layout = Random.Range(0, 3);
            CreateStaticBox($"VillageGround_{poi.name}", c, new Vector2(size, size), new Color(0.48f, 0.43f, 0.35f, 0.85f), -44, false);

            Vector2[] slots;
            if (layout == 0)
            {
                // Archetype 0: Klassischer Dorfplatz
                slots = new[]
                {
                    new Vector2(-11f, 10f), new Vector2(11f, 10f),
                    new Vector2(-11f, -10f), new Vector2(11f, -10f)
                };
            }
            else if (layout == 1)
            {
                // Archetype 1: Straßendorf
                CreateStaticBox("VillageMainSt", c, new Vector2(size + 6f, 4.6f), new Color(0.42f, 0.37f, 0.29f), -43, false);
                slots = new[]
                {
                    new Vector2(-11f, 9.5f), new Vector2(4f, 9.5f),
                    new Vector2(-4f, -9.5f), new Vector2(11f, -9.5f)
                };
            }
            else
            {
                // Archetype 2: Runddorf (kreisförmig um den Dorfanger)
                CreateStaticBox("VillageGreen", c, new Vector2(12f, 12f), new Color(0.28f, 0.46f, 0.24f), -43, false);
                slots = new[]
                {
                    new Vector2(0f, 13.5f), new Vector2(13.5f, 0f),
                    new Vector2(0f, -13.5f), new Vector2(-13.5f, 0f)
                };
            }

            int count = Random.Range(3, 5);
            for (int i = 0; i < count; i++)
            {
                float w = Random.Range(10.0f, 13.0f);
                float h = Random.Range(9.0f, 12.0f);
                Vector2 hc = c + slots[i] + Random.insideUnitCircle * 1.1f;
                Rect r = new Rect(hc.x - w * 0.5f, hc.y - h * 0.5f, w, h);
                if (!OverlapsAnyHouse(r, 2.2f))
                {
                    HouseBounds.Add(r);
                    BuildHouse(r, HouseBounds.Count, highTierLoot: false);
                }
            }

            // Village Well / Monument + Plaza Chest
            GameObject well = new GameObject("VillageWell");
            well.transform.SetParent(_mapRoot);
            well.transform.position = c;
            well.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            well.tag = "Wall";
            var wsr = well.AddComponent<SpriteRenderer>();
            wsr.sprite = ProceduralAssetFactory.RockSprite;
            wsr.color = new Color(0.55f, 0.57f, 0.60f);
            wsr.sortingOrder = 2;
            well.AddComponent<CircleCollider2D>().radius = 0.9f;

            SpawnChest(c + new Vector2(2.2f, 0f));
            SpawnRandomLooseHeal(c + new Vector2(-2.4f, 1.5f));
            SpawnRandomLooseAmmo(c + new Vector2(0f, -2.5f));
        }

        private void BuildCampsitePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 26f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Warm sandy/dirt campsite clearing
            CreateStaticBox($"CampGround_{poi.name}", c, new Vector2(size, size), new Color(0.52f, 0.44f, 0.30f, 0.90f), -44, false);

            // Central Campfire + Glow
            GameObject fire = new GameObject("Campfire");
            fire.transform.SetParent(_mapRoot);
            fire.transform.position = c;
            fire.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var fsr = fire.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralAssetFactory.CampfireSprite;
            fsr.sortingOrder = 1;

            GameObject fglow = new GameObject("FireGlow");
            fglow.transform.SetParent(fire.transform);
            fglow.transform.localPosition = Vector3.zero;
            fglow.transform.localScale = new Vector3(3.4f, 3.4f, 1f);
            var gsr = fglow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            gsr.color = new Color(1f, 0.55f, 0.15f, 0.32f);
            gsr.sortingOrder = -2;

            // 4 Colorful Tents arranged around campfire
            Color[] tentColors =
            {
                new Color(0.76f, 0.28f, 0.22f),
                new Color(0.24f, 0.52f, 0.78f),
                new Color(0.84f, 0.62f, 0.20f),
                new Color(0.28f, 0.58f, 0.34f)
            };
            Vector2[] tentDirs = { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };

            for (int i = 0; i < 4; i++)
            {
                Vector2 tCenter = c + tentDirs[i].normalized * 7.8f;
                Rect tentRect = new Rect(tCenter.x - 2.3f, tCenter.y - 2.0f, 4.6f, 4.0f);
                HouseBounds.Add(tentRect);

                // Tent floor tarp
                CreateStaticBox("TentFloor", tCenter, new Vector2(4.4f, 3.8f), Color.Lerp(tentColors[i], Color.black, 0.35f), -40, false);
                // 3 destructible tent sides (open side faces campfire!)
                SpawnFurniture(_mapRoot, tCenter + new Vector2(0, tentDirs[i].y > 0 ? 1.9f : -1.9f), new Vector2(4.4f, 0.38f), tentColors[i], 65f);
                SpawnFurniture(_mapRoot, tCenter + new Vector2(tentDirs[i].x > 0 ? 2.1f : -2.1f, 0), new Vector2(0.38f, 3.8f), tentColors[i], 65f);

                if (i % 2 == 0)
                    SpawnChest(tCenter);
                else
                {
                    SpawnRandomLooseLoot(tCenter, true);
                    SpawnRandomLooseHeal(tCenter + new Vector2(0.7f, -0.5f));
                }
            }

            // Picnic benches & extra ammo/crates around fire
            SpawnChest(c + new Vector2(0, 3.0f));
            SpawnFurniture(_mapRoot, c + new Vector2(-3.2f, 0f), new Vector2(0.9f, 2.2f), new Color(0.46f, 0.29f, 0.14f), 70f);
            SpawnRandomLooseAmmo(c + new Vector2(2.6f, -1.8f));

            // Ring of pine trees around campsite
            for (int i = 0; i < 12; i++)
            {
                float ang = i * (Mathf.PI * 2f / 12f) + Random.Range(-0.15f, 0.15f);
                Vector2 tPos = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(14.5f, 18.5f);
                SpawnTree(tPos, variant: 1); // Pine trees!
            }
        }

        private void BuildForestGrovePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 24f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Mossy forest glade patch
            CreateStaticBox($"GroveMoss_{poi.name}", c, new Vector2(size, size), new Color(0.20f, 0.40f, 0.19f, 0.85f), -44, false);

            // Central Hunter Cabin / Ruin
            float w = 10.5f, h = 9.5f;
            Rect cabin = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            if (!OverlapsAnyHouse(cabin, 2f))
            {
                HouseBounds.Add(cabin);
                BuildHouse(cabin, HouseBounds.Count, highTierLoot: true);
            }

            // Extra outdoor chest & loose loot among rocks
            SpawnChest(c + new Vector2(7.2f, -4.5f));
            SpawnRandomLooseHeal(c + new Vector2(-7.0f, 4.5f));

            // Dense varied forest ring around glade
            for (int i = 0; i < 16; i++)
            {
                float ang = i * (Mathf.PI * 2f / 16f) + Random.Range(-0.12f, 0.12f);
                Vector2 tPos = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(11.5f, 19.5f);
                if (!IsInsideAnyHouse(tPos, 2.0f))
                    SpawnTree(tPos, variant: Random.Range(0, 4));
            }
        }

        private void CreateWildernessHouses()
        {
            // Scatter 6-8 lone cabins/outposts outside POIs for extra map richness
            int target = HouseBounds.Count + 7;
            int tries = 0;
            while (HouseBounds.Count < target && tries < 140)
            {
                tries++;
                float w = Random.Range(10.5f, 14f);
                float h = Random.Range(9.5f, 13f);
                float x = Random.Range(-HalfSize + w, HalfSize - w);
                float y = Random.Range(-HalfSize + h, HalfSize - h);
                Rect candidate = new Rect(x - w * 0.5f, y - h * 0.5f, w, h);
                if (OverlapsAnyHouse(candidate, 6f) || IsNearAnyRoad(candidate.center, 6f)) continue;

                HouseBounds.Add(candidate);
                BuildHouse(candidate, HouseBounds.Count, highTierLoot: false);
            }
        }

        private void BuildMilitaryBasePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 40f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Olive-grey military concrete pad
            CreateStaticBox($"MilitaryGround_{poi.name}", c, new Vector2(size, size), new Color(0.29f, 0.32f, 0.27f), -44, false);

            // Perimeter walls with wide gates on all 4 sides
            float half = size * 0.5f;
            Color fenceCol = new Color(0.24f, 0.27f, 0.22f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, half), size, 0.6f, true, 7.5f, fenceCol);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, -half), size, 0.6f, true, 7.5f, fenceCol);
            CreateWallWithDoor(_mapRoot, c + new Vector2(-half, 0f), size, 0.6f, false, 7.5f, fenceCol);
            CreateWallWithDoor(_mapRoot, c + new Vector2(half, 0f), size, 0.6f, false, 7.5f, fenceCol);

            // 2 Military Barracks / Bunkers (high-tier loot)
            Vector2[] bunkerOffsets = { new Vector2(-10.5f, 9.5f), new Vector2(10.5f, -9.5f) };
            for (int i = 0; i < bunkerOffsets.Length; i++)
            {
                Vector2 hc = c + bunkerOffsets[i];
                Rect r = new Rect(hc.x - 6.5f, hc.y - 5.5f, 13f, 11f);
                if (!OverlapsAnyHouse(r, 2f))
                {
                    HouseBounds.Add(r);
                    BuildHouse(r, HouseBounds.Count, highTierLoot: true);
                }
            }

            // Central Helipad / Tactical Zone + Sandbag Cover + High-Tier Chests
            CreateStaticBox("Helipad", c, new Vector2(10f, 10f), new Color(0.22f, 0.24f, 0.25f), -42, false);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, 6.2f), new Vector2(4.2f, 0.85f), new Color(0.55f, 0.50f, 0.36f), 160f);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, -6.2f), new Vector2(4.2f, 0.85f), new Color(0.55f, 0.50f, 0.36f), 160f);
            SpawnFurniture(_mapRoot, c + new Vector2(-9f, -9f), new Vector2(2.4f, 2.4f), new Color(0.32f, 0.40f, 0.26f), 140f);
            SpawnChest(c + new Vector2(2.2f, 2.2f));
            SpawnChest(c + new Vector2(-2.5f, -2.2f));
            SpawnRandomLooseAmmo(c + new Vector2(4.5f, -3.5f));
            SpawnRandomLooseLoot(c + new Vector2(-4.5f, 3.5f), true);
        }

        private void BuildIndustrialYardPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 42f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            CreateStaticBox($"IndustrialGround_{poi.name}", c, new Vector2(size, size), new Color(0.25f, 0.25f, 0.27f), -44, false);

            // 2 Factory Warehouses
            Vector2[] hallOffsets = { new Vector2(-11f, -10f), new Vector2(11f, 10f) };
            for (int i = 0; i < hallOffsets.Length; i++)
            {
                Vector2 hc = c + hallOffsets[i];
                Rect r = new Rect(hc.x - 7f, hc.y - 5.5f, 14f, 11f);
                if (!OverlapsAnyHouse(r, 2f))
                {
                    HouseBounds.Add(r);
                    BuildHouse(r, HouseBounds.Count, highTierLoot: true);
                }
            }

            // Shipping Containers (destructible steel cover)
            Color[] containerCols =
            {
                new Color(0.72f, 0.28f, 0.22f),
                new Color(0.22f, 0.48f, 0.68f),
                new Color(0.78f, 0.56f, 0.18f),
                new Color(0.26f, 0.54f, 0.38f)
            };
            SpawnFurniture(_mapRoot, c + new Vector2(-10f, 9f), new Vector2(5.2f, 2.2f), containerCols[0], 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(-10f, 12.2f), new Vector2(5.2f, 2.2f), containerCols[1], 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(10f, -9f), new Vector2(2.2f, 5.2f), containerCols[2], 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(13.2f, -9f), new Vector2(2.2f, 5.2f), containerCols[3], 190f);

            SpawnChest(c);
            SpawnChest(c + new Vector2(-6.5f, 10.6f));
            for (int i = 0; i < 3; i++)
                SpawnRandomLooseLoot(c + Random.insideUnitCircle * 12f, true);
        }

        private void BuildAncientRuinsPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 30f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            CreateStaticBox($"RuinsGround_{poi.name}", c, new Vector2(size, size), new Color(0.36f, 0.40f, 0.35f, 0.90f), -44, false);
            CreateStaticBox("RuinsAltar", c, new Vector2(7.5f, 7.5f), new Color(0.48f, 0.50f, 0.47f), -42, false);

            // Broken stone ruin walls & pillars for tactical peek fights
            Color stoneCol = new Color(0.45f, 0.47f, 0.44f);
            CreateWallSegment(_mapRoot, c + new Vector2(-8f, 8f), new Vector2(6.5f, 0.7f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(-11f, 5f), new Vector2(0.7f, 5.5f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(8f, -8f), new Vector2(6.5f, 0.7f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(11f, -5f), new Vector2(0.7f, 5.5f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(8f, 8f), new Vector2(1.8f, 1.8f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(-8f, -8f), new Vector2(1.8f, 1.8f), stoneCol);

            SpawnChest(c + new Vector2(1.8f, 0f));
            SpawnChest(c + new Vector2(-1.8f, 0f));
            SpawnRandomLooseHeal(c + new Vector2(0f, 3.2f));
            SpawnRandomLooseLoot(c + new Vector2(0f, -3.2f), true);
        }

        private void BuildTrainStationPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 40f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            CreateStaticBox($"TrainGround_{poi.name}", c, new Vector2(size, size), new Color(0.30f, 0.28f, 0.26f), -44, false);
            // Gravel track bed & twin steel rails
            CreateStaticBox("TrackBed", c, new Vector2(size + 14f, 7.5f), new Color(0.22f, 0.20f, 0.19f), -43, false);
            CreateStaticBox("RailTop", c + new Vector2(0f, 1.6f), new Vector2(size + 14f, 0.35f), new Color(0.58f, 0.60f, 0.64f), -42, false);
            CreateStaticBox("RailBot", c + new Vector2(0f, -1.6f), new Vector2(size + 14f, 0.35f), new Color(0.58f, 0.60f, 0.64f), -42, false);

            // Station ticket hall on north side
            Rect station = new Rect(c.x - 8f, c.y + 7.5f, 16f, 10.5f);
            if (!OverlapsAnyHouse(station, 2f))
            {
                HouseBounds.Add(station);
                BuildHouse(station, HouseBounds.Count, highTierLoot: true);
            }

            // Freight train cars (destructible steel cover)
            SpawnFurniture(_mapRoot, c + new Vector2(-10f, 0f), new Vector2(8.5f, 2.8f), new Color(0.68f, 0.26f, 0.20f), 200f);
            SpawnFurniture(_mapRoot, c + new Vector2(2f, 0f), new Vector2(8.5f, 2.8f), new Color(0.22f, 0.44f, 0.64f), 200f);
            SpawnFurniture(_mapRoot, c + new Vector2(13f, 0f), new Vector2(6.5f, 2.8f), new Color(0.62f, 0.52f, 0.22f), 180f);

            SpawnChest(c + new Vector2(-4.5f, -5.5f));
            SpawnChest(c + new Vector2(7.5f, -5.5f));
            SpawnRandomLooseLoot(c + new Vector2(0f, -6.0f), true);
            SpawnRandomLooseAmmo(c + new Vector2(-12f, -5.5f));
        }

        private void BuildResearchLabPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 38f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Clean futuristic lab concrete
            CreateStaticBox($"LabGround_{poi.name}", c, new Vector2(size, size), new Color(0.32f, 0.37f, 0.42f), -44, false);
            CreateStaticBox("LabReactorPad", c, new Vector2(11f, 11f), new Color(0.18f, 0.46f, 0.62f, 0.85f), -42, false);

            // Two symmetrical Lab Wings
            Rect leftWing = new Rect(c.x - 16f, c.y - 6f, 11f, 12f);
            Rect rightWing = new Rect(c.x + 5f, c.y - 6f, 11f, 12f);
            if (!OverlapsAnyHouse(leftWing, 1.5f))
            {
                HouseBounds.Add(leftWing);
                BuildHouse(leftWing, HouseBounds.Count, highTierLoot: true);
            }
            if (!OverlapsAnyHouse(rightWing, 1.5f))
            {
                HouseBounds.Add(rightWing);
                BuildHouse(rightWing, HouseBounds.Count, highTierLoot: true);
            }

            SpawnFurniture(_mapRoot, c + new Vector2(0f, 8.5f), new Vector2(3.6f, 1.0f), new Color(0.45f, 0.72f, 0.85f), 150f);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, -8.5f), new Vector2(3.6f, 1.0f), new Color(0.45f, 0.72f, 0.85f), 150f);
            SpawnChest(c + new Vector2(0f, 2.2f));
            SpawnChest(c + new Vector2(0f, -2.2f));
            SpawnRandomLooseHeal(c + new Vector2(2.6f, 0f));
            SpawnRandomLooseLoot(c + new Vector2(-2.6f, 0f), true);
        }

        private void CreateIntermediateLandmarks()
        {
            // 1. Roadside Checkpoints along long road segments
            foreach (var seg in RoadSegments)
            {
                float len = Vector2.Distance(seg.a, seg.b);
                if (len < 40f) continue;

                Vector2 mid = (seg.a + seg.b) * 0.5f;
                if (IsInsideSettlementPlaza(mid) || IsInsideAnyHouse(mid, 4f)) continue;

                Vector2 dir = (seg.b - seg.a).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x);

                CreateStaticBox("CheckpointPad", mid, new Vector2(8f, 8f), new Color(0.36f, 0.35f, 0.32f, 0.85f), -44, false);
                SpawnFurniture(_mapRoot, mid + perp * 3.4f, new Vector2(2.4f, 0.85f), new Color(0.54f, 0.49f, 0.36f), 110f);
                SpawnFurniture(_mapRoot, mid - perp * 3.4f, new Vector2(2.4f, 0.85f), new Color(0.54f, 0.49f, 0.36f), 110f);
                SpawnChest(mid + perp * 2.1f);
                SpawnRandomLooseAmmo(mid - perp * 2.0f);
                Waypoints.Add(mid);
            }

            // 2. Wilderness Watchtowers (small tactical lookouts)
            for (int i = 0; i < 4; i++)
            {
                Vector2 pos = FindClearLandmarkPoint(6f);
                if (pos == Vector2.zero) continue;

                CreateStaticBox("WatchtowerFloor", pos, new Vector2(6.2f, 6.2f), new Color(0.48f, 0.36f, 0.22f), -42, false);
                Color pillarCol = new Color(0.30f, 0.22f, 0.14f);
                CreateWallSegment(_mapRoot, pos + new Vector2(-2.6f, 2.6f), new Vector2(0.8f, 0.8f), pillarCol);
                CreateWallSegment(_mapRoot, pos + new Vector2(2.6f, 2.6f), new Vector2(0.8f, 0.8f), pillarCol);
                CreateWallSegment(_mapRoot, pos + new Vector2(-2.6f, -2.6f), new Vector2(0.8f, 0.8f), pillarCol);
                CreateWallSegment(_mapRoot, pos + new Vector2(2.6f, -2.6f), new Vector2(0.8f, 0.8f), pillarCol);

                SpawnChest(pos + new Vector2(0.8f, 0.5f));
                SpawnRandomLooseLoot(pos + new Vector2(-1.1f, -0.8f), true);
                Waypoints.Add(pos);
            }

            // 3. Abandoned Supply Convoys / Mini-Rastplätze
            for (int i = 0; i < 5; i++)
            {
                Vector2 pos = FindClearLandmarkPoint(6.5f);
                if (pos == Vector2.zero) continue;

                CreateStaticBox("SupplyStopPad", pos, new Vector2(8.5f, 8.5f), new Color(0.43f, 0.38f, 0.29f, 0.80f), -44, false);
                // Wrecked truck / supply crates
                SpawnFurniture(_mapRoot, pos + new Vector2(-1.8f, 1.2f), new Vector2(3.8f, 1.8f), new Color(0.36f, 0.42f, 0.35f), 145f);
                SpawnFurniture(_mapRoot, pos + new Vector2(2.0f, -1.6f), new Vector2(1.5f, 1.5f), new Color(0.56f, 0.39f, 0.19f), 75f);
                SpawnChest(pos + new Vector2(1.8f, 1.5f));
                SpawnRandomLooseHeal(pos + new Vector2(-1.5f, -1.8f));
                Waypoints.Add(pos);
            }
        }

        private Vector2 FindClearLandmarkPoint(float clearance)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                Vector2 p = new Vector2(Random.Range(-HalfSize + 18f, HalfSize - 18f), Random.Range(-HalfSize + 18f, HalfSize - 18f));
                if (IsInsideAnyHouse(p, clearance) || IsInsideSettlementPlaza(p) || IsNearAnyRoad(p, clearance)) continue;
                if (Physics2D.OverlapCircle(p, clearance * 0.65f) == null) return p;
            }
            return Vector2.zero;
        }

        private bool OverlapsAnyHouse(Rect candidate, float padding)
        {
            Rect padded = new Rect(candidate.x - padding, candidate.y - padding, candidate.width + padding * 2f, candidate.height + padding * 2f);
            foreach (var existing in HouseBounds)
            {
                if (existing.Overlaps(padded)) return true;
            }
            return false;
        }

        private void BuildHouse(Rect rect, int index, bool highTierLoot)
        {
            GameObject house = new GameObject($"House_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 center = rect.center;
            float w = rect.width;
            float h = rect.height;

            bool woodFloor = index % 2 == 0;
            Color floorCol = woodFloor ? new Color(0.55f, 0.42f, 0.28f) : new Color(0.58f, 0.58f, 0.55f);
            CreateStaticBox("Floor", center, new Vector2(w, h), floorCol, -40, false, house.transform);

            float wallThick = 0.55f;
            Color wallColor = new Color(0.27f, 0.26f, 0.25f);
            float doorWidth = 2.4f;

            CreateWallWithDoor(house.transform, new Vector2(center.x, rect.yMax), w, wallThick, true, doorWidth, wallColor);
            CreateWallWithDoor(house.transform, new Vector2(center.x, rect.yMin), w, wallThick, true, doorWidth, wallColor);
            CreateWallWithDoor(house.transform, new Vector2(rect.xMin, center.y), h, wallThick, false, doorWidth, wallColor);
            if (index % 3 != 0)
                CreateWallWithDoor(house.transform, new Vector2(rect.xMax, center.y), h, wallThick, false, doorWidth, wallColor);
            else
                CreateWallSegment(house.transform, new Vector2(rect.xMax, center.y), new Vector2(wallThick, h), wallColor);

            // Interior dividing wall creating 2 rooms with doorway
            bool splitVertical = w >= h;
            if (splitVertical)
            {
                float splitX = center.x + Random.Range(-1.3f, 1.3f);
                CreateWallWithDoor(house.transform, new Vector2(splitX, center.y), h - wallThick, 0.42f, false, 2.2f, new Color(0.38f, 0.36f, 0.34f));
            }
            else
            {
                float splitY = center.y + Random.Range(-1.3f, 1.3f);
                CreateWallWithDoor(house.transform, new Vector2(center.x, splitY), w - wallThick, 0.42f, true, 2.2f, new Color(0.38f, 0.36f, 0.34f));
            }

            // Interior Furniture (destructible cover)
            SpawnFurniture(house.transform, new Vector2(rect.xMin + 2.1f, rect.yMax - 2.1f), new Vector2(2.1f, 1.2f), new Color(0.45f, 0.28f, 0.14f), 90f);
            SpawnFurniture(house.transform, new Vector2(rect.xMax - 2.1f, rect.yMin + 2.0f), new Vector2(2.3f, 1.3f), new Color(0.68f, 0.25f, 0.25f), 110f);
            if (Random.value < 0.72f)
                SpawnFurniture(house.transform, new Vector2(rect.xMax - 2.0f, rect.yMax - 2.0f), new Vector2(1.3f, 1.3f), new Color(0.52f, 0.38f, 0.20f), 80f);

            // Interior Chest(s)
            SpawnChest(new Vector2(rect.xMin + 2.2f, rect.yMin + 2.2f));
            if ((highTierLoot || w * h > 155f) && Random.value < 0.65f)
                SpawnChest(new Vector2(rect.xMax - 2.4f, rect.yMax - 3.4f));

            // Interior Loose Loot
            SpawnRandomLooseLoot(center + new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(-2.2f, 2.2f)), true);
            SpawnRandomLooseAmmo(center + new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(-2.2f, 2.2f)));
            if (Random.value < 0.80f)
                SpawnRandomLooseHeal(center + new Vector2(Random.Range(-2.0f, 2.0f), Random.Range(-2.0f, 2.0f)));

            Waypoints.Add(center + new Vector2(-w * 0.28f, 0));
            Waypoints.Add(center + new Vector2(w * 0.28f, 0));
            Waypoints.Add(new Vector2(center.x, rect.yMax + 2.2f));
            Waypoints.Add(new Vector2(center.x, rect.yMin - 2.2f));
        }

        private void CreateWallWithDoor(Transform parent, Vector2 center, float length, float thickness, bool horizontal, float doorWidth, Color color)
        {
            float segLen = (length - doorWidth) * 0.5f;
            if (segLen <= 0.3f) return;

            if (horizontal)
            {
                float offset = (segLen + doorWidth) * 0.5f;
                CreateWallSegment(parent, center + new Vector2(-offset, 0), new Vector2(segLen, thickness), color);
                CreateWallSegment(parent, center + new Vector2(offset, 0), new Vector2(segLen, thickness), color);
            }
            else
            {
                float offset = (segLen + doorWidth) * 0.5f;
                CreateWallSegment(parent, center + new Vector2(0, -offset), new Vector2(thickness, segLen), color);
                CreateWallSegment(parent, center + new Vector2(0, offset), new Vector2(thickness, segLen), color);
            }
        }

        private void CreateWallSegment(Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            GameObject wall = CreateStaticBox("Wall", pos, size, color, 5, true, parent);
            wall.tag = "Wall";
        }

        private void SpawnFurniture(Transform parent, Vector2 pos, Vector2 size, Color color, float hp)
        {
            GameObject prop = CreateStaticBox("Furniture", pos, size, color, -5, true, parent);
            prop.tag = "Obstacle";
            var dp = prop.AddComponent<DestructibleProp>();
            dp.Init(hp, prop.GetComponent<SpriteRenderer>(), true);
        }

        private void CreateRocks()
        {
            int created = 0;
            int tries = 0;
            while (created < rockCount && tries < rockCount * 12)
            {
                tries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 6f, HalfSize - 6f), Random.Range(-HalfSize + 6f, HalfSize - 6f));
                if (IsInsideAnyHouse(pos, 2.6f) || IsNearAnyRoad(pos, 3.6f)) continue;

                GameObject rock = new GameObject("Rock");
                rock.transform.SetParent(_mapRoot);
                rock.transform.position = pos;
                float scale = Random.Range(0.95f, 1.75f);
                rock.transform.localScale = new Vector3(scale, scale, 1f);
                rock.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                rock.tag = "Wall";
                rock.layer = GameLayers.RockLayer;

                var sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralAssetFactory.RockSprite;
                sr.sortingOrder = 2;

                GameObject rockShadow = new GameObject("RockShadow");
                rockShadow.transform.SetParent(_mapRoot);
                rockShadow.transform.position = pos + new Vector2(0.18f, -0.18f) * scale;
                rockShadow.transform.localScale = new Vector3(2.3f * scale, 2.3f * scale, 1f);
                var rsh = rockShadow.AddComponent<SpriteRenderer>();
                rsh.sprite = ProceduralAssetFactory.SoftGlowSprite;
                rsh.color = new Color(0f, 0f, 0f, 0.34f);
                rsh.sortingOrder = 0;

                var col = rock.AddComponent<CircleCollider2D>();
                col.radius = 0.95f;
                created++;
            }
        }

        private void CreateTrees()
        {
            int tries = 0;
            while (TreePositions.Count < treeCount && tries < treeCount * 12)
            {
                tries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 5f, HalfSize - 5f), Random.Range(-HalfSize + 5f, HalfSize - 5f));
                if (IsInsideAnyHouse(pos, 3.2f) || IsInsideSettlementPlaza(pos) || IsNearAnyRoad(pos, 3.8f)) continue;

                // Pick tree variant based on latitude/randomness for natural biome feel
                int variant = Random.value < 0.30f ? 1 : (Random.value < 0.25f ? 2 : (Random.value < 0.35f ? 3 : 0));
                SpawnTree(pos, variant);
            }
        }

        private void SpawnTree(Vector2 pos, int variant)
        {
            TreePositions.Add(pos);

            GameObject tree = new GameObject($"Tree_v{variant}");
            tree.transform.SetParent(_mapRoot);
            tree.transform.position = pos;
            tree.tag = "Wall";

            float trunkScale = variant == 1 ? Random.Range(0.75f, 1.0f) : Random.Range(0.80f, 1.15f);
            var trunkSr = tree.AddComponent<SpriteRenderer>();
            trunkSr.sprite = ProceduralAssetFactory.TreeTrunkSprite;
            trunkSr.color = variant == 3
                ? new Color(0.82f, 0.80f, 0.76f) // Birch pale bark
                : (variant == 1 ? new Color(0.28f, 0.18f, 0.11f) : new Color(0.38f, 0.25f, 0.14f));
            trunkSr.sortingOrder = 1;
            tree.transform.localScale = new Vector3(trunkScale, trunkScale, 1f);

            var col = tree.AddComponent<CircleCollider2D>();
            col.radius = 0.46f;

            // Overhead Canopy (non-colliding, fades when player is under it)
            GameObject canopy = new GameObject("Canopy");
            canopy.transform.SetParent(tree.transform);
            canopy.transform.localPosition = Vector3.zero;
            float cScale = Random.Range(0.95f, 1.55f);
            canopy.transform.localScale = new Vector3(cScale, cScale, 1f);
            canopy.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            var cSr = canopy.AddComponent<SpriteRenderer>();
            cSr.sprite = ProceduralAssetFactory.GetTreeCanopySprite(variant);
            float tintVar = Random.Range(0.88f, 1.12f);
            cSr.color = new Color(tintVar, tintVar, tintVar, 1f);
            cSr.sortingOrder = 30;

            GameObject treeShadow = new GameObject("TreeShadow");
            treeShadow.transform.SetParent(_mapRoot);
            treeShadow.transform.position = pos + new Vector2(0.32f, -0.32f);
            treeShadow.transform.localScale = new Vector3(3.6f * cScale, 3.6f * cScale, 1f);
            var tsh = treeShadow.AddComponent<SpriteRenderer>();
            tsh.sprite = ProceduralAssetFactory.SoftGlowSprite;
            tsh.color = new Color(0f, 0f, 0f, 0.28f);
            tsh.sortingOrder = -1;

            _treeCanopies.Add(new TreeCanopyEntry
            {
                pos = pos,
                sr = cSr,
                alpha = 1f
            });
        }

        private void CreateExtraChestsAndLooseLoot()
        {
            for (int i = 0; i < extraWildChests; i++)
            {
                Vector2 pos = FindClearPoint(2.0f);
                SpawnChest(pos);
            }

            for (int i = 0; i < looseLootCount; i++)
            {
                Vector2 pos = FindClearPoint(1.2f);
                float roll = Random.value;
                if (roll < 0.48f)
                    SpawnRandomLooseLoot(pos, false);
                else if (roll < 0.78f)
                    SpawnRandomLooseHeal(pos);
                else
                    SpawnRandomLooseAmmo(pos);
            }
        }

        private void SpawnRandomAmmo(Vector2 pos)
        {
            AmmoType[] types = { AmmoType.Light, AmmoType.Medium, AmmoType.Heavy, AmmoType.Shells, AmmoType.Explosive };
            AmmoType chosen = types[Random.Range(0, types.Length)];
            int amount = chosen switch
            {
                AmmoType.Light => 24,
                AmmoType.Medium => 20,
                AmmoType.Heavy => 8,
                AmmoType.Shells => 8,
                AmmoType.Explosive => 2,
                _ => 15
            };
            PickupItem.SpawnAmmo(pos, chosen, amount);
        }

        private void SpawnRandomLooseAmmo(Vector2 pos) => SpawnRandomAmmo(pos);

        private void BuildNavigationWaypoints()
        {
            for (int i = 0; i < 85; i++)
            {
                Waypoints.Add(FindClearPoint(1.5f));
            }
        }

        public Vector2 FindClearPoint(float checkRadius)
        {
            for (int i = 0; i < 60; i++)
            {
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 10f, HalfSize - 10f), Random.Range(-HalfSize + 10f, HalfSize - 10f));
                if (Physics2D.OverlapCircle(pos, checkRadius) == null)
                    return pos;
            }
            return Vector2.zero;
        }

        public List<Vector2> GenerateBalancedSpawnPoints(int count)
        {
            List<Vector2> spawns = new List<Vector2>(count);
            float minSpacing = 18f;
            int attempts = 0;

            while (spawns.Count < count && attempts < count * 85)
            {
                attempts++;
                float margin = 12f;
                Vector2 candidate = new Vector2(
                    Random.Range(-HalfSize + margin, HalfSize - margin),
                    Random.Range(-HalfSize + margin, HalfSize - margin)
                );

                if (Physics2D.OverlapCircle(candidate, 1.35f) != null) continue;

                bool tooClose = false;
                float currentMinDist = attempts > count * 45 ? minSpacing * 0.6f : minSpacing;
                for (int i = 0; i < spawns.Count; i++)
                {
                    if ((spawns[i] - candidate).sqrMagnitude < currentMinDist * currentMinDist)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (!tooClose) spawns.Add(candidate);
            }

            while (spawns.Count < count)
                spawns.Add(FindClearPoint(1.1f));

            return spawns;
        }

        private bool IsInsideAnyHouse(Vector2 pos, float padding)
        {
            foreach (var r in HouseBounds)
            {
                Rect expanded = new Rect(r.x - padding, r.y - padding, r.width + padding * 2f, r.height + padding * 2f);
                if (expanded.Contains(pos)) return true;
            }
            return false;
        }

        private bool IsInsideSettlementPlaza(Vector2 pos)
        {
            foreach (var p in Pois)
            {
                if ((p.type == PoiType.City || p.type == PoiType.Village || p.type == PoiType.Campsite) &&
                    Vector2.Distance(pos, p.center) < p.radius * 0.85f)
                    return true;
            }
            return false;
        }

        private bool IsNearAnyRoad(Vector2 pos, float clearance)
        {
            foreach (var seg in RoadSegments)
            {
                float d = DistanceToSegment(pos, seg.a, seg.b);
                if (d < seg.width * 0.5f + clearance) return true;
            }
            return false;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }

        private void SpawnChest(Vector2 pos)
        {
            if (Physics2D.OverlapCircle(pos, 0.7f) != null) return;
            GameObject go = new GameObject("LootChest");
            go.transform.SetParent(_mapRoot);
            go.transform.position = pos;
            var chest = go.AddComponent<LootChest>();
            chest.Initialize();
        }

        private void SpawnRandomLooseLoot(Vector2 pos, bool indoor)
        {
            var weapon = WeaponDatabase.Instance.GetRandomWeapon(allowHighTier: indoor || Random.value < 0.45f);
            var rarity = WeaponDatabase.RollRarity(indoor && Random.value < 0.35f);
            PickupItem.SpawnWeapon(pos, weapon, rarity, weapon.maxStackCount > 1 ? Random.Range(1, weapon.maxStackCount + 1) : weapon.magazineSize);
        }

        private void SpawnRandomLooseHeal(Vector2 pos)
        {
            var heal = WeaponDatabase.Instance.GetRandomHeal();
            int count = heal.healType switch
            {
                HealType.Bandage => 3,
                HealType.MiniShield => 2,
                HealType.ChugSplash => 2,
                HealType.MedMist => 2,
                _ => 1
            };
            PickupItem.SpawnHeal(pos, heal, count);
        }

        private GameObject CreateStaticBox(string name, Vector2 pos, Vector2 size, Color color, int sortingOrder, bool addCollider, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _mapRoot);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                go.AddComponent<BoxCollider2D>();
            }
            return go;
        }
    }
}
