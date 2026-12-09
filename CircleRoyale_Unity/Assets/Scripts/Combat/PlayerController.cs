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
        private float _interactRadius = 2.25f;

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

            UpdateCameraFollow();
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
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, target, Time.deltaTime * 12f);
        }

        private void ScanInteractables()
        {
            _nearestChest = null;
            _nearestPickup = null;
            CurrentInteractPrompt = null;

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
