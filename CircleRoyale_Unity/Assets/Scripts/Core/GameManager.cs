using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int TotalMatchPlayers = 50;

        public GameState State { get; private set; } = GameState.Lobby;
        public ProceduralMapGenerator MapGenerator { get; private set; }
        public StormZoneController StormZone { get; private set; }
        public FogOfWarController FogOfWar { get; private set; }
        public CircleRoyaleUI UI { get; private set; }

        public CharacterEntity LocalPlayer { get; private set; }
        public List<CharacterEntity> AllCombatants { get; } = new List<CharacterEntity>();
        public int AliveCount { get; private set; }

        private Transform _matchRoot;
        private float _matchStartTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            GameObject root = new GameObject("CircleRoyale_Bootstrap");
            root.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupCamera();
            MapGenerator = gameObject.AddComponent<ProceduralMapGenerator>();
            StormZone = gameObject.AddComponent<StormZoneController>();
            FogOfWar = gameObject.AddComponent<FogOfWarController>();
            UI = gameObject.AddComponent<CircleRoyaleUI>();
            UI.Initialize();

            // Pre-initialize database
            _ = WeaponDatabase.Instance;
            State = GameState.Lobby;
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 11.5f;
            cam.backgroundColor = new Color(0.14f, 0.17f, 0.14f);
            cam.transform.position = new Vector3(0f, 0f, -15f);
        }

        public BotDifficulty SelectedDifficulty { get; private set; } = BotDifficulty.Normal;

        public void StartMatch(string playerName, BotDifficulty difficulty = BotDifficulty.Normal)
        {
            SelectedDifficulty = difficulty;
            CleanupMatchObjects();
            State = GameState.Generating;

            _matchRoot = new GameObject("MatchEntities").transform;
            MapGenerator.GenerateMap();
            StormZone.Initialize(MapGenerator.HalfSize);
            UI.Minimap.BakeStaticMap(MapGenerator);

            SpawnAll50Players(playerName);
            FogOfWar.Initialize(LocalPlayer.transform);

            _matchStartTime = Time.time;
            State = GameState.Playing;
            UI.ShowGameplay(LocalPlayer);
        }

        public void ReturnToLobby()
        {
            StormZone.StopZone();
            CleanupMatchObjects();
            MapGenerator.ClearMap();
            State = GameState.Lobby;
            UI.ShowLobby();
        }

        private void CleanupMatchObjects()
        {
            AllCombatants.Clear();
            LocalPlayer = null;
            if (_matchRoot != null) Destroy(_matchRoot.gameObject);

            // Clean up any loose pickups / projectiles / shields left in scene
            foreach (var p in FindObjectsByType<PickupItem>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            foreach (var pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(pr.gameObject);
            foreach (var sh in FindObjectsByType<DeployableShield>(FindObjectsSortMode.None)) Destroy(sh.gameObject);
        }

        private void SpawnAll50Players(string playerName)
        {
            List<Vector2> spawns = MapGenerator.GenerateBalancedSpawnPoints(TotalMatchPlayers);
            List<string> botNames = GamerNameGenerator.GenerateUniqueNames(TotalMatchPlayers - 1);

            // Pick random spawn index for the human player too
            int humanSpawnIndex = Random.Range(0, spawns.Count);

            for (int i = 0; i < TotalMatchPlayers; i++)
            {
                bool isHuman = (i == humanSpawnIndex);
                string entityName = isHuman ? playerName : botNames[i < humanSpawnIndex ? i : i - 1];
                Color color = isHuman
                    ? new Color(0.24f, 0.62f, 0.96f)
                    : Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.45f, 0.78f), Random.Range(0.65f, 0.90f));

                GameObject go = new GameObject(isHuman ? $"PLAYER_{entityName}" : $"BOT_{entityName}");
                go.transform.SetParent(_matchRoot);
                go.transform.position = spawns[i];

                var ce = go.AddComponent<CharacterEntity>();
                ce.Initialize(entityName, isHuman, color, SelectedDifficulty);
                AllCombatants.Add(ce);

                // Every player spawns with basic melee knife in slot 1 (fair BR start)
                var starterKnife = WeaponDatabase.Instance.GetWeapon("melee_knife");
                ce.Inventory.TryAddWeapon(starterKnife, ItemRarity.Common, 1, false, spawns[i]);

                if (isHuman)
                {
                    LocalPlayer = ce;
                    Camera.main.transform.position = new Vector3(spawns[i].x, spawns[i].y, -15f);
                }
            }

            AliveCount = TotalMatchPlayers;
        }

        public void NotifyGunfire(Vector2 pos, float radius, CharacterEntity shooter)
        {
            if (LocalPlayer != null && LocalPlayer.IsAlive && shooter != LocalPlayer)
            {
                float pingRadius = radius * 1.45f;
                if (((Vector2)LocalPlayer.transform.position - pos).sqrMagnitude <= pingRadius * pingRadius)
                {
                    UI?.Minimap?.AddGunfirePing(pos);
                }
            }

            float rSq = radius * radius;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsAlive || c.IsHumanPlayer || c == shooter) continue;
                if (((Vector2)c.transform.position - pos).sqrMagnitude <= rSq)
                {
                    var bot = c.GetComponent<BotController>();
                    if (bot != null) bot.OnHearGunfire(pos);
                }
            }
        }

        public void ReportElimination(CharacterEntity victim, CharacterEntity killer, bool stormDeath)
        {
            if (State != GameState.Playing) return;

            int placement = AliveCount;
            AliveCount = Mathf.Max(0, AliveCount - 1);

            string msg = stormDeath || killer == null
                ? $"{victim.PlayerName} ist im Sturm gefallen"
                : $"{killer.PlayerName} hat {victim.PlayerName} eliminiert";
            UI.PushKillFeed(msg);

            if (victim.IsHumanPlayer)
            {
                RecordCareerStats(victory: false, kills: victim.Kills);
                State = GameState.Defeat;
                StormZone.StopZone();
                UI.ShowEndScreen(false, placement, stormDeath ? null : killer?.PlayerName, victim.Kills, victim.DamageDealt, Time.time - _matchStartTime);
                return;
            }

            if (AliveCount <= 1 && LocalPlayer != null && LocalPlayer.IsAlive)
            {
                RecordCareerStats(victory: true, kills: LocalPlayer.Kills);
                State = GameState.Victory;
                StormZone.StopZone();
                UI.ShowEndScreen(true, 1, null, LocalPlayer.Kills, LocalPlayer.DamageDealt, Time.time - _matchStartTime);
            }
        }

        private void RecordCareerStats(bool victory, int kills)
        {
            PlayerPrefs.SetInt("CR_Matches", PlayerPrefs.GetInt("CR_Matches", 0) + 1);
            PlayerPrefs.SetInt("CR_Kills", PlayerPrefs.GetInt("CR_Kills", 0) + kills);
            if (victory)
                PlayerPrefs.SetInt("CR_Wins", PlayerPrefs.GetInt("CR_Wins", 0) + 1);
            PlayerPrefs.Save();
        }
    }
}
