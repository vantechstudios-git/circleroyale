using UnityEngine;

namespace CircleRoyale
{
    public class PlayerController : MonoBehaviour
    {
        private CharacterEntity _entity;
        private Camera _cam;

        public string CurrentInteractPrompt { get; private set; }
        public bool IsInventoryOpen { get; set; }

        private LootChest _nearestChest;
        private PickupItem _nearestPickup;
        private CharacterEntity _nearestDownedTeammate;
        private float _interactRadius = 2.25f;
        private float _shakeIntensity;

        public void AddCameraShake(float amount)
        {
            _shakeIntensity = Mathf.Min(0.55f, _shakeIntensity + amount);
        }

        private void Awake()
        {
            _entity = GetComponent<CharacterEntity>();
            _cam = Camera.main;
        }

        private void Update()
        {
            if (_entity == null || !_entity.IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (InputAdapter.GetInventoryToggleDown())
            {
                IsInventoryOpen = !IsInventoryOpen;
            }
            if (IsInventoryOpen && InputAdapter.GetCancelDown())
            {
                IsInventoryOpen = false;
            }

            UpdateAimAndInput();
        }

        private void LateUpdate()
        {
            if (_entity == null || !_entity.IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            UpdateCameraFollow();
        }

        private void UpdateAimAndInput()
        {
            ScanInteractables();

            // Movement always works (like Fortnite/2D BRs), aiming & shooting pause while inventory modal is open
            Vector2 move = InputAdapter.GetMoveVector();
            bool sprint = InputAdapter.GetSprintHeld();
            _entity.Move(move, sprint);

            if (!IsInventoryOpen)
            {
                UpdateAim();
                _entity.HandleTrigger(InputAdapter.GetFireHeld(), InputAdapter.GetFireDown());

                if (InputAdapter.GetReloadDown())
                    _entity.TryStartReload();

                if (InputAdapter.GetInteractDown())
                    TryInteract();

                if (InputAdapter.GetDropDown())
                    _entity.Inventory.DropSlot(_entity.Inventory.activeSlotIndex, transform.position);
            }

            // Slot Selection (1-5 and Scroll)
            int hotbarKey = InputAdapter.GetHotbarKeyDown();
            if (hotbarKey >= 0) _entity.Inventory.SelectSlot(hotbarKey);

            float scroll = InputAdapter.GetScrollDelta();
            if (Mathf.Abs(scroll) > 0.05f)
            {
                int dir = scroll > 0 ? -1 : 1;
                int next = (_entity.Inventory.activeSlotIndex + dir + InventorySystem.SlotCount) % InventorySystem.SlotCount;
                _entity.Inventory.SelectSlot(next);
            }
        }

        private void UpdateAim()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector2 mouseScreen = InputAdapter.GetMouseScreenPosition();
            Vector3 world = _cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_cam.transform.position.z));
            Vector2 dir = (Vector2)world - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.001f)
                _entity.AimDirection = dir.normalized;
        }

        private void UpdateCameraFollow()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 target = new Vector3(transform.position.x, transform.position.y, -15f);
            float smoothFactor = 1f - Mathf.Exp(-16f * Time.deltaTime);
            Vector3 smoothed = Vector3.Lerp(_cam.transform.position, target, smoothFactor);

            if (_shakeIntensity > 0.002f)
            {
                Vector2 offset = Random.insideUnitCircle * _shakeIntensity;
                smoothed.x += offset.x;
                smoothed.y += offset.y;
                _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, Time.deltaTime * 14f);
            }
            else
            {
                _shakeIntensity = 0f;
            }
            _cam.transform.position = smoothed;

            float targetOrtho = 11.5f;
            float targetVision = 18.5f;
            var slot = _entity.Inventory.ActiveSlot;
            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    if (def.category == WeaponCategory.SniperRifle)
                    {
                        targetOrtho = 15.8f;
                        targetVision = 26.0f;
                    }
                    else if (def.category == WeaponCategory.DMR || def.category == WeaponCategory.SingleShotRifle)
                    {
                        targetOrtho = 13.5f;
                        targetVision = 22.0f;
                    }
                }
            }

            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, Time.deltaTime * 5f);
            GameManager.Instance?.FogOfWar?.SetTargetVisionRadius(targetVision);
        }

        private void ScanInteractables()
        {
            _nearestChest = null;
            _nearestPickup = null;
            _nearestDownedTeammate = null;
            CurrentInteractPrompt = null;

            if (!_entity.IsDowned && GameManager.Instance != null)
            {
                var all = GameManager.Instance.AllCombatants;
                float bestTeammateDist = 2.4f;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    if (c == null || c == _entity || !c.IsAlive || !c.IsDowned || !_entity.IsSameTeam(c)) continue;
                    float d = Vector2.Distance(transform.position, c.transform.position);
                    if (d < bestTeammateDist)
                    {
                        bestTeammateDist = d;
                        _nearestDownedTeammate = c;
                    }
                }
                if (_nearestDownedTeammate != null)
                {
                    CurrentInteractPrompt = $"[E halten] {_nearestDownedTeammate.PlayerName} wiederbeleben ({Mathf.RoundToInt(_nearestDownedTeammate.ReviveProgress * 100f)}%)";
                    if (Input.GetKey(KeyCode.E))
                    {
                        _nearestDownedTeammate.AddReviveProgress(Time.deltaTime / 3.5f);
                    }
                    return;
                }
            }

            float bestDist = _interactRadius;
            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, _interactRadius);
            foreach (var c in cols)
            {
                if (c.gameObject == gameObject) continue;

                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    float d = Vector2.Distance(transform.position, chest.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestChest = chest;
                        _nearestPickup = null;
                    }
                    continue;
                }

                var pickup = c.GetComponent<PickupItem>();
                if (pickup != null && pickup.kind != PickupKind.Ammo)
                {
                    float d = Vector2.Distance(transform.position, pickup.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestPickup = pickup;
                        _nearestChest = null;
                    }
                }
            }

            if (_nearestChest != null)
                CurrentInteractPrompt = _nearestChest.GetPromptLabel();
            else if (_nearestPickup != null)
                CurrentInteractPrompt = _nearestPickup.GetPromptLabel();
        }

        private void TryInteract()
        {
            if (_nearestChest != null && !_nearestChest.IsOpened)
            {
                _nearestChest.Open(_entity);
                return;
            }
            if (_nearestPickup != null)
            {
                _nearestPickup.TryPickUp(_entity, allowSwapActive: true);
            }
        }
    }
}
