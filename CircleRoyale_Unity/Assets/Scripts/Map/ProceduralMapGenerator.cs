using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class ProceduralMapGenerator : MonoBehaviour
    {
        [Header("Map Dimensions")]
        public float mapSize = 220f;
        public int houseCount = 22;
        public int treeCount = 135;
        public int rockCount = 55;
        public int extraChestCount = 22;
        public int looseLootCount = 65;

        public float HalfSize => mapSize * 0.5f;

        public List<Rect> HouseBounds { get; } = new List<Rect>();
        public List<Vector2> TreePositions { get; } = new List<Vector2>();
        public List<Vector2> Waypoints { get; } = new List<Vector2>();

        private Transform _mapRoot;

        public void ClearMap()
        {
            if (_mapRoot != null) Destroy(_mapRoot.gameObject);
            HouseBounds.Clear();
            TreePositions.Clear();
            Waypoints.Clear();
        }

        public void GenerateMap()
        {
            ClearMap();
            _mapRoot = new GameObject("GeneratedMap").transform;
            _mapRoot.SetParent(transform);

            CreateGroundAndBorders();
            CreateRoads();
            CreateHouses();
            CreateRocks();
            CreateTrees();
            CreateExtraChestsAndLooseLoot();
            BuildNavigationWaypoints();
        }

        private void CreateGroundAndBorders()
        {
            // Grass background
            GameObject ground = new GameObject("Ground");
            ground.transform.SetParent(_mapRoot);
            var sr = ground.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = new Color(0.28f, 0.49f, 0.25f);
            sr.sortingOrder = -50;
            ground.transform.localScale = new Vector3(mapSize + 40f, mapSize + 40f, 1f);

            // Subtle biome patches
            for (int i = 0; i < 36; i++)
            {
                GameObject patch = new GameObject("BiomePatch");
                patch.transform.SetParent(_mapRoot);
                float x = Random.Range(-HalfSize + 10f, HalfSize - 10f);
                float y = Random.Range(-HalfSize + 10f, HalfSize - 10f);
                float w = Random.Range(14f, 34f);
                float h = Random.Range(14f, 34f);
                patch.transform.position = new Vector3(x, y, 0f);
                patch.transform.localScale = new Vector3(w, h, 1f);
                patch.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 180f));
                var psr = patch.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                psr.color = i % 2 == 0 ? new Color(0.24f, 0.43f, 0.21f, 0.45f) : new Color(0.35f, 0.54f, 0.26f, 0.35f);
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

        private void CreateRoads()
        {
            // Main North-South and East-West dirt roads with slight offset
            CreateRoadStrip(new Vector2(0, 0), new Vector2(mapSize, 6.5f));
            CreateRoadStrip(new Vector2(0, 0), new Vector2(6.5f, mapSize));
            CreateRoadStrip(new Vector2(-48f, 0), new Vector2(4.5f, mapSize * 0.75f));
            CreateRoadStrip(new Vector2(52f, 0), new Vector2(4.5f, mapSize * 0.75f));
        }

        private void CreateRoadStrip(Vector2 pos, Vector2 size)
        {
            GameObject road = new GameObject("Road");
            road.transform.SetParent(_mapRoot);
            road.transform.position = pos;
            road.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = road.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = new Color(0.46f, 0.41f, 0.33f, 0.85f);
            sr.sortingOrder = -45;
        }

        private void CreateHouses()
        {
            int attempts = 0;
            while (HouseBounds.Count < houseCount && attempts < houseCount * 15)
            {
                attempts++;
                float w = Random.Range(11f, 18f);
                float h = Random.Range(10f, 16f);
                float x = Random.Range(-HalfSize + w, HalfSize - w);
                float y = Random.Range(-HalfSize + h, HalfSize - h);

                // Keep off exact center road intersection slightly
                if (Mathf.Abs(x) < w * 0.65f || Mathf.Abs(y) < h * 0.65f) continue;

                Rect candidate = new Rect(x - w * 0.5f, y - h * 0.5f, w, h);
                Rect padded = new Rect(candidate.x - 4.5f, candidate.y - 4.5f, candidate.width + 9f, candidate.height + 9f);

                bool overlaps = false;
                foreach (var existing in HouseBounds)
                {
                    if (existing.Overlaps(padded))
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps) continue;

                HouseBounds.Add(candidate);
                BuildHouse(candidate, HouseBounds.Count);
            }
        }

        private void BuildHouse(Rect rect, int index)
        {
            GameObject house = new GameObject($"House_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 center = rect.center;
            float w = rect.width;
            float h = rect.height;

            // Interior Floor (wood or tile)
            bool woodFloor = index % 2 == 0;
            Color floorCol = woodFloor ? new Color(0.55f, 0.42f, 0.28f) : new Color(0.58f, 0.58f, 0.55f);
            CreateStaticBox("Floor", center, new Vector2(w, h), floorCol, -40, false, house.transform);

            float wallThick = 0.55f;
            Color wallColor = new Color(0.27f, 0.26f, 0.25f);
            float doorWidth = 2.4f;

            // Exterior walls with doorways (2 or 3 entrances for fair flow & anti-camping)
            CreateWallWithDoor(house.transform, new Vector2(center.x, rect.yMax), w, wallThick, true, doorWidth, wallColor);
            CreateWallWithDoor(house.transform, new Vector2(center.x, rect.yMin), w, wallThick, true, doorWidth, wallColor);
            CreateWallWithDoor(house.transform, new Vector2(rect.xMin, center.y), h, wallThick, false, doorWidth, wallColor);
            if (index % 3 != 0)
                CreateWallWithDoor(house.transform, new Vector2(rect.xMax, center.y), h, wallThick, false, doorWidth, wallColor);
            else
                CreateWallSegment(house.transform, new Vector2(rect.xMax, center.y), new Vector2(wallThick, h), wallColor);

            // Interior dividing wall creating 2 rooms with interior doorway
            bool splitVertical = w >= h;
            if (splitVertical)
            {
                float splitX = center.x + Random.Range(-1.5f, 1.5f);
                CreateWallWithDoor(house.transform, new Vector2(splitX, center.y), h - wallThick, 0.42f, false, 2.2f, new Color(0.38f, 0.36f, 0.34f));
            }
            else
            {
                float splitY = center.y + Random.Range(-1.5f, 1.5f);
                CreateWallWithDoor(house.transform, new Vector2(center.x, splitY), w - wallThick, 0.42f, true, 2.2f, new Color(0.38f, 0.36f, 0.34f));
            }

            // Interior Furniture (destructible cover: tables, beds, crates)
            SpawnFurniture(house.transform, new Vector2(rect.xMin + 2.2f, rect.yMax - 2.2f), new Vector2(2.2f, 1.2f), new Color(0.45f, 0.28f, 0.14f), 90f); // Table
            SpawnFurniture(house.transform, new Vector2(rect.xMax - 2.2f, rect.yMin + 2.0f), new Vector2(2.4f, 1.4f), new Color(0.68f, 0.25f, 0.25f), 110f); // Bed
            if (Random.value < 0.7f)
                SpawnFurniture(house.transform, new Vector2(rect.xMax - 2.0f, rect.yMax - 2.0f), new Vector2(1.3f, 1.3f), new Color(0.52f, 0.38f, 0.20f), 80f); // Crate

            // Interior Loot Chest(s)
            Vector2 chestPos = new Vector2(rect.xMin + 2.3f, rect.yMin + 2.3f);
            SpawnChest(chestPos);
            if (w * h > 165f && Random.value < 0.6f)
                SpawnChest(new Vector2(rect.xMax - 2.6f, rect.yMax - 3.6f));

            // Interior Loose Loot (weapon + heal + ammo)
            SpawnRandomLooseLoot(center + new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-2.5f, 2.5f)), true);
            SpawnRandomLooseAmmo(center + new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-2.5f, 2.5f)));
            if (Random.value < 0.75f)
                SpawnRandomLooseHeal(center + new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(-2.2f, 2.2f)));

            // Add doorway & perimeter waypoints for bot navigation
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
            while (created < rockCount && tries < rockCount * 10)
            {
                tries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 6f, HalfSize - 6f), Random.Range(-HalfSize + 6f, HalfSize - 6f));
                if (IsInsideAnyHouse(pos, 2.5f)) continue;

                GameObject rock = new GameObject("Rock");
                rock.transform.SetParent(_mapRoot);
                rock.transform.position = pos;
                float scale = Random.Range(0.95f, 1.65f);
                rock.transform.localScale = new Vector3(scale, scale, 1f);
                rock.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                rock.tag = "Wall";

                var sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralAssetFactory.RockSprite;
                sr.sortingOrder = 2;

                var col = rock.AddComponent<CircleCollider2D>();
                col.radius = 0.95f;
                created++;
            }
        }

        private void CreateTrees()
        {
            int tries = 0;
            while (TreePositions.Count < treeCount && tries < treeCount * 10)
            {
                tries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 5f, HalfSize - 5f), Random.Range(-HalfSize + 5f, HalfSize - 5f));
                if (IsInsideAnyHouse(pos, 3.2f)) continue;
                if (Mathf.Abs(pos.x) < 4.5f || Mathf.Abs(pos.y) < 4.5f) continue; // Keep main roads clear

                TreePositions.Add(pos);

                GameObject tree = new GameObject("Tree");
                tree.transform.SetParent(_mapRoot);
                tree.transform.position = pos;
                tree.tag = "Wall";

                // Solid trunk
                var trunkSr = tree.AddComponent<SpriteRenderer>();
                trunkSr.sprite = ProceduralAssetFactory.TreeTrunkSprite;
                trunkSr.color = new Color(0.36f, 0.24f, 0.13f);
                trunkSr.sortingOrder = 1;
                tree.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

                var col = tree.AddComponent<CircleCollider2D>();
                col.radius = 0.48f;

                // Overhead Canopy (non-colliding, fades when player is under it)
                GameObject canopy = new GameObject("Canopy");
                canopy.transform.SetParent(tree.transform);
                canopy.transform.localPosition = Vector3.zero;
                float cScale = Random.Range(1.05f, 1.4f);
                canopy.transform.localScale = new Vector3(cScale, cScale, 1f);
                canopy.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                var cSr = canopy.AddComponent<SpriteRenderer>();
                cSr.sprite = ProceduralAssetFactory.TreeCanopySprite;
                cSr.sortingOrder = 30;

                var fade = tree.AddComponent<TreeCanopyFade>();
                fade.Init(cSr);
            }
        }

        private void CreateExtraChestsAndLooseLoot()
        {
            for (int i = 0; i < extraChestCount; i++)
            {
                Vector2 pos = FindClearPoint(2.0f);
                SpawnChest(pos);
            }

            for (int i = 0; i < looseLootCount; i++)
            {
                Vector2 pos = FindClearPoint(1.2f);
                float roll = Random.value;
                if (roll < 0.50f)
                    SpawnRandomLooseLoot(pos, false);
                else if (roll < 0.75f)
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
            for (int i = 0; i < 60; i++)
            {
                Waypoints.Add(FindClearPoint(1.5f));
            }
        }

        public Vector2 FindClearPoint(float checkRadius)
        {
            for (int i = 0; i < 60; i++)
            {
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 8f, HalfSize - 8f), Random.Range(-HalfSize + 8f, HalfSize - 8f));
                if (Physics2D.OverlapCircle(pos, checkRadius) == null)
                    return pos;
            }
            return Vector2.zero;
        }

        public List<Vector2> GenerateBalancedSpawnPoints(int count)
        {
            List<Vector2> spawns = new List<Vector2>(count);
            float minSpacing = 14f;
            int attempts = 0;

            while (spawns.Count < count && attempts < count * 80)
            {
                attempts++;
                float margin = 10f;
                Vector2 candidate = new Vector2(
                    Random.Range(-HalfSize + margin, HalfSize - margin),
                    Random.Range(-HalfSize + margin, HalfSize - margin)
                );

                // Avoid spawning inside walls/rocks/trees
                if (Physics2D.OverlapCircle(candidate, 1.35f) != null) continue;

                // Ensure fair separation between all 50 players
                bool tooClose = false;
                float currentMinDist = attempts > count * 40 ? minSpacing * 0.6f : minSpacing;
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

            // Fallback fill if needed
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
            int count = heal.healType == HealType.Bandage ? 3 : (heal.healType == HealType.MiniShield ? 2 : 1);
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
