using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class ItemSlot
    {
        public SlotItemType itemType = SlotItemType.Empty;
        public string itemId;
        public ItemRarity rarity = ItemRarity.Common;
        public int ammoInMag;
        public int stackCount;

        public bool IsEmpty => itemType == SlotItemType.Empty || string.IsNullOrEmpty(itemId);

        public void Clear()
        {
            itemType = SlotItemType.Empty;
            itemId = null;
            rarity = ItemRarity.Common;
            ammoInMag = 0;
            stackCount = 0;
        }

        public ItemSlot Clone()
        {
            return new ItemSlot
            {
                itemType = itemType,
                itemId = itemId,
                rarity = rarity,
                ammoInMag = ammoInMag,
                stackCount = stackCount
            };
        }

        public void CopyFrom(ItemSlot other)
        {
            itemType = other.itemType;
            itemId = other.itemId;
            rarity = other.rarity;
            ammoInMag = other.ammoInMag;
            stackCount = other.stackCount;
        }
    }

    public class InventorySystem : MonoBehaviour
    {
        public const int SlotCount = 5;
        public ItemSlot[] slots = new ItemSlot[SlotCount];
        public int activeSlotIndex = 0;

        public Dictionary<AmmoType, int> ammoReserve = new Dictionary<AmmoType, int>
        {
            { AmmoType.Light, 30 },
            { AmmoType.Medium, 30 },
            { AmmoType.Heavy, 10 },
            { AmmoType.Shells, 12 },
            { AmmoType.Explosive, 2 }
        };

        public event Action OnInventoryChanged;

        private void Awake()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i] == null) slots[i] = new ItemSlot();
            }
        }

        public ItemSlot ActiveSlot => slots[Mathf.Clamp(activeSlotIndex, 0, SlotCount - 1)];

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= SlotCount) return;
            if (activeSlotIndex != index)
            {
                activeSlotIndex = index;
                OnInventoryChanged?.Invoke();
            }
        }

        public int GetAmmoReserve(AmmoType type)
        {
            if (type == AmmoType.None || type == AmmoType.Consumable) return 0;
            return ammoReserve.TryGetValue(type, out int v) ? v : 0;
        }

        public void AddAmmo(AmmoType type, int amount)
        {
            if (type == AmmoType.None || type == AmmoType.Consumable || amount <= 0) return;
            ammoReserve[type] = GetAmmoReserve(type) + amount;
            OnInventoryChanged?.Invoke();
        }

        public int ConsumeAmmo(AmmoType type, int desiredAmount)
        {
            int available = GetAmmoReserve(type);
            int taken = Mathf.Min(available, desiredAmount);
            ammoReserve[type] = available - taken;
            OnInventoryChanged?.Invoke();
            return taken;
        }

        public bool HasFreeSlot()
        {
            for (int i = 0; i < SlotCount; i++)
                if (slots[i].IsEmpty) return true;
            return false;
        }

        public bool TryAddWeapon(WeaponDefinition def, ItemRarity rarity, int ammoOrCount, bool allowSwapActive, Vector2 dropOrigin)
        {
            if (def == null) return false;

            // Stack grenades & placeables if matching
            if (def.maxStackCount > 1)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (slots[i].itemType == SlotItemType.Weapon && slots[i].itemId == def.id && slots[i].stackCount < def.maxStackCount)
                    {
                        int space = def.maxStackCount - slots[i].stackCount;
                        int add = Mathf.Min(space, Mathf.Max(1, ammoOrCount));
                        slots[i].stackCount += add;
                        OnInventoryChanged?.Invoke();
                        return true;
                    }
                }
            }

            // Empty slot
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty)
                {
                    slots[i].itemType = SlotItemType.Weapon;
                    slots[i].itemId = def.id;
                    slots[i].rarity = rarity;
                    slots[i].ammoInMag = def.maxStackCount > 1 ? 1 : Mathf.Clamp(ammoOrCount, 0, def.magazineSize);
                    slots[i].stackCount = def.maxStackCount > 1 ? Mathf.Clamp(ammoOrCount, 1, def.maxStackCount) : 1;
                    if (ActiveSlot.IsEmpty) activeSlotIndex = i;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // Swap with active slot if requested
            if (allowSwapActive)
            {
                DropSlot(activeSlotIndex, dropOrigin);
                slots[activeSlotIndex].itemType = SlotItemType.Weapon;
                slots[activeSlotIndex].itemId = def.id;
                slots[activeSlotIndex].rarity = rarity;
                slots[activeSlotIndex].ammoInMag = def.maxStackCount > 1 ? 1 : Mathf.Clamp(ammoOrCount, 0, def.magazineSize);
                slots[activeSlotIndex].stackCount = def.maxStackCount > 1 ? Mathf.Clamp(ammoOrCount, 1, def.maxStackCount) : 1;
                OnInventoryChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool TryAddHeal(HealItemDefinition heal, int count, bool allowSwapActive, Vector2 dropOrigin)
        {
            if (heal == null || count <= 0) return false;

            // Stack existing heal
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].itemType == SlotItemType.Heal && slots[i].itemId == heal.id && slots[i].stackCount < heal.maxStackCount)
                {
                    int space = heal.maxStackCount - slots[i].stackCount;
                    int add = Mathf.Min(space, count);
                    slots[i].stackCount += add;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // Empty slot
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty)
                {
                    slots[i].itemType = SlotItemType.Heal;
                    slots[i].itemId = heal.id;
                    slots[i].rarity = heal.rarity;
                    slots[i].stackCount = Mathf.Min(count, heal.maxStackCount);
                    slots[i].ammoInMag = 0;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            if (allowSwapActive)
            {
                DropSlot(activeSlotIndex, dropOrigin);
                slots[activeSlotIndex].itemType = SlotItemType.Heal;
                slots[activeSlotIndex].itemId = heal.id;
                slots[activeSlotIndex].rarity = heal.rarity;
                slots[activeSlotIndex].stackCount = Mathf.Min(count, heal.maxStackCount);
                slots[activeSlotIndex].ammoInMag = 0;
                OnInventoryChanged?.Invoke();
                return true;
            }

            return false;
        }

        public void SwapSlots(int indexA, int indexB)
        {
            if (indexA < 0 || indexA >= SlotCount || indexB < 0 || indexB >= SlotCount || indexA == indexB) return;
            ItemSlot temp = slots[indexA].Clone();
            slots[indexA].CopyFrom(slots[indexB]);
            slots[indexB].CopyFrom(temp);
            OnInventoryChanged?.Invoke();
        }

        public void DropSlot(int index, Vector2 worldPos)
        {
            if (index < 0 || index >= SlotCount || slots[index].IsEmpty) return;
            ItemSlot slot = slots[index];
            Vector2 dropPos = worldPos + UnityEngine.Random.insideUnitCircle.normalized * 0.9f;

            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    int amount = def.maxStackCount > 1 ? slot.stackCount : slot.ammoInMag;
                    PickupItem.SpawnWeapon(dropPos, def, slot.rarity, amount);
                }
            }
            else if (slot.itemType == SlotItemType.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
                if (heal != null)
                {
                    PickupItem.SpawnHeal(dropPos, heal, slot.stackCount);
                }
            }

            slot.Clear();
            OnInventoryChanged?.Invoke();
        }

        public void DropAllOnDeath(Vector2 worldPos)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty) continue;
                // Nobody drops their default starter knife on death
                if (slots[i].itemType == SlotItemType.Weapon && slots[i].itemId == "melee_knife")
                {
                    slots[i].Clear();
                    continue;
                }
                DropSlot(i, worldPos);
            }
            foreach (var kvp in ammoReserve)
            {
                if (kvp.Value > 0)
                    PickupItem.SpawnAmmo(worldPos + UnityEngine.Random.insideUnitCircle * 1.1f, kvp.Key, kvp.Value);
            }
        }

        public void NotifyChanged() => OnInventoryChanged?.Invoke();
    }
}
