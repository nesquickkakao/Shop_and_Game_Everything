using System;
using System.Collections.Generic;

namespace RelaxingGame
{
    /// <summary>The player's bag: a fixed number of slots, each holding one kind of item (stacks up to MaxStack).</summary>
    public class Inventory
    {
        public readonly ItemKind?[] Kind = new ItemKind?[Tuning.InventorySlots];
        public readonly int[] Count = new int[Tuning.InventorySlots];
        public event Action Changed;

        public int Total { get { int n = 0; foreach (var c in Count) n += c; return n; } }

        /// <summary>Adds items. Returns how many did not fit.</summary>
        public int Add(ItemKind kind, int amount = 1)
        {
            for (int i = 0; i < Kind.Length && amount > 0; i++)
                if (Kind[i] == kind && Count[i] < Tuning.MaxStack)
                { int put = Math.Min(amount, Tuning.MaxStack - Count[i]); Count[i] += put; amount -= put; }
            for (int i = 0; i < Kind.Length && amount > 0; i++)
                if (Kind[i] == null)
                { int put = Math.Min(amount, Tuning.MaxStack); Kind[i] = kind; Count[i] = put; amount -= put; }
            Changed?.Invoke();
            return amount;
        }

        public bool CanAdd(ItemKind kind)
        {
            for (int i = 0; i < Kind.Length; i++)
                if (Kind[i] == null || (Kind[i] == kind && Count[i] < Tuning.MaxStack)) return true;
            return false;
        }

        /// <summary>Removes one item from the slot. Returns its kind, or null when the slot was empty.</summary>
        public ItemKind? RemoveOne(int slot)
        {
            if (slot < 0 || slot >= Kind.Length || Kind[slot] == null) return null;
            var kind = Kind[slot];
            if (--Count[slot] <= 0) { Kind[slot] = null; Count[slot] = 0; }
            Changed?.Invoke();
            return kind;
        }

        /// <summary>Eats the item in the slot: restores the animal's health and stamina.</summary>
        public bool Use(int slot, Animal animal)
        {
            if (animal == null || !animal.Alive || slot < 0 || slot >= Kind.Length || Kind[slot] == null) return false;
            if (!ItemDef.CanEat(animal.Def.Kind, Kind[slot].Value)) return false;
            var def = ItemDef.Get(Kind[slot].Value);
            if (def.Buff.HasValue) { animal.AddBuff(def.Buff.Value, def.BuffSeconds); RemoveOne(slot); return true; }
            if (animal.Health >= animal.MaxHealth - 0.5f && animal.Stamina >= animal.Def.MaxStamina - 0.5f)
                return false;
            animal.Heal(def.Health, def.Stamina);
            RemoveOne(slot);
            return true;
        }

        public List<SavedItem> ToSave()
        {
            var list = new List<SavedItem>();
            for (int i = 0; i < Kind.Length; i++) if (Kind[i] != null) list.Add(new SavedItem { kind = (int)Kind[i].Value, count = Count[i] });
            return list;
        }

        public void Load(List<SavedItem> items)
        {
            Array.Clear(Kind, 0, Kind.Length); Array.Clear(Count, 0, Count.Length);
            if (items != null)
                foreach (var it in items)
                    if (it.kind >= 0 && it.kind < Enum.GetValues(typeof(ItemKind)).Length && it.count > 0) Add((ItemKind)it.kind, it.count);
            Changed?.Invoke();
        }
    }
}
