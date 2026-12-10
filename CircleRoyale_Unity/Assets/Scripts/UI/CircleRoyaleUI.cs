using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CircleRoyale
{
    public class CircleRoyaleUI : MonoBehaviour
    {
        private Font _font;
        private Canvas _canvas;

        // Panels
        private GameObject _lobbyPanel;
        private GameObject _guidePanel;
        private GameObject _hudPanel;
        private GameObject _inventoryPanel;
        private GameObject _endPanel;

        // Lobby Controls
        private InputField _nameInput;
        private Text _careerStatsText;
        private BotDifficulty _selectedDifficulty = BotDifficulty.Normal;
        private TeamMode _selectedTeamMode = TeamMode.Solo;
        private readonly Image[] _diffBtnImgs = new Image[6];
        private readonly Image[] _teamBtnImgs = new Image[3];
        private Text _diffDescText;

        // Right-side Stats & Ranked Tabs
        private GameObject _statsTabContent;
        private GameObject _rankedTabContent;
        private Image _statsTabBtnImg;
        private Image _rankedTabBtnImg;
        private Text _rankedTierText;
        private Text _rankedPointsText;
        private Image _rankedProgressFill;
        private Text _rankedDetailsText;
        private RectTransform _lobbyCardRt;
        private RectTransform _sidePanelRt;
        private Coroutine _lobbyFlyInCoroutine;

        // HUD Controls
        private Image _hpFill;
        private Image _shieldFill;
        private Image _overshieldFill;
        private Text _hpText;
        private Text _shieldText;
        private Text _aliveText;
        private Text _killsText;
        private Text _zoneTimerText;
        private Text _interactPromptText;
        private GameObject _interactPromptBox;
        private Image _actionBarFill;
        private Text _actionBarText;
        private GameObject _actionBarRoot;
        private Text _killFeedText;
        private MinimapRenderer _minimap;

        // Combat Feedback UI
        private Image _damageVignetteImg;
        private Color _vignetteColor = new Color(0.88f, 0.10f, 0.10f, 0f);
        private float _vignetteAlpha;
        private Image _vitalsBgImg;
        private float _vitalsFlashTimer;
        private Image _hitmarkerImg;
        private float _hitmarkerTimer;
        private float _hitmarkerDuration = 0.18f;
        private Color _hitmarkerColor = Color.white;
        private float _hitmarkerBaseScale = 1.25f;

        // Drop-In Transition UI
        private Image _dropFadeCurtain;
        private GameObject _dropBannerRoot;
        private Text _dropTitleText;
        private Text _dropAltitudeText;
        private Coroutine _dropFadeOutCoroutine;

        // Hotbar Slots
        private readonly Image[] _slotBg = new Image[InventorySystem.SlotCount];
        private readonly Image[] _slotRarityBar = new Image[InventorySystem.SlotCount];
        private readonly Image[] _slotRarityAura = new Image[InventorySystem.SlotCount];
        private readonly Outline[] _slotOutline = new Outline[InventorySystem.SlotCount];
        private readonly Image[] _slotIcon = new Image[InventorySystem.SlotCount];
        private readonly Text[] _slotAmmoText = new Text[InventorySystem.SlotCount];
        private readonly Text[] _slotNameText = new Text[InventorySystem.SlotCount];

        // Inventory Overlay
        private readonly Image[] _invSlotBg = new Image[InventorySystem.SlotCount];
        private readonly Image[] _invSlotIcon = new Image[InventorySystem.SlotCount];
        private readonly Text[] _invSlotLabel = new Text[InventorySystem.SlotCount];
        private Text _invAmmoSummaryText;
        private Text _invWeaponStatsText;
        private int _selectedSwapIndex = -1;

        // End Screen
        private Text _endTitleText;
        private Text _endSubtitleText;
        private Text _endStatsText;
        private Image _endBannerImg;

        private readonly List<string> _killFeedLines = new List<string>();
        private CharacterEntity _boundPlayer;

        public MinimapRenderer Minimap => _minimap;

        public void Initialize()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
            BuildLobbyScreen();
            BuildHud();
            BuildInventoryPanel();
            BuildEndScreen();

            ShowLobby();
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCanvas()
        {
            GameObject cObj = new GameObject("CircleRoyaleCanvas");
            cObj.transform.SetParent(transform);
            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            cObj.AddComponent<GraphicRaycaster>();
        }

        // =====================================================================
        // SIMPLE, HUMAN-FEELING LOBBY SCREEN
        // =====================================================================
        private void BuildLobbyScreen()
        {
            _lobbyPanel = CreatePanel("LobbyPanel", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.05f, 0.07f, 0.10f, 0.42f));

            _selectedDifficulty = (BotDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("CR_Difficulty", (int)BotDifficulty.Normal), 0, 5);
            int savedTeam = PlayerPrefs.GetInt("CR_TeamMode", 1);
            _selectedTeamMode = savedTeam == 4 ? TeamMode.Squad : (savedTeam == 2 ? TeamMode.Duo : TeamMode.Solo);

            // Center Card with subtle top accent bar
            GameObject card = CreateBox("LobbyCard", _lobbyPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110f, 0f), new Vector2(540f, 610f), new Color(0.15f, 0.17f, 0.21f, 1f));
            _lobbyCardRt = card.GetComponent<RectTransform>();
            CreateBox("CardTopAccent", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(540f, 6f), new Color(0.88f, 0.62f, 0.16f, 1f));

            CreateText("Title", card.transform, new Vector2(0, 246), new Vector2(480, 66), "SIMPLE ROYALE", 44, FontStyle.Bold, new Color(0.96f, 0.97f, 0.99f), TextAnchor.MiddleCenter);
            CreateText("Sub", card.transform, new Vector2(0, 200), new Vector2(460, 28), "Top-Down Battle Royale  •  Solo, Duo & Squad", 17, FontStyle.Normal, new Color(0.66f, 0.72f, 0.80f), TextAnchor.MiddleCenter);

            // Player Name Label & Input
            CreateText("NameLbl", card.transform, new Vector2(-110, 146), new Vector2(220, 26), "Dein Spielername:", 16, FontStyle.Bold, new Color(0.80f, 0.82f, 0.86f), TextAnchor.MiddleLeft);
            _nameInput = CreateInputField("NameInput", card.transform, new Vector2(0, 108), new Vector2(440, 44), PlayerPrefs.GetString("CR_PlayerName", "Spieler_1"));

            // Bot Difficulty Selector (2 rows x 3 buttons)
            CreateText("DiffLbl", card.transform, new Vector2(-110, 62), new Vector2(220, 24), "Bot-Schwierigkeit:", 16, FontStyle.Bold, new Color(0.80f, 0.82f, 0.86f), TextAnchor.MiddleLeft);
            string[] diffNames = { "Entspannt", "Normal", "Schwitzer", "Pro", "Mixed", "Ranked" };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int col = i % 3;
                int row = i / 3;
                float bx = (col - 1) * 149f;
                float by = row == 0 ? 30f : -6f;
                var btn = CreateButton($"Diff_{i}", card.transform, new Vector2(bx, by), new Vector2(141, 31), diffNames[i], 14, new Color(0.22f, 0.25f, 0.30f), Color.white, () =>
                {
                    _selectedDifficulty = (BotDifficulty)idx;
                    PlayerPrefs.SetInt("CR_Difficulty", idx);
                    PlayerPrefs.Save();
                    RefreshDifficultyButtons();
                });
                _diffBtnImgs[i] = btn.GetComponent<Image>();
            }
            _diffDescText = CreateText("DiffDesc", card.transform, new Vector2(0, -34), new Vector2(440, 22), "", 12, FontStyle.Normal, new Color(0.68f, 0.72f, 0.78f), TextAnchor.MiddleCenter);
            RefreshDifficultyButtons();

            // Team Mode Selector (Solo / Duo / Squad)
            string[] teamLabels = { "Solo (1er)", "Duo (2er)", "Squad (4er)" };
            TeamMode[] teamModes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Squad };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float bx = (i - 1) * 149f;
                var tBtn = CreateButton($"Team_{i}", card.transform, new Vector2(bx, -68), new Vector2(141, 32), teamLabels[i], 14, new Color(0.22f, 0.25f, 0.30f), Color.white, () =>
                {
                    _selectedTeamMode = teamModes[idx];
                    PlayerPrefs.SetInt("CR_TeamMode", (int)_selectedTeamMode);
                    PlayerPrefs.Save();
                    RefreshTeamButtons();
                });
                _teamBtnImgs[i] = tBtn.GetComponent<Image>();
            }
            RefreshTeamButtons();

            // Right-Side Panel: 2 Tabs (Stats / Ranked)
            GameObject sidePanel = CreateBox("SideStatsRankedPanel", _lobbyPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(335f, 0f), new Vector2(300f, 440f), new Color(0.15f, 0.17f, 0.21f, 1f));
            _sidePanelRt = sidePanel.GetComponent<RectTransform>();
            var tabStatsBtn = CreateButton("TabStatsBtn", sidePanel.transform, new Vector2(-72f, 192f), new Vector2(134f, 34f), "Stats", 15, new Color(0.28f, 0.56f, 0.86f), Color.white, () => SwitchSideTab(0));
            var tabRankedBtn = CreateButton("TabRankedBtn", sidePanel.transform, new Vector2(72f, 192f), new Vector2(134f, 34f), "Ranked", 15, new Color(0.22f, 0.25f, 0.30f), Color.white, () => SwitchSideTab(1));
            _statsTabBtnImg = tabStatsBtn.GetComponent<Image>();
            _rankedTabBtnImg = tabRankedBtn.GetComponent<Image>();

            _statsTabContent = CreateBox("StatsTabContent", sidePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(272f, 360f), new Color(0.12f, 0.14f, 0.17f, 1f));
            CreateText("StatsHeader", _statsTabContent.transform, new Vector2(0f, 145f), new Vector2(250f, 30f), "KARRIERE-STATS", 18, FontStyle.Bold, new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleCenter);
            _careerStatsText = CreateText("CareerText", _statsTabContent.transform, new Vector2(0f, 10f), new Vector2(250f, 220f), "", 16, FontStyle.Normal, new Color(0.84f, 0.87f, 0.90f), TextAnchor.UpperCenter);

            _rankedTabContent = CreateBox("RankedTabContent", sidePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(272f, 360f), new Color(0.12f, 0.14f, 0.17f, 1f));
            CreateText("RankedHeader", _rankedTabContent.transform, new Vector2(0f, 145f), new Vector2(250f, 30f), "RANKED FORTSCHRITT", 17, FontStyle.Bold, new Color(0.95f, 0.82f, 0.35f), TextAnchor.MiddleCenter);
            _rankedTierText = CreateText("RankedTier", _rankedTabContent.transform, new Vector2(0f, 96f), new Vector2(250f, 38f), "Holz", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _rankedPointsText = CreateText("RankedPts", _rankedTabContent.transform, new Vector2(0f, 60f), new Vector2(250f, 24f), "0 / 100 Punkte", 15, FontStyle.Bold, new Color(0.86f, 0.88f, 0.92f), TextAnchor.MiddleCenter);
            GameObject rBarBg = CreateBox("RankedBarBg", _rankedTabContent.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 32f), new Vector2(232f, 16f), new Color(0.06f, 0.08f, 0.10f, 1f));
            _rankedProgressFill = CreateFillBar(rBarBg.transform, new Color(0.96f, 0.76f, 0.22f));
            _rankedDetailsText = CreateText("RankedDetails", _rankedTabContent.transform, new Vector2(0f, -72f), new Vector2(248f, 175f), "", 13, FontStyle.Normal, new Color(0.78f, 0.82f, 0.86f), TextAnchor.UpperCenter);
            _rankedTabContent.SetActive(false);

            RefreshCareerStats();
            RefreshRankedPanel();

            // Primary Start Button
            CreateButton("PlayBtn", card.transform, new Vector2(0, -148), new Vector2(440, 56), "SPIEL STARTEN", 24, new Color(0.88f, 0.62f, 0.16f), new Color(0.10f, 0.10f, 0.12f), () =>
            {
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                PlayerPrefs.SetString("CR_PlayerName", pname);
                PlayerPrefs.Save();
                GameManager.Instance.StartMatch(pname, _selectedDifficulty, _selectedTeamMode);
            });

            // Secondary Guide Button
            CreateButton("GuideBtn", card.transform, new Vector2(0, -228), new Vector2(440, 42), "Steuerung & Waffenkategorien", 17, new Color(0.24f, 0.27f, 0.32f), new Color(0.90f, 0.92f, 0.95f), () =>
            {
                _guidePanel.SetActive(!_guidePanel.activeSelf);
            });

            // Simple Guide Popover
            _guidePanel = CreateBox("GuidePanel", _lobbyPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(720, 540), new Color(0.14f, 0.16f, 0.19f, 0.98f));
            CreateText("GuideTitle", _guidePanel.transform, new Vector2(0, 225), new Vector2(660, 42), "Steuerung & Spielregeln", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            string info =
                "STEUERUNG\n" +
                "• WASD: Bewegen   |   Shift: Sprinten   |   Maus: Zielen & Schießen\n" +
                "• E: Kisten öffnen & Waffen/Heilung aufheben (Munition automatisch)\n" +
                "• 1 - 5 / Mausrad: Slot wechseln   |   R: Nachladen   |   G: Wegwerfen\n" +
                "• TAB oder I: Verwaltungsinventar öffnen (Slots tauschen & Stats prüfen)\n\n" +
                "WAFFENKATEGORIEN (17 Klassen & Spezialwaffen)\n" +
                "Pistolen, Schwere Pistolen, Autopistolen, SMGs, Sturmgewehre, MGs, Miniguns,\n" +
                "Einzelschussgewehre, DMRs, Scharfschützen, Schrotflinten, Flammenwerfer,\n" +
                "Granatenwerfer, Raketenwerfer, Granaten, Schilde & Start-Nahkampf.\n" +
                "• Spezial-Effekte: Brand, Kettenblitz, Rail-Durchschlag, Querschläger, Frost & Vampir!\n\n" +
                "REGELN & SELTENHEITEN\n" +
                "• Seltenheiten: Grau < Blau < Grün < Gelb < Rot < Lila < Gold\n" +
                "• Start: 100 Leben / 0 Schild (Verbände, Tränke, Goldener Kelch 100/100, Overshield-Stim)\n" +
                "• Karte & Sturm: Erste 30s zonenfrei — danach zieht die Zone über Städte, Dörfer & Camps\n" +
                "• Line-of-Sight Fog & Radar: Schüsse in der Nähe pingen kurz auf der Minimap.";
            CreateText("GuideBody", _guidePanel.transform, new Vector2(0, 5), new Vector2(660, 380), info, 15, FontStyle.Normal, new Color(0.84f, 0.87f, 0.91f), TextAnchor.UpperLeft);
            CreateButton("CloseGuide", _guidePanel.transform, new Vector2(0, -215), new Vector2(220, 46), "Schließen", 18, new Color(0.30f, 0.34f, 0.40f), Color.white, () => _guidePanel.SetActive(false));
            _guidePanel.SetActive(false);
        }

        private void RefreshTeamButtons()
        {
            TeamMode[] modes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Squad };
            for (int i = 0; i < 3; i++)
            {
                if (_teamBtnImgs[i] == null) continue;
                bool active = _selectedTeamMode == modes[i];
                _teamBtnImgs[i].color = active ? new Color(0.18f, 0.62f, 0.54f) : new Color(0.22f, 0.25f, 0.30f);
            }
        }

        private void SwitchSideTab(int tabIndex)
        {
            bool showStats = tabIndex == 0;
            if (_statsTabContent != null) _statsTabContent.SetActive(showStats);
            if (_rankedTabContent != null) _rankedTabContent.SetActive(!showStats);
            if (_statsTabBtnImg != null) _statsTabBtnImg.color = showStats ? new Color(0.28f, 0.56f, 0.86f) : new Color(0.22f, 0.25f, 0.30f);
            if (_rankedTabBtnImg != null) _rankedTabBtnImg.color = !showStats ? new Color(0.86f, 0.52f, 0.18f) : new Color(0.22f, 0.25f, 0.30f);
        }

        private void RefreshRankedPanel()
        {
            if (_rankedTierText == null) return;
            var tier = RankedSystem.CurrentTier;
            var data = RankedSystem.Data;
            Color col = RankedSystem.GetTierColor(tier);
            _rankedTierText.text = RankedSystem.GetTierDisplayName(tier).ToUpper();
            _rankedTierText.color = col;
            _rankedPointsText.text = $"{data.points} / 100 Punkte";
            if (_rankedProgressFill != null)
            {
                _rankedProgressFill.fillAmount = Mathf.Clamp01(data.points / 100f);
                _rankedProgressFill.color = col;
            }
            if (_rankedDetailsText != null)
            {
                _rankedDetailsText.text =
                    $"Ranked-Matches: {data.rankedMatches}\n" +
                    $"Ranked-Siege: {data.rankedWins}\n" +
                    $"Ranked-Kills: {data.rankedKills}\n\n" +
                    "Punkte-Regeln:\n" +
                    "• Kill: +2   • Überleben: +5\n" +
                    "• Win: +10   • Tod: -15 bis -20";
            }
        }

        private void RefreshDifficultyButtons()
        {
            for (int i = 0; i < 6; i++)
            {
                if (_diffBtnImgs[i] == null) continue;
                bool active = (int)_selectedDifficulty == i;
                Color activeCol = i == (int)BotDifficulty.Pro
                    ? new Color(0.86f, 0.30f, 0.22f)
                    : (i == (int)BotDifficulty.Ranked ? new Color(0.88f, 0.54f, 0.18f) : new Color(0.28f, 0.56f, 0.86f));
                _diffBtnImgs[i].color = active ? activeCol : new Color(0.22f, 0.25f, 0.30f);
            }
            if (_diffDescText != null)
            {
                _diffDescText.text = _selectedDifficulty switch
                {
                    BotDifficulty.Entspannt => "Entspannt: Gemütliche Bots (Fortnite-Bot Niveau)",
                    BotDifficulty.Normal => "Normal: Ausgewogene Gegner wie durchschnittliche Spieler",
                    BotDifficulty.Schwitzer => "Schwitzer: Schnelle Reaktion & Taktik (ohne Aimbot)",
                    BotDifficulty.Pro => "Pro: E-Sport-Niveau — Vorhalten, Cover-Peeking & Jiggle-Strafe",
                    BotDifficulty.Mixed => "Mixed: Gemischte KI-Stärken von Entspannt bis Pro",
                    BotDifficulty.Ranked => $"Ranked ({RankedSystem.GetTierDisplayName(RankedSystem.CurrentTier)}): KI skaliert mit deinem Rang",
                    _ => ""
                };
            }
        }

        // =====================================================================
        // IN-GAME HUD & MINIMAP
        // =====================================================================
        private void BuildHud()
        {
            _hudPanel = CreatePanel("HudPanel", _canvas.transform, Vector2.zero, Vector2.one, Color.clear);
            _hudPanel.GetComponent<Image>().raycastTarget = false;

            // Fullscreen Damage Vignette Overlay (underneath HUD panels)
            GameObject vigObj = CreatePanel("DamageVignette", _hudPanel.transform, Vector2.zero, Vector2.one, new Color(0.88f, 0.10f, 0.10f, 0f));
            _damageVignetteImg = vigObj.GetComponent<Image>();
            _damageVignetteImg.sprite = ProceduralAssetFactory.VignetteSprite;
            _damageVignetteImg.raycastTarget = false;

            // Dynamic Hitmarker X-Reticle
            GameObject hmObj = new GameObject("Hitmarker");
            hmObj.transform.SetParent(_hudPanel.transform, false);
            var hmRt = hmObj.AddComponent<RectTransform>();
            hmRt.sizeDelta = new Vector2(36, 36);
            _hitmarkerImg = hmObj.AddComponent<Image>();
            _hitmarkerImg.sprite = ProceduralAssetFactory.HitmarkerSprite;
            _hitmarkerImg.color = new Color(1f, 1f, 1f, 0f);
            _hitmarkerImg.raycastTarget = false;
            _hitmarkerImg.enabled = false;

            // Top-Right: Minimap + Alive + Zone Timer
            GameObject mapFrame = CreateBox("MinimapFrame", _hudPanel.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -120), new Vector2(204, 204), new Color(0.10f, 0.12f, 0.15f, 0.92f));
            GameObject mapRawObj = new GameObject("MinimapRaw");
            mapRawObj.transform.SetParent(mapFrame.transform, false);
            var rawRt = mapRawObj.AddComponent<RectTransform>();
            rawRt.sizeDelta = new Vector2(192, 192);
            var rawImg = mapRawObj.AddComponent<RawImage>();
            _minimap = gameObject.AddComponent<MinimapRenderer>();
            _minimap.Initialize(rawImg, _font);

            GameObject infoStrip = CreateBox("ZoneInfoBox", _hudPanel.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -252), new Vector2(204, 52), new Color(0.10f, 0.12f, 0.15f, 0.86f));
            _zoneTimerText = CreateText("ZoneTimer", infoStrip.transform, new Vector2(0, 10), new Vector2(192, 24), "Phase 1 • 0:25", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _aliveText = CreateText("AliveTxt", infoStrip.transform, new Vector2(-46, -12), new Vector2(96, 22), "50 Übrig", 14, FontStyle.Bold, new Color(0.95f, 0.84f, 0.32f), TextAnchor.MiddleLeft);
            _killsText = CreateText("KillsTxt", infoStrip.transform, new Vector2(46, -12), new Vector2(96, 22), "0 Kills", 14, FontStyle.Bold, new Color(0.90f, 0.92f, 0.95f), TextAnchor.MiddleRight);

            // Top-Left: Kill Feed
            _killFeedText = CreateText("KillFeed", _hudPanel.transform, new Vector2(0, 0), new Vector2(420, 120), "", 14, FontStyle.Normal, new Color(0.95f, 0.95f, 0.95f, 0.9f), TextAnchor.UpperLeft);
            var kfRt = _killFeedText.GetComponent<RectTransform>();
            kfRt.anchorMin = new Vector2(0, 1);
            kfRt.anchorMax = new Vector2(0, 1);
            kfRt.anchoredPosition = new Vector2(230, -78);

            // Center-Bottom: [E] Prompt & Action Cast Bar
            _interactPromptBox = CreateBox("InteractPrompt", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 210), new Vector2(380, 40), new Color(0.10f, 0.12f, 0.15f, 0.90f));
            _interactPromptText = CreateText("PromptTxt", _interactPromptBox.transform, Vector2.zero, new Vector2(360, 34), "[E] Kiste öffnen", 17, FontStyle.Bold, new Color(1f, 0.88f, 0.35f), TextAnchor.MiddleCenter);
            _interactPromptBox.SetActive(false);

            _actionBarRoot = CreateBox("ActionBar", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 165), new Vector2(260, 26), new Color(0.10f, 0.12f, 0.15f, 0.92f));
            _actionBarFill = CreateFillBar(_actionBarRoot.transform, new Color(0.95f, 0.80f, 0.25f));
            _actionBarText = CreateText("ActionTxt", _actionBarRoot.transform, Vector2.zero, new Vector2(250, 24), "Nachladen...", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _actionBarRoot.SetActive(false);

            // Bottom-Center: Overshield, Shield & Health Bars
            GameObject vitals = CreateBox("Vitals", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 121), new Vector2(460, 56), new Color(0.10f, 0.12f, 0.15f, 0.90f));
            _vitalsBgImg = vitals.GetComponent<Image>();

            GameObject overBg = CreateBox("OvershieldBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(440, 5), new Color(0.06f, 0.08f, 0.11f, 0.95f));
            _overshieldFill = CreateFillBar(overBg.transform, new Color(0.86f, 0.42f, 1.00f, 1f));
            _overshieldFill.fillAmount = 0f;

            GameObject shieldBg = CreateBox("ShieldBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 7), new Vector2(440, 14), new Color(0.06f, 0.08f, 0.11f, 1f));
            _shieldFill = CreateFillBar(shieldBg.transform, new Color(0.22f, 0.62f, 0.96f));
            _shieldText = CreateText("ShieldVal", shieldBg.transform, Vector2.zero, new Vector2(430, 16), "0 / 100", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            GameObject hpBg = CreateBox("HpBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -13), new Vector2(440, 18), new Color(0.06f, 0.08f, 0.11f, 1f));
            _hpFill = CreateFillBar(hpBg.transform, new Color(0.24f, 0.78f, 0.34f));
            _hpText = CreateText("HpVal", hpBg.transform, Vector2.zero, new Vector2(430, 18), "100 / 100", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Bottom-Center: 5-Slot Hotbar
            GameObject hotbar = CreateBox("Hotbar", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(465, 80), Color.clear);
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                float x = (i - 2) * 92f;
                GameObject slotGo = CreateBox($"Slot_{i}", hotbar.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(84, 76), new Color(0.12f, 0.14f, 0.18f, 0.90f));
                _slotBg[i] = slotGo.GetComponent<Image>();
                var slotOutline = slotGo.AddComponent<Outline>();
                slotOutline.effectColor = new Color(0.25f, 0.28f, 0.34f, 0.65f);
                slotOutline.effectDistance = new Vector2(2f, 2f);
                _slotOutline[i] = slotOutline;

                GameObject auraGo = CreateBox("RarityAura", slotGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(72, 54), Color.clear);
                _slotRarityAura[i] = auraGo.GetComponent<Image>();
                _slotRarityAura[i].sprite = ProceduralAssetFactory.SoftGlowSprite;
                _slotRarityAura[i].raycastTarget = false;

                GameObject bar = CreateBox("Rarity", slotGo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(80, 5), Color.clear);
                _slotRarityBar[i] = bar.GetComponent<Image>();

                GameObject iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(slotGo.transform, false);
                var iconRt = iconGo.AddComponent<RectTransform>();
                iconRt.sizeDelta = new Vector2(62, 34);
                iconRt.anchoredPosition = new Vector2(0, 4);
                _slotIcon[i] = iconGo.AddComponent<Image>();
                _slotIcon[i].preserveAspect = true;
                _slotIcon[i].enabled = false;

                CreateText($"Key_{i}", slotGo.transform, new Vector2(-28, 25), new Vector2(20, 18), (i + 1).ToString(), 12, FontStyle.Bold, new Color(0.7f, 0.74f, 0.78f), TextAnchor.MiddleLeft);
                _slotAmmoText[i] = CreateText($"Ammo_{i}", slotGo.transform, new Vector2(14, 24), new Vector2(48, 18), "", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleRight);
                _slotNameText[i] = CreateText($"Name_{i}", slotGo.transform, new Vector2(0, -21), new Vector2(78, 20), "", 10, FontStyle.Normal, new Color(0.88f, 0.90f, 0.92f), TextAnchor.MiddleCenter);
            }
        }

        // =====================================================================
        // 5-SLOT INVENTORY MANAGEMENT OVERLAY (TAB / I)
        // =====================================================================
        private void BuildInventoryPanel()
        {
            _inventoryPanel = CreateBox("InventoryPanel", _canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 380), new Color(0.12f, 0.14f, 0.18f, 0.96f));
            CreateText("InvTitle", _inventoryPanel.transform, new Vector2(0, 155), new Vector2(640, 36), "INVENTAR VERWALTUNG (TAB zum Schließen)", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            CreateText("InvHint", _inventoryPanel.transform, new Vector2(0, 126), new Vector2(640, 24), "Klicke auf zwei Slots um sie zu tauschen", 14, FontStyle.Normal, new Color(0.72f, 0.76f, 0.82f), TextAnchor.MiddleCenter);

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                int slotIdx = i;
                float x = (i - 2) * 126f;
                GameObject sBox = CreateBox($"InvSlot_{i}", _inventoryPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 42), new Vector2(114, 114), new Color(0.18f, 0.21f, 0.26f, 1f));
                _invSlotBg[i] = sBox.GetComponent<Image>();

                var btn = sBox.AddComponent<Button>();
                btn.onClick.AddListener(() => OnInventorySlotClicked(slotIdx));

                GameObject ic = new GameObject("Icon");
                ic.transform.SetParent(sBox.transform, false);
                var rt = ic.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(76, 44);
                rt.anchoredPosition = new Vector2(0, 10);
                _invSlotIcon[i] = ic.AddComponent<Image>();
                _invSlotIcon[i].preserveAspect = true;
                _invSlotIcon[i].enabled = false;

                _invSlotLabel[i] = CreateText($"InvLbl_{i}", sBox.transform, new Vector2(0, -34), new Vector2(106, 36), "Leer", 12, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);

                CreateButton($"DropBtn_{i}", _inventoryPanel.transform, new Vector2(x, -30), new Vector2(104, 28), "Ablegen", 13, new Color(0.45f, 0.22f, 0.22f), Color.white, () =>
                {
                    if (_boundPlayer != null)
                    {
                        _boundPlayer.Inventory.DropSlot(slotIdx, _boundPlayer.transform.position);
                        _selectedSwapIndex = -1;
                        RefreshInventoryModal();
                    }
                });
            }

            _invAmmoSummaryText = CreateText("AmmoSummary", _inventoryPanel.transform, new Vector2(-150, -112), new Vector2(320, 90), "", 15, FontStyle.Normal, new Color(0.85f, 0.88f, 0.92f), TextAnchor.MiddleLeft);
            _invWeaponStatsText = CreateText("StatsSummary", _inventoryPanel.transform, new Vector2(150, -112), new Vector2(320, 90), "", 15, FontStyle.Normal, new Color(0.85f, 0.88f, 0.92f), TextAnchor.MiddleLeft);
            _inventoryPanel.SetActive(false);
        }

        private void OnInventorySlotClicked(int idx)
        {
            if (_boundPlayer == null) return;
            if (_selectedSwapIndex < 0)
            {
                _selectedSwapIndex = idx;
            }
            else
            {
                _boundPlayer.Inventory.SwapSlots(_selectedSwapIndex, idx);
                _selectedSwapIndex = -1;
            }
            RefreshInventoryModal();
        }

        // =====================================================================
        // VICTORY / ELIMINATION END SCREEN
        // =====================================================================
        private void BuildEndScreen()
        {
            _endPanel = CreatePanel("EndPanel", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.06f, 0.08f, 0.11f, 0.82f));
            GameObject card = CreateBox("EndCard", _endPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 390), new Color(0.15f, 0.17f, 0.21f, 1f));

            GameObject banner = CreateBox("Banner", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -48), new Vector2(520, 96), new Color(0.88f, 0.64f, 0.16f));
            _endBannerImg = banner.GetComponent<Image>();
            _endTitleText = CreateText("EndTitle", banner.transform, Vector2.zero, new Vector2(490, 80), "VICTORY ROYALE!", 38, FontStyle.Bold, new Color(0.1f, 0.1f, 0.12f), TextAnchor.MiddleCenter);

            _endSubtitleText = CreateText("EndSub", card.transform, new Vector2(0, 50), new Vector2(460, 42), "", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _endStatsText = CreateText("EndStats", card.transform, new Vector2(0, -30), new Vector2(460, 96), "", 18, FontStyle.Normal, new Color(0.84f, 0.87f, 0.90f), TextAnchor.MiddleCenter);

            CreateButton("BackLobbyBtn", card.transform, new Vector2(0, -135), new Vector2(320, 56), "ZURÜCK ZUR LOBBY", 20, new Color(0.88f, 0.64f, 0.16f), new Color(0.10f, 0.10f, 0.12f), () =>
            {
                GameManager.Instance.ReturnToLobby();
            });
        }

        // =====================================================================
        // STATE TRANSITIONS & LIVE UPDATES
        // =====================================================================
        public void ShowLobby()
        {
            _lobbyPanel.SetActive(true);
            _guidePanel.SetActive(false);
            _hudPanel.SetActive(false);
            _inventoryPanel.SetActive(false);
            _endPanel.SetActive(false);
            if (_dropBannerRoot != null) _dropBannerRoot.SetActive(false);
            if (_dropFadeCurtain != null) _dropFadeCurtain.gameObject.SetActive(false);
            _killFeedLines.Clear();
            RefreshCareerStats();
            RefreshRankedPanel();
            if (_lobbyFlyInCoroutine != null) StopCoroutine(_lobbyFlyInCoroutine);
            _lobbyFlyInCoroutine = StartCoroutine(LobbyFlyInRoutine());
        }

        private System.Collections.IEnumerator LobbyFlyInRoutine()
        {
            if (_lobbyCardRt == null || _sidePanelRt == null) yield break;
            Vector2 cardEnd = new Vector2(-110f, 0f);
            Vector2 cardStart = new Vector2(-110f, -680f);
            Vector2 sideEnd = new Vector2(335f, 0f);
            Vector2 sideStart = new Vector2(920f, 0f);

            float elapsed = 0f;
            const float dur = 0.45f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                _lobbyCardRt.anchoredPosition = Vector2.Lerp(cardStart, cardEnd, ease);
                _sidePanelRt.anchoredPosition = Vector2.Lerp(sideStart, sideEnd, ease);
                yield return null;
            }
            _lobbyCardRt.anchoredPosition = cardEnd;
            _sidePanelRt.anchoredPosition = sideEnd;
            _lobbyFlyInCoroutine = null;
        }

        public void ShowDropTransition(string zoneName)
        {
            if (_dropFadeOutCoroutine != null)
            {
                StopCoroutine(_dropFadeOutCoroutine);
                _dropFadeOutCoroutine = null;
            }

            if (_dropFadeCurtain == null)
            {
                GameObject curtainObj = CreatePanel("DropFadeCurtain", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.06f, 1f));
                _dropFadeCurtain = curtainObj.GetComponent<Image>();
                _dropFadeCurtain.raycastTarget = false;
            }
            _dropFadeCurtain.gameObject.SetActive(true);
            _dropFadeCurtain.color = new Color(0.03f, 0.04f, 0.06f, 0.95f);

            if (_dropBannerRoot == null)
            {
                _dropBannerRoot = CreateBox("DropBanner", _canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 185f), new Vector2(460f, 76f), new Color(0.07f, 0.09f, 0.13f, 0.86f));
                _dropTitleText = CreateText("DropTitle", _dropBannerRoot.transform, new Vector2(0f, 13f), new Vector2(440f, 34f), "", 21, FontStyle.Bold, new Color(0.38f, 0.86f, 1f), TextAnchor.MiddleCenter);
                _dropAltitudeText = CreateText("DropAlt", _dropBannerRoot.transform, new Vector2(0f, -17f), new Vector2(440f, 24f), "", 14, FontStyle.Bold, new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleCenter);
            }

            _dropBannerRoot.SetActive(true);
            _dropTitleText.text = $"ABSPRUNG: {zoneName.ToUpper()}";
            _dropAltitudeText.text = "HÖHE: 1.200 m";
        }

        public void UpdateDropTransition(float progress, int altitudeMeters)
        {
            if (_dropFadeCurtain != null)
            {
                float alpha = progress < 0.22f ? Mathf.Lerp(0.95f, 0f, progress / 0.22f) : 0f;
                _dropFadeCurtain.color = new Color(0.03f, 0.04f, 0.06f, alpha);
                if (alpha <= 0.01f && _dropFadeCurtain.gameObject.activeSelf)
                    _dropFadeCurtain.gameObject.SetActive(false);
            }
            if (_dropAltitudeText != null)
            {
                _dropAltitudeText.text = $"HÖHE: {altitudeMeters} m  —  ZIELANFLUG";
            }
        }

        public void FinishDropTransition()
        {
            if (_dropFadeCurtain != null) _dropFadeCurtain.gameObject.SetActive(false);
            if (_dropTitleText != null) _dropTitleText.text = "GELANDET!";
            if (_dropAltitudeText != null) _dropAltitudeText.text = "FINDE WAFFEN & ÜBERLEBE";
            if (_dropBannerRoot != null)
                _dropFadeOutCoroutine = StartCoroutine(HideDropBannerDelayed(1.25f));
        }

        private System.Collections.IEnumerator HideDropBannerDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_dropBannerRoot != null) _dropBannerRoot.SetActive(false);
            _dropFadeOutCoroutine = null;
        }

        public void ShowGameplay(CharacterEntity player)
        {
            _boundPlayer = player;
            _lobbyPanel.SetActive(false);
            _hudPanel.SetActive(true);
            _inventoryPanel.SetActive(false);
            _endPanel.SetActive(false);
            _killFeedLines.Clear();
            _killFeedText.text = "";
            _vignetteAlpha = 0f;
            _vitalsFlashTimer = 0f;
            _hitmarkerTimer = 0f;
            if (_damageVignetteImg != null) _damageVignetteImg.color = new Color(0.88f, 0.10f, 0.10f, 0f);
            if (_hitmarkerImg != null) _hitmarkerImg.enabled = false;
            if (_overshieldFill != null) _overshieldFill.fillAmount = 0f;
            if (_boundPlayer != null)
            {
                _boundPlayer.Inventory.OnInventoryChanged += RefreshHotbar;
                RefreshHotbar();
            }
        }

        public void ShowEndScreen(bool victory, int placement, string killerName, int kills, float dmgDealt, float survivalSeconds)
        {
            _hudPanel.SetActive(false);
            _inventoryPanel.SetActive(false);
            _endPanel.SetActive(true);

            if (victory)
            {
                _endBannerImg.color = new Color(0.92f, 0.68f, 0.16f);
                _endTitleText.text = "VICTORY ROYALE!";
                _endTitleText.color = new Color(0.10f, 0.10f, 0.12f);
                _endSubtitleText.text = "Platz #1 von 50  —  Du hast die Zone dominiert!";
                SoundLibrary.Play2D("victory", 0.7f, 0.0f);
            }
            else
            {
                _endBannerImg.color = new Color(0.68f, 0.22f, 0.24f);
                _endTitleText.text = $"PLATZ #{placement}";
                _endTitleText.color = Color.white;
                _endSubtitleText.text = string.IsNullOrEmpty(killerName) ? "Im Sturm eliminiert" : $"Eliminiert von {killerName}";
                SoundLibrary.Play2D("defeat", 0.65f, 0.0f);
            }

            int mins = Mathf.FloorToInt(survivalSeconds / 60f);
            int secs = Mathf.FloorToInt(survivalSeconds % 60f);
            _endStatsText.text = $"Eliminierungen: {kills}\nAusgeteilter Schaden: {Mathf.RoundToInt(dmgDealt)}\nÜberlebenszeit: {mins:00}:{secs:00}";
        }

        public void TriggerPlayerDamageFeedback(float damageAmount, bool isStorm, bool hitShield)
        {
            float strength = isStorm ? 0.36f : Mathf.Clamp(0.28f + damageAmount * 0.012f, 0.32f, 0.78f);
            _vignetteAlpha = Mathf.Max(_vignetteAlpha, strength);
            _vignetteColor = isStorm
                ? new Color(0.68f, 0.18f, 0.92f)
                : (hitShield ? new Color(0.25f, 0.62f, 0.98f) : new Color(0.90f, 0.10f, 0.12f));
            _vitalsFlashTimer = 0.22f;
        }

        public void TriggerHitmarker(bool hitShield, bool shieldBreak, bool isKill)
        {
            _hitmarkerDuration = isKill ? 0.26f : 0.17f;
            _hitmarkerTimer = _hitmarkerDuration;
            _hitmarkerBaseScale = isKill ? 1.65f : (shieldBreak ? 1.48f : 1.25f);
            _hitmarkerColor = isKill
                ? new Color(1f, 0.24f, 0.20f)
                : (shieldBreak ? new Color(0.32f, 0.92f, 1f) : (hitShield ? new Color(0.38f, 0.78f, 1f) : Color.white));
        }

        public void PushKillFeed(string line)
        {
            _killFeedLines.Add(line);
            if (_killFeedLines.Count > 4) _killFeedLines.RemoveAt(0);
            if (_killFeedText != null) _killFeedText.text = string.Join("\n", _killFeedLines);
        }

        private void RefreshCareerStats()
        {
            int wins = PlayerPrefs.GetInt("CR_Wins", 0);
            int kills = PlayerPrefs.GetInt("CR_Kills", 0);
            int matches = PlayerPrefs.GetInt("CR_Matches", 0);
            _careerStatsText.text = $"Karriere:   {wins} Siege   •   {kills} Kills   •   {matches} Matches";
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || _boundPlayer == null)
                return;

            // Update Damage Vignette & Vitals Flash
            if (_damageVignetteImg != null)
            {
                if (_vignetteAlpha > 0.002f)
                {
                    _vignetteAlpha = Mathf.MoveTowards(_vignetteAlpha, 0f, Time.deltaTime * 1.45f);
                    Color vc = _vignetteColor;
                    vc.a = _vignetteAlpha;
                    _damageVignetteImg.color = vc;
                }
                else if (_damageVignetteImg.color.a > 0f)
                {
                    _damageVignetteImg.color = new Color(_vignetteColor.r, _vignetteColor.g, _vignetteColor.b, 0f);
                }
            }

            if (_vitalsBgImg != null)
            {
                if (_vitalsFlashTimer > 0f)
                {
                    _vitalsFlashTimer -= Time.deltaTime;
                    _vitalsBgImg.color = Color.Lerp(new Color(0.10f, 0.12f, 0.15f, 0.90f), new Color(_vignetteColor.r * 0.7f, _vignetteColor.g * 0.4f, _vignetteColor.b * 0.4f, 0.95f), Mathf.Clamp01(_vitalsFlashTimer / 0.22f));
                }
                else
                {
                    _vitalsBgImg.color = new Color(0.10f, 0.12f, 0.15f, 0.90f);
                }
            }

            // Update Cursor Hitmarker
            if (_hitmarkerImg != null)
            {
                if (_hitmarkerTimer > 0f)
                {
                    _hitmarkerTimer -= Time.deltaTime;
                    float t = Mathf.Clamp01(_hitmarkerTimer / _hitmarkerDuration);
                    _hitmarkerImg.enabled = true;
                    _hitmarkerImg.rectTransform.position = InputAdapter.GetMouseScreenPosition();
                    float s = Mathf.Lerp(0.85f, _hitmarkerBaseScale, t);
                    _hitmarkerImg.rectTransform.localScale = new Vector3(s, s, 1f);
                    Color hc = _hitmarkerColor;
                    hc.a = t;
                    _hitmarkerImg.color = hc;
                }
                else if (_hitmarkerImg.enabled)
                {
                    _hitmarkerImg.enabled = false;
                }
            }

            // Vitals (+ Temporary Overshield)
            _hpFill.fillAmount = _boundPlayer.Health / CharacterEntity.MaxHealth;
            _shieldFill.fillAmount = _boundPlayer.Shield / CharacterEntity.MaxShield;
            _hpText.text = $"{Mathf.CeilToInt(_boundPlayer.Health)} / 100";
            if (_boundPlayer.Overshield > 0.1f)
            {
                _overshieldFill.fillAmount = _boundPlayer.Overshield / CharacterEntity.MaxOvershield;
                _shieldText.text = $"{Mathf.CeilToInt(_boundPlayer.Shield)} / 100  (+{Mathf.CeilToInt(_boundPlayer.Overshield)} OV • {Mathf.CeilToInt(_boundPlayer.OvershieldTimeLeft)}s)";
            }
            else
            {
                _overshieldFill.fillAmount = 0f;
                _shieldText.text = $"{Mathf.CeilToInt(_boundPlayer.Shield)} / 100";
            }

            // Alive & Kills
            _aliveText.text = $"{GameManager.Instance.AliveCount} Übrig";
            _killsText.text = $"{_boundPlayer.Kills} Kills";

            // Zone Timer
            var zone = GameManager.Instance.StormZone;
            if (zone != null)
            {
                int t = Mathf.CeilToInt(Mathf.Max(0f, zone.PhaseTimer));
                int m = t / 60;
                int s = t % 60;
                if (!zone.IsZoneRevealed)
                {
                    _zoneTimerText.text = $"Zone erscheint in {m}:{s:00}";
                    _zoneTimerText.color = new Color(0.75f, 0.92f, 1.0f);
                }
                else
                {
                    string verb = zone.IsShrinking ? "Sturm bewegt sich" : "Nächste Zone";
                    _zoneTimerText.text = $"Phase {zone.CurrentPhaseIndex + 1} • {verb} {m}:{s:00}";
                    _zoneTimerText.color = zone.IsShrinking ? new Color(0.88f, 0.55f, 1.0f) : Color.white;
                }
            }

            // Interact Prompt
            var pc = _boundPlayer.GetComponent<PlayerController>();
            if (pc != null)
            {
                bool hasPrompt = !string.IsNullOrEmpty(pc.CurrentInteractPrompt);
                _interactPromptBox.SetActive(hasPrompt);
                if (hasPrompt) _interactPromptText.text = pc.CurrentInteractPrompt;

                if (_inventoryPanel.activeSelf != pc.IsInventoryOpen)
                {
                    _inventoryPanel.SetActive(pc.IsInventoryOpen);
                    _selectedSwapIndex = -1;
                    if (pc.IsInventoryOpen) RefreshInventoryModal();
                }
            }

            // Reload / Heal progress bar
            if (_boundPlayer.IsReloading)
            {
                _actionBarRoot.SetActive(true);
                _actionBarFill.color = new Color(0.95f, 0.78f, 0.22f);
                _actionBarFill.fillAmount = _boundPlayer.ReloadProgress;
                _actionBarText.text = "Nachladen...";
            }
            else if (_boundPlayer.IsHealing)
            {
                _actionBarRoot.SetActive(true);
                _actionBarFill.color = new Color(0.28f, 0.85f, 0.48f);
                _actionBarFill.fillAmount = _boundPlayer.HealProgress;
                _actionBarText.text = $"{_boundPlayer.ActiveHealName}...";
            }
            else
            {
                _actionBarRoot.SetActive(false);
            }
        }

        private void RefreshHotbar()
        {
            if (_boundPlayer == null) return;
            var inv = _boundPlayer.Inventory;

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                bool active = i == inv.activeSlotIndex;
                _slotBg[i].color = active ? new Color(0.24f, 0.28f, 0.35f, 0.98f) : new Color(0.12f, 0.14f, 0.18f, 0.90f);

                var slot = inv.slots[i];
                if (slot.IsEmpty)
                {
                    _slotIcon[i].enabled = false;
                    _slotRarityBar[i].color = Color.clear;
                    _slotRarityAura[i].color = Color.clear;
                    _slotOutline[i].effectColor = active ? new Color(0.85f, 0.90f, 1f, 0.85f) : new Color(0.25f, 0.28f, 0.34f, 0.45f);
                    _slotOutline[i].effectDistance = active ? new Vector2(2.5f, 2.5f) : new Vector2(1.5f, 1.5f);
                    _slotAmmoText[i].text = "";
                    _slotNameText[i].text = "";
                    continue;
                }

                _slotIcon[i].enabled = true;
                Color rarityCol = RarityUtility.GetColor(slot.rarity);
                _slotRarityBar[i].color = rarityCol;
                float auraAlpha = slot.rarity == ItemRarity.Common ? 0.10f : Mathf.Clamp(0.16f + (int)slot.rarity * 0.06f, 0.16f, 0.48f);
                _slotRarityAura[i].color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, auraAlpha);
                _slotOutline[i].effectColor = new Color(rarityCol.r, rarityCol.g, rarityCol.b, active ? 0.98f : 0.72f);
                _slotOutline[i].effectDistance = active ? new Vector2(3f, 3f) : new Vector2(2f, 2f);

                if (slot.itemType == SlotItemType.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                    _slotIcon[i].sprite = def != null ? ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def) : null;
                    _slotIcon[i].color = Color.white;
                    _slotNameText[i].text = def != null ? def.displayName : slot.itemId;
                    if (def != null && def.maxStackCount > 1)
                        _slotAmmoText[i].text = $"x{slot.stackCount}";
                    else if (def != null && def.ammoType != AmmoType.None)
                        _slotAmmoText[i].text = $"{slot.ammoInMag}/{inv.GetAmmoReserve(def.ammoType)}";
                    else
                        _slotAmmoText[i].text = "∞";
                }
                else if (slot.itemType == SlotItemType.Heal)
                {
                    var h = WeaponDatabase.Instance.GetHeal(slot.itemId);
                    _slotIcon[i].sprite = h != null ? ProceduralAssetFactory.GetHealSprite(h.healType) : ProceduralAssetFactory.HealCrossSprite;
                    _slotIcon[i].color = Color.white;
                    _slotNameText[i].text = h != null ? h.displayName : slot.itemId;
                    _slotAmmoText[i].text = $"x{slot.stackCount}";
                }
            }

            if (_inventoryPanel.activeSelf) RefreshInventoryModal();
        }

        private void RefreshInventoryModal()
        {
            if (_boundPlayer == null) return;
            var inv = _boundPlayer.Inventory;

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                _invSlotBg[i].color = (_selectedSwapIndex == i) ? new Color(0.88f, 0.64f, 0.16f, 0.9f) : new Color(0.18f, 0.21f, 0.26f, 1f);
                var s = inv.slots[i];
                if (s.IsEmpty)
                {
                    _invSlotIcon[i].enabled = false;
                    _invSlotLabel[i].text = "Leer";
                    continue;
                }
                _invSlotIcon[i].enabled = true;
                if (s.itemType == SlotItemType.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    _invSlotIcon[i].sprite = def != null ? ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def) : null;
                    _invSlotIcon[i].color = Color.white;
                    _invSlotLabel[i].text = def != null ? $"{def.displayName}\n({RarityUtility.GetGermanName(s.rarity)})" : s.itemId;
                }
                else
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    _invSlotIcon[i].sprite = h != null ? ProceduralAssetFactory.GetHealSprite(h.healType) : ProceduralAssetFactory.HealCrossSprite;
                    _invSlotIcon[i].color = Color.white;
                    _invSlotLabel[i].text = h != null ? $"{h.displayName}\nx{s.stackCount}" : s.itemId;
                }
            }

            _invAmmoSummaryText.text =
                $"MUNITIONSRESERVE\n" +
                $"• Leicht: {inv.GetAmmoReserve(AmmoType.Light)}   • Mittel: {inv.GetAmmoReserve(AmmoType.Medium)}\n" +
                $"• Schwer: {inv.GetAmmoReserve(AmmoType.Heavy)}   • Schrot: {inv.GetAmmoReserve(AmmoType.Shells)}   • Explosiv: {inv.GetAmmoReserve(AmmoType.Explosive)}";

            var active = inv.ActiveSlot;
            if (active.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(active.itemId);
                if (def != null)
                {
                    float dmg = def.baseDamage * RarityUtility.GetDamageMultiplier(active.rarity);
                    _invWeaponStatsText.text = $"AKTIVE WAFFE: {def.displayName}\nSchaden: {dmg:0.#}  |  Feuerrate: {def.fireRate:0.#}/s\nReichweite: {def.range:0}m  |  Magazin: {def.magazineSize}";
                    return;
                }
            }
            _invWeaponStatsText.text = "AKTIVER SLOT\nWähle eine Waffe für Detailwerte.";
        }

        // =====================================================================
        // UI BUILDER HELPERS
        // =====================================================================
        private GameObject CreatePanel(string name, Transform parent, Vector2 minA, Vector2 maxA, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private GameObject CreateBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private Image CreateFillBar(Transform parent, Color color)
        {
            GameObject go = new GameObject("Fill");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = ProceduralAssetFactory.SquareSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.color = color;
            return img;
        }

        private Text CreateText(string name, Transform parent, Vector2 pos, Vector2 size, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private Button CreateButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, int fontSize, Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateBox(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bgColor);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("Label", go.transform, Vector2.zero, size, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            return btn;
        }

        private InputField CreateInputField(string name, Transform parent, Vector2 pos, Vector2 size, string defaultText)
        {
            GameObject go = CreateBox(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, new Color(0.11f, 0.13f, 0.16f, 1f));
            var txt = CreateText("Text", go.transform, Vector2.zero, size - new Vector2(20, 8), defaultText, 18, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            txt.supportRichText = false;
            var input = go.AddComponent<InputField>();
            input.textComponent = txt;
            input.text = defaultText;
            input.characterLimit = 18;
            return input;
        }
    }
}
