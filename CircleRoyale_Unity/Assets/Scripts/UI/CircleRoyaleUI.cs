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
        private readonly Image[] _diffBtnImgs = new Image[3];
        private Text _diffDescText;

        // HUD Controls
        private Image _hpFill;
        private Image _shieldFill;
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

        // Hotbar Slots
        private readonly Image[] _slotBg = new Image[InventorySystem.SlotCount];
        private readonly Image[] _slotRarityBar = new Image[InventorySystem.SlotCount];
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
            _lobbyPanel = CreatePanel("LobbyPanel", _canvas.transform, Vector2.zero, Vector2.one, new Color(0.11f, 0.13f, 0.16f, 1f));

            _selectedDifficulty = (BotDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("CR_Difficulty", (int)BotDifficulty.Normal), 0, 2);

            // Center Card
            GameObject card = CreateBox("LobbyCard", _lobbyPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 600f), new Color(0.16f, 0.18f, 0.22f, 1f));

            CreateText("Title", card.transform, new Vector2(0, 240), new Vector2(480, 66), "CIRCLE ROYALE", 44, FontStyle.Bold, new Color(0.95f, 0.96f, 0.98f), TextAnchor.MiddleCenter);
            CreateText("Sub", card.transform, new Vector2(0, 195), new Vector2(460, 32), "Top-Down Battle Royale  •  50 Spieler Offline", 18, FontStyle.Normal, new Color(0.68f, 0.72f, 0.78f), TextAnchor.MiddleCenter);

            // Player Name Label & Input
            CreateText("NameLbl", card.transform, new Vector2(-110, 146), new Vector2(220, 26), "Dein Spielername:", 16, FontStyle.Bold, new Color(0.80f, 0.82f, 0.86f), TextAnchor.MiddleLeft);
            _nameInput = CreateInputField("NameInput", card.transform, new Vector2(0, 108), new Vector2(440, 44), PlayerPrefs.GetString("CR_PlayerName", "Spieler_1"));

            // Bot Difficulty Selector
            CreateText("DiffLbl", card.transform, new Vector2(-110, 60), new Vector2(220, 24), "Bot-Schwierigkeit:", 16, FontStyle.Bold, new Color(0.80f, 0.82f, 0.86f), TextAnchor.MiddleLeft);
            string[] diffNames = { "Entspannt", "Normal", "Schwitzer" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float bx = (i - 1) * 149f;
                var btn = CreateButton($"Diff_{i}", card.transform, new Vector2(bx, 22), new Vector2(141, 38), diffNames[i], 15, new Color(0.22f, 0.25f, 0.30f), Color.white, () =>
                {
                    _selectedDifficulty = (BotDifficulty)idx;
                    PlayerPrefs.SetInt("CR_Difficulty", idx);
                    PlayerPrefs.Save();
                    RefreshDifficultyButtons();
                });
                _diffBtnImgs[i] = btn.GetComponent<Image>();
            }
            _diffDescText = CreateText("DiffDesc", card.transform, new Vector2(0, -12), new Vector2(440, 24), "", 13, FontStyle.Normal, new Color(0.68f, 0.72f, 0.78f), TextAnchor.MiddleCenter);
            RefreshDifficultyButtons();

            // Career Stats Box
            GameObject statsBox = CreateBox("CareerBox", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -68), new Vector2(440, 66), new Color(0.12f, 0.14f, 0.17f, 1f));
            _careerStatsText = CreateText("CareerText", statsBox.transform, Vector2.zero, new Vector2(420, 58), "", 16, FontStyle.Normal, new Color(0.84f, 0.87f, 0.90f), TextAnchor.MiddleCenter);

            // Primary Start Button
            CreateButton("PlayBtn", card.transform, new Vector2(0, -155), new Vector2(440, 60), "SPIEL STARTEN", 24, new Color(0.88f, 0.62f, 0.16f), new Color(0.10f, 0.10f, 0.12f), () =>
            {
                string pname = string.IsNullOrWhiteSpace(_nameInput.text) ? "Spieler_1" : _nameInput.text.Trim();
                PlayerPrefs.SetString("CR_PlayerName", pname);
                PlayerPrefs.Save();
                GameManager.Instance.StartMatch(pname, _selectedDifficulty);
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
                "WAFFENKATEGORIEN (16 Klassen)\n" +
                "Pistolen, Schwere Pistolen, Autopistolen, Maschinenpistolen, Sturmgewehre,\n" +
                "MGs, Miniguns, Einzelschussgewehre, DMRs, Scharfschützengewehre,\n" +
                "Schrotflinten, Granatenwerfer, Nahkampfwaffen, Raketenwerfer, Granaten, Schilde.\n\n" +
                "REGELN\n" +
                "• Start: 100 Leben / 0 Schild (Max 100/100 durch Verbände, Medikits & Tränke)\n" +
                "• Line-of-Sight Fog & Radar: Schüsse in der Nähe pingen kurz auf der Minimap.";
            CreateText("GuideBody", _guidePanel.transform, new Vector2(0, 5), new Vector2(660, 370), info, 16, FontStyle.Normal, new Color(0.84f, 0.87f, 0.91f), TextAnchor.UpperLeft);
            CreateButton("CloseGuide", _guidePanel.transform, new Vector2(0, -215), new Vector2(220, 46), "Schließen", 18, new Color(0.30f, 0.34f, 0.40f), Color.white, () => _guidePanel.SetActive(false));
            _guidePanel.SetActive(false);
        }

        private void RefreshDifficultyButtons()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_diffBtnImgs[i] == null) continue;
                bool active = (int)_selectedDifficulty == i;
                _diffBtnImgs[i].color = active ? new Color(0.28f, 0.56f, 0.86f) : new Color(0.22f, 0.25f, 0.30f);
            }
            if (_diffDescText != null)
            {
                _diffDescText.text = _selectedDifficulty switch
                {
                    BotDifficulty.Entspannt => "Entspannt: Gemütliche Bots (Fortnite-Bot Niveau)",
                    BotDifficulty.Normal => "Normal: Ausgewogene Gegner wie durchschnittliche Spieler",
                    BotDifficulty.Schwitzer => "Schwitzer: Schnelle Reaktion & Taktik (ohne Aimbot)",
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

            // Top-Right: Minimap + Alive + Zone Timer
            GameObject mapFrame = CreateBox("MinimapFrame", _hudPanel.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -120), new Vector2(204, 204), new Color(0.10f, 0.12f, 0.15f, 0.92f));
            GameObject mapRawObj = new GameObject("MinimapRaw");
            mapRawObj.transform.SetParent(mapFrame.transform, false);
            var rawRt = mapRawObj.AddComponent<RectTransform>();
            rawRt.sizeDelta = new Vector2(192, 192);
            var rawImg = mapRawObj.AddComponent<RawImage>();
            _minimap = gameObject.AddComponent<MinimapRenderer>();
            _minimap.Initialize(rawImg);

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

            // Bottom-Center: Health & Shield Bars
            GameObject vitals = CreateBox("Vitals", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 118), new Vector2(460, 48), new Color(0.10f, 0.12f, 0.15f, 0.90f));
            GameObject shieldBg = CreateBox("ShieldBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 11), new Vector2(440, 14), new Color(0.06f, 0.08f, 0.11f, 1f));
            _shieldFill = CreateFillBar(shieldBg.transform, new Color(0.22f, 0.62f, 0.96f));
            _shieldText = CreateText("ShieldVal", shieldBg.transform, Vector2.zero, new Vector2(430, 16), "0 / 100", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            GameObject hpBg = CreateBox("HpBg", vitals.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(440, 18), new Color(0.06f, 0.08f, 0.11f, 1f));
            _hpFill = CreateFillBar(hpBg.transform, new Color(0.24f, 0.78f, 0.34f));
            _hpText = CreateText("HpVal", hpBg.transform, Vector2.zero, new Vector2(430, 18), "100 / 100", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Bottom-Center: 5-Slot Hotbar
            GameObject hotbar = CreateBox("Hotbar", _hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(465, 80), Color.clear);
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                float x = (i - 2) * 92f;
                GameObject slotGo = CreateBox($"Slot_{i}", hotbar.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(84, 76), new Color(0.12f, 0.14f, 0.18f, 0.90f));
                _slotBg[i] = slotGo.GetComponent<Image>();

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
            _killFeedLines.Clear();
            RefreshCareerStats();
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
            }
            else
            {
                _endBannerImg.color = new Color(0.68f, 0.22f, 0.24f);
                _endTitleText.text = $"PLATZ #{placement}";
                _endTitleText.color = Color.white;
                _endSubtitleText.text = string.IsNullOrEmpty(killerName) ? "Im Sturm eliminiert" : $"Eliminiert von {killerName}";
            }

            int mins = Mathf.FloorToInt(survivalSeconds / 60f);
            int secs = Mathf.FloorToInt(survivalSeconds % 60f);
            _endStatsText.text = $"Eliminierungen: {kills}\nAusgeteilter Schaden: {Mathf.RoundToInt(dmgDealt)}\nÜberlebenszeit: {mins:00}:{secs:00}";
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

            // Vitals
            _hpFill.fillAmount = _boundPlayer.Health / CharacterEntity.MaxHealth;
            _shieldFill.fillAmount = _boundPlayer.Shield / CharacterEntity.MaxShield;
            _hpText.text = $"{Mathf.CeilToInt(_boundPlayer.Health)} / 100";
            _shieldText.text = $"{Mathf.CeilToInt(_boundPlayer.Shield)} / 100";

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
                string verb = zone.IsShrinking ? "Sturm bewegt sich" : "Nächste Zone";
                _zoneTimerText.text = $"Phase {zone.CurrentPhaseIndex + 1} • {verb} {m}:{s:00}";
                _zoneTimerText.color = zone.IsShrinking ? new Color(0.88f, 0.55f, 1.0f) : Color.white;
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
                    _slotAmmoText[i].text = "";
                    _slotNameText[i].text = "";
                    continue;
                }

                _slotIcon[i].enabled = true;
                _slotRarityBar[i].color = RarityUtility.GetColor(slot.rarity);

                if (slot.itemType == SlotItemType.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                    _slotIcon[i].sprite = def != null ? ProceduralAssetFactory.GetWeaponIcon(def.category) : null;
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
                    _slotIcon[i].sprite = (h != null && h.shieldRestore > h.healthRestore) ? ProceduralAssetFactory.ShieldFlaskSprite : ProceduralAssetFactory.HealCrossSprite;
                    _slotIcon[i].color = h != null ? h.iconColor : Color.green;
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
                    _invSlotIcon[i].sprite = def != null ? ProceduralAssetFactory.GetWeaponIcon(def.category) : null;
                    _invSlotIcon[i].color = Color.white;
                    _invSlotLabel[i].text = def != null ? $"{def.displayName}\n({RarityUtility.GetGermanName(s.rarity)})" : s.itemId;
                }
                else
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    _invSlotIcon[i].sprite = (h != null && h.shieldRestore > h.healthRestore) ? ProceduralAssetFactory.ShieldFlaskSprite : ProceduralAssetFactory.HealCrossSprite;
                    _invSlotIcon[i].color = h != null ? h.iconColor : Color.green;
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
