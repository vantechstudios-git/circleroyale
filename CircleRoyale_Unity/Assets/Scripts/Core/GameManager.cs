using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int TotalMatchPlayers = 50;

        public GameState State { get; private set; } = GameState.Lobby;
        public bool IsLobbyDemo { get; private set; }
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
            StartLobbyDemo();
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            if (FindFirstObjectByType<AudioListener>(FindObjectsInactive.Exclude) == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }
            AudioListener.pause = false;
            if (AudioListener.volume < 0.05f) AudioListener.volume = 1f;

            cam.orthographic = true;
            cam.orthographicSize = 11.5f;
            cam.backgroundColor = new Color(0.14f, 0.17f, 0.14f);
            cam.transform.position = new Vector3(0f, 0f, -15f);
        }

        public BotDifficulty SelectedDifficulty { get; private set; } = BotDifficulty.Normal;
        public TeamMode SelectedTeamMode { get; private set; } = TeamMode.Solo;

        public void ReturnToLobby()
        {
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            CleanupMatchObjects();
            MapGenerator.ClearMap();
            State = GameState.Lobby;
            UI.ShowLobby();
            StartLobbyDemo();
        }

        private void StartLobbyDemo()
        {
            CleanupMatchObjects();
            IsLobbyDemo = true;
            AudioListener.volume = 0f; // Soundless background demo
            State = GameState.Generating;

            _matchRoot = new GameObject("MatchEntities").transform;
            MapGenerator.mapSize = 70f;
            MapGenerator.rockCount = 14;
            MapGenerator.treeCount = 24;
            MapGenerator.extraWildChests = 3;
            MapGenerator.looseLootCount = 10;
            MapGenerator.GenerateMap();
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);

            string[] demoWeapons = { "ar_m4", "smg_mp5", "shotgun_pump", "pistol_glock", "sniper_bolt" };
            List<string> botNames = GamerNameGenerator.GenerateUniqueNames(10);

            for (int i = 0; i < 10; i++)
            {
                Vector2 pos = Random.insideUnitCircle * 24f;
                Color color = Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.50f, 0.80f), Random.Range(0.70f, 0.92f));
                GameObject go = new GameObject($"DEMO_BOT_{botNames[i]}");
                go.transform.SetParent(_matchRoot);
                go.transform.position = pos;

                var ce = go.AddComponent<CharacterEntity>();
                ce.Initialize(botNames[i], false, color, BotDifficulty.Normal, 0.5f, i);
                AllCombatants.Add(ce);

                var wDef = WeaponDatabase.Instance.GetWeapon(demoWeapons[i % demoWeapons.Length]);
                if (wDef != null)
                {
                    ce.Inventory.TryAddWeapon(wDef, ItemRarity.Rare, wDef.magazineSize, false, pos);
                    if (wDef.ammoType != AmmoType.None && wDef.ammoType != AmmoType.Consumable)
                        ce.Inventory.AddAmmo(wDef.ammoType, wDef.magazineSize * 4);
                }
            }

            AliveCount = 10;
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 0f, -15f);
                cam.orthographicSize = 16f;
            }
            State = GameState.Playing;
        }

        private System.Collections.IEnumerator RestartLobbyDemoDelayed()
        {
            yield return new WaitForSeconds(2.5f);
            if (IsLobbyDemo) StartLobbyDemo();
        }

        private Coroutine _transitionCoroutine;

        public void StartMatch(string playerName, BotDifficulty difficulty = BotDifficulty.Normal, TeamMode teamMode = TeamMode.Solo)
        {
            IsLobbyDemo = false;
            AudioListener.volume = 1f;
            SelectedDifficulty = difficulty;
            SelectedTeamMode = teamMode;
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            _transitionCoroutine = StartCoroutine(DropInTransitionRoutine(playerName));
        }

        private System.Collections.IEnumerator DropInTransitionRoutine(string playerName)
        {
            CleanupMatchObjects();
            State = GameState.Generating;

            _matchRoot = new GameObject("MatchEntities").transform;
            MapGenerator.mapSize = 310f;
            MapGenerator.rockCount = 85;
            MapGenerator.treeCount = 230;
            MapGenerator.extraWildChests = 18;
            MapGenerator.looseLootCount = 95;
            MapGenerator.GenerateMap();
            StormZone.Initialize(MapGenerator.HalfSize);
            UI.Minimap.BakeStaticMap(MapGenerator);

            const float dropDuration = 2.25f;
            SpawnAll50Players(playerName, dropDuration);
            FogOfWar.Initialize(LocalPlayer.transform);
            FogOfWar.SetFogActive(false);

            _matchStartTime = Time.time;
            UI.ShowGameplay(LocalPlayer);

            Vector2 spawnPos = LocalPlayer.transform.position;
            string zoneLabel = GetNearestPoiLabel(spawnPos);
            UI.ShowDropTransition(zoneLabel);

            Camera cam = Camera.main;
            Vector3 startCamPos = new Vector3(spawnPos.x - 14f, spawnPos.y + 16f, -15f);
            Vector3 endCamPos = new Vector3(spawnPos.x, spawnPos.y, -15f);
            float startOrtho = 31f;
            float endOrtho = 11.5f;

            if (cam != null)
            {
                cam.transform.position = startCamPos;
                cam.orthographicSize = startOrtho;
            }

            float elapsed = 0f;
            bool fogEnabled = false;
            while (elapsed < dropDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3.2f);

                if (cam != null)
                {
                    cam.transform.position = Vector3.Lerp(startCamPos, endCamPos, ease);
                    cam.orthographicSize = Mathf.Lerp(startOrtho, endOrtho, ease);
                }

                if (!fogEnabled && t >= 0.78f)
                {
                    fogEnabled = true;
                    FogOfWar.SetFogActive(true);
                    FogOfWar.visionRadius = 26f;
                    FogOfWar.SetTargetVisionRadius(18.5f);
                }

                int altitude = Mathf.RoundToInt(Mathf.Lerp(1200f, 0f, ease));
                UI.UpdateDropTransition(t, altitude);
                yield return null;
            }

            if (cam != null)
            {
                cam.transform.position = endCamPos;
                cam.orthographicSize = endOrtho;
            }
            if (!fogEnabled)
                FogOfWar.SetFogActive(true);

            LocalPlayer.GetComponent<PlayerController>()?.AddCameraShake(0.28f);
            State = GameState.Playing;
            UI.FinishDropTransition();
            _transitionCoroutine = null;
        }

        private string GetNearestPoiLabel(Vector2 pos)
        {
            string bestName = "Wildnis-Sektor";
            float bestDistSq = 55f * 55f;
            foreach (var poi in MapGenerator.Pois)
            {
                float dSq = (poi.center - pos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestName = poi.name;
                }
            }
            return bestName;
        }

        private void CleanupMatchObjects()
        {
            AllCombatants.Clear();
            LocalPlayer = null;
            if (_matchRoot != null) Destroy(_matchRoot.gameObject);

            // Clean up any loose pickups / projectiles / shields / VFX left in scene
            foreach (var p in FindObjectsByType<PickupItem>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            foreach (var pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(pr.gameObject);
            foreach (var sh in FindObjectsByType<DeployableShield>(FindObjectsSortMode.None)) Destroy(sh.gameObject);
            foreach (var qp in FindObjectsByType<QuickParticle>(FindObjectsSortMode.None)) Destroy(qp.gameObject);
            foreach (var dp in FindObjectsByType<FloatingDamagePopup>(FindObjectsSortMode.None)) Destroy(dp.gameObject);
        }

        private void SpawnAll50Players(string playerName, float dropDuration = 1.05f)
        {
            int teamSize = Mathf.Max(1, (int)SelectedTeamMode);
            int teamCount = SelectedTeamMode == TeamMode.Squad ? 12 : (SelectedTeamMode == TeamMode.Duo ? 25 : TotalMatchPlayers);
            int totalPlayers = teamCount * teamSize;

            List<Vector2> teamSpawns = MapGenerator.GenerateBalancedSpawnPoints(teamCount);
            List<string> botNames = GamerNameGenerator.GenerateUniqueNames(totalPlayers - 1);

            int humanTeamIndex = Random.Range(0, teamCount);
            int botNameIdx = 0;

            for (int t = 0; t < teamCount; t++)
            {
                Color teamColor = t == humanTeamIndex
                    ? new Color(0.24f, 0.62f, 0.96f)
                    : Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.45f, 0.78f), Random.Range(0.65f, 0.90f));

                for (int m = 0; m < teamSize; m++)
                {
                    bool isHuman = (t == humanTeamIndex && m == 0);
                    string entityName = isHuman ? playerName : botNames[botNameIdx++];
                    Vector2 spawnPos = teamSize == 1
                        ? teamSpawns[t]
                        : teamSpawns[t] + Random.insideUnitCircle * 3.0f;

                    Color color = isHuman
                        ? teamColor
                        : (t == humanTeamIndex ? new Color(0.28f, 0.78f, 0.88f) : teamColor);

                    GameObject go = new GameObject(isHuman ? $"PLAYER_{entityName}" : $"BOT_{entityName}");
                    go.transform.SetParent(_matchRoot);
                    go.transform.position = spawnPos;

                    BotDifficulty botDiff = SelectedDifficulty switch
                    {
                        BotDifficulty.Mixed => (BotDifficulty)Random.Range(0, 4),
                        BotDifficulty.Ranked => RankedSystem.RollBotDifficultyForCurrentTier(),
                        _ => SelectedDifficulty
                    };

                    var ce = go.AddComponent<CharacterEntity>();
                    ce.Initialize(entityName, isHuman, color, botDiff, dropDuration, t);
                    AllCombatants.Add(ce);

                    // Every player spawns with basic melee knife in slot 1 (fair BR start)
                    var starterKnife = WeaponDatabase.Instance.GetWeapon("melee_knife");
                    ce.Inventory.TryAddWeapon(starterKnife, ItemRarity.Common, 1, false, spawnPos);

                    if (isHuman)
                    {
                        LocalPlayer = ce;
                        Camera.main.transform.position = new Vector3(spawnPos.x, spawnPos.y, -15f);
                    }
                }
            }

            AliveCount = totalPlayers;
        }

        public void NotifyTeamAlert(CharacterEntity alerter, Vector2 enemyPos)
        {
            if (alerter == null) return;
            const float alertRadiusSq = 30f * 30f;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsAlive || c.IsHumanPlayer || c == alerter) continue;
                if (!c.IsSameTeam(alerter)) continue;
                if (((Vector2)c.transform.position - (Vector2)alerter.transform.position).sqrMagnitude <= alertRadiusSq)
                {
                    if (c.Bot != null) c.Bot.OnTeamAlert(enemyPos);
                }
            }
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
                    if (c.Bot != null) c.Bot.OnHearGunfire(pos);
                }
            }
        }

        public bool HasAliveTeammate(CharacterEntity entity, bool excludeDowned = false)
        {
            if (entity == null) return false;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || c == entity || !c.IsAlive || !c.IsSameTeam(entity)) continue;
                if (excludeDowned && c.IsDowned) continue;
                return true;
            }
            return false;
        }

        private CharacterEntity GetFirstAliveTeammate(CharacterEntity entity)
        {
            if (entity == null) return null;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c != null && c != entity && c.IsAlive && c.IsSameTeam(entity))
                    return c;
            }
            return null;
        }

        public void ReportElimination(CharacterEntity victim, CharacterEntity killer, bool stormDeath)
        {
            if (State != GameState.Playing) return;

            if (IsLobbyDemo)
            {
                AliveCount = Mathf.Max(0, AliveCount - 1);
                if (AliveCount <= 1)
                    StartCoroutine(RestartLobbyDemoDelayed());
                return;
            }

            // In Duo/Squad: if at least one teammate is still alive, schedule 60s respawn!
            if (SelectedTeamMode != TeamMode.Solo && HasAliveTeammate(victim, excludeDowned: false))
            {
                string msgRespawn = stormDeath || killer == null
                    ? $"{victim.PlayerName} im Sturm gefallen (Respawn in 60s)"
                    : $"{killer.PlayerName} hat {victim.PlayerName} gefinisht (Respawn in 60s)";
                UI.PushKillFeed(msgRespawn);
                StartCoroutine(TeamRespawnRoutine(victim, 60f));
                return;
            }

            int placement = AliveCount;
            AliveCount = Mathf.Max(0, AliveCount - 1);

            string msg = stormDeath || killer == null
                ? $"{victim.PlayerName} ist im Sturm gefallen"
                : $"{killer.PlayerName} hat {victim.PlayerName} eliminiert";
            UI.PushKillFeed(msg);

            bool localTeamWiped = LocalPlayer != null && !LocalPlayer.IsAlive && !HasAliveTeammate(LocalPlayer, excludeDowned: false);
            if (victim.IsHumanPlayer || localTeamWiped)
            {
                RecordCareerStats(victory: false, kills: LocalPlayer != null ? LocalPlayer.Kills : victim.Kills);
                State = GameState.Defeat;
                StormZone.StopZone();
                FogOfWar?.SetFogActive(false);
                UI.ShowEndScreen(false, placement, stormDeath ? null : killer?.PlayerName, LocalPlayer != null ? LocalPlayer.Kills : victim.Kills, LocalPlayer != null ? LocalPlayer.DamageDealt : victim.DamageDealt, Time.time - _matchStartTime);
                return;
            }

            bool anyEnemyAlive = false;
            if (LocalPlayer != null)
            {
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var c = AllCombatants[i];
                    if (c != null && c.IsAlive && !c.IsSameTeam(LocalPlayer))
                    {
                        anyEnemyAlive = true;
                        break;
                    }
                }
            }

            if (!anyEnemyAlive && LocalPlayer != null && (LocalPlayer.IsAlive || HasAliveTeammate(LocalPlayer, excludeDowned: false)))
            {
                RecordCareerStats(victory: true, kills: LocalPlayer.Kills);
                State = GameState.Victory;
                StormZone.StopZone();
                FogOfWar?.SetFogActive(false);
                UI.ShowEndScreen(true, 1, null, LocalPlayer.Kills, LocalPlayer.DamageDealt, Time.time - _matchStartTime);
            }
        }

        private System.Collections.IEnumerator TeamRespawnRoutine(CharacterEntity victim, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (State != GameState.Playing || victim == null) yield break;

            var anchor = GetFirstAliveTeammate(victim);
            if (anchor == null) yield break;

            Vector2 spawnPos = (Vector2)anchor.transform.position + Random.insideUnitCircle.normalized * 2.5f;
            victim.RespawnAt(spawnPos);
            UI.PushKillFeed($"{victim.PlayerName} ist zurück im Kampf!");
        }

        private void RecordCareerStats(bool victory, int kills)
        {
            PlayerPrefs.SetInt("CR_Matches", PlayerPrefs.GetInt("CR_Matches", 0) + 1);
            PlayerPrefs.SetInt("CR_Kills", PlayerPrefs.GetInt("CR_Kills", 0) + kills);
            if (victory)
                PlayerPrefs.SetInt("CR_Wins", PlayerPrefs.GetInt("CR_Wins", 0) + 1);
            PlayerPrefs.Save();

            if (SelectedDifficulty == BotDifficulty.Ranked)
            {
                RankedSystem.ApplyMatchResult(victory, kills, Time.time - _matchStartTime);
            }
        }
    }
}
