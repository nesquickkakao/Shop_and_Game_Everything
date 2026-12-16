using UnityEngine;

namespace RelaxingGame
{
    public enum AnimalKind { Wolf, Rabbit, Bear }
    public enum ItemKind { Berries, Carrot, Meat, Honey, Mushroom, SpeedPotion, VitalityPotion, StrengthPotion, EndurancePotion }

    /// <summary>Everything that makes one kind of animal different: stats, model and description.</summary>
    public class AnimalDef
    {
        public AnimalKind Kind;
        public string Name, Tagline, Description, Resource;
        /// <summary>The model is scaled so that it is this tall (in world units).</summary>
        public float ModelHeight;
        public float MaxHealth, MaxStamina;
        public float WalkSpeed, RunSpeed, JumpHeight;
        public float Damage, AttackRange, AttackCooldown, AttackStamina;
        public float StaminaRegen, SprintDrain, HealthRegen;
        public bool CanAttack;
        public Color Accent;

        static readonly AnimalDef[] All =
        {
            new AnimalDef
            {
                Kind = AnimalKind.Wolf, Name = "Wolf", Resource = "Models/Wolf", ModelHeight = 4.0f,
                Tagline = "Quick and sharp",
                Description = "A fast hunter with a strong bite. Good at everything, great at keeping up.",
                MaxHealth = 100, MaxStamina = 100, WalkSpeed = 9f, RunSpeed = 17f, JumpHeight = 2.2f,
                Damage = 12, AttackRange = 5.5f, AttackCooldown = 0.9f, AttackStamina = 10,
                StaminaRegen = 16, SprintDrain = 24, HealthRegen = 1.2f, CanAttack = true,
                Accent = new Color(0.55f, 0.65f, 0.80f)
            },
            new AnimalDef
            {
                Kind = AnimalKind.Rabbit, Name = "Rabbit", Resource = "Models/Rabbit", ModelHeight = 3.0f,
                Tagline = "Gentle and fast",
                Description = "Cannot fight, but is the fastest runner with the most stamina and the highest hops. Run and hide!",
                MaxHealth = 60, MaxStamina = 130, WalkSpeed = 8.5f, RunSpeed = 19f, JumpHeight = 5.0f,
                Damage = 0, AttackRange = 0, AttackCooldown = 0, AttackStamina = 0,
                StaminaRegen = 24, SprintDrain = 17, HealthRegen = 1.0f, CanAttack = false,
                Accent = new Color(0.95f, 0.70f, 0.75f)
            },
            new AnimalDef
            {
                Kind = AnimalKind.Bear, Name = "Bear", Resource = "Models/Bear", ModelHeight = 5.2f,
                Tagline = "Big and strong",
                Description = "Slow but very tough, and hits the hardest. Takes a lot to bring a bear down.",
                MaxHealth = 170, MaxStamina = 85, WalkSpeed = 7f, RunSpeed = 12f, JumpHeight = 1.6f,
                Damage = 22, AttackRange = 6.5f, AttackCooldown = 1.4f, AttackStamina = 16,
                StaminaRegen = 12, SprintDrain = 20, HealthRegen = 1.6f, CanAttack = true,
                Accent = new Color(0.80f, 0.55f, 0.30f)
            }
        };

        public static AnimalDef Get(AnimalKind kind) => All[(int)kind];
        public static AnimalKind[] Kinds => new[] { AnimalKind.Wolf, AnimalKind.Rabbit, AnimalKind.Bear };
    }

    /// <summary>What each food does, and how it looks in the inventory.</summary>
    public class ItemDef
    {
        public ItemKind Kind;
        public string Name, Description;
        public float Health, Stamina;
        public Color Color;
        public int Price;
        public BuffKind? Buff;
        public float BuffSeconds;
        public string Effect = "";
        string letter;
        public string Letter { get => letter ?? Name.Substring(0, 1); set => letter = value; }
        public bool IsPotion => Buff.HasValue;

        static readonly ItemDef[] All =
        {
            new ItemDef { Kind = ItemKind.Berries,  Name = "Berries",  Price = 3,  Health = 10, Stamina = 15, Color = new Color(0.85f, 0.15f, 0.30f), Description = "Sweet and small. A little health and stamina." },
            new ItemDef { Kind = ItemKind.Carrot,   Name = "Carrot",   Price = 4,  Health = 5,  Stamina = 35, Color = new Color(0.98f, 0.55f, 0.10f), Description = "Crunchy. Gives lots of stamina." },
            new ItemDef { Kind = ItemKind.Meat,     Name = "Meat",     Letter = "Me", Price = 8,  Health = 40, Stamina = 0,  Color = new Color(0.80f, 0.35f, 0.35f), Description = "Hearty. Restores a lot of health." },
            new ItemDef { Kind = ItemKind.Honey,    Name = "Honey",    Price = 10, Health = 25, Stamina = 25, Color = new Color(0.95f, 0.75f, 0.15f), Description = "Golden and sweet. Health and stamina." },
            new ItemDef { Kind = ItemKind.Mushroom, Name = "Mushroom", Letter = "Mu", Price = 5,  Health = 18, Stamina = 8,  Color = new Color(0.65f, 0.45f, 0.75f), Description = "Earthy. A bit of health." },
            new ItemDef { Kind = ItemKind.SpeedPotion,     Name = "Speed Potion",     Letter = "S", Price = 20, Buff = BuffKind.Speed,     BuffSeconds = 60f, Color = new Color(0.30f, 0.70f, 1.00f), Description = "Light feet. You run and walk much faster.",        Effect = "+45% speed for 60 seconds" },
            new ItemDef { Kind = ItemKind.VitalityPotion,  Name = "Vitality Potion",  Letter = "V", Price = 28, Buff = BuffKind.Vitality,  BuffSeconds = 90f, Color = new Color(0.95f, 0.35f, 0.45f), Description = "A tougher body with more health.", Effect = "+40% max health for 90 seconds" },
            new ItemDef { Kind = ItemKind.StrengthPotion,  Name = "Strength Potion",  Letter = "P", Price = 32, Buff = BuffKind.Strength,  BuffSeconds = 60f, Color = new Color(1.00f, 0.60f, 0.20f), Description = "Your bites and blows hit harder.",                Effect = "+50% damage for 60 seconds" },
            new ItemDef { Kind = ItemKind.EndurancePotion, Name = "Endurance Potion", Letter = "E", Price = 18, Buff = BuffKind.Endurance, BuffSeconds = 75f, Color = new Color(0.55f, 0.90f, 0.45f), Description = "Run far without losing your breath.", Effect = "Stamina lasts 2.5x longer for 75 seconds" }
        };

        public static ItemDef Get(ItemKind kind) => All[(int)kind];

        /// <summary>The rabbit lives on vegetables and fruit only (berries, carrots, mushrooms); wolf and bear eat everything.</summary>
        public static bool CanEat(AnimalKind animal, ItemKind item)
        {
            if (item == ItemKind.StrengthPotion) return animal != AnimalKind.Rabbit;
            if (Get(item).IsPotion) return true;
            return animal != AnimalKind.Rabbit || item == ItemKind.Berries || item == ItemKind.Carrot || item == ItemKind.Mushroom;
        }
    }

    public static class Tuning
    {
        /// <summary>How much bigger than the original map file the valley is (every side).</summary>
        public const float MapScale = 2f;
        public const float GridCell = 2f;
        public const int InventorySlots = 16;
        public const int MaxStack = 20;
        public const int ItemsInWorld = 55;
        /// <summary>How many animals of each kind live in the valley, you included: playing a wolf means 2 other wolves, 3 rabbits and 3 bears.</summary>
        public static int AnimalsPerSpecies = 3;

        /// <summary>How often (seconds) the game asks the shop server for the player's points, so points bought in the shop arrive while playing.</summary>
        public static float PointsPollSeconds = 15f;

        public const float SpeedBuff = 1.45f, StrengthBuff = 1.5f, VitalityBuff = 1.4f, EnduranceDrain = 0.4f, EnduranceRegen = 1.8f;
        public const float MerchantMinDelay = 3f, MerchantMaxDelay = 20f;

        public const int NightBasePoints = 25;
        public const int NightMaxPoints = 50;
        public const int PointsPerDefeat = 10;
        public const int PointsPerEscape = 4;

        /// <summary>Points for one survived night: 25 at least, 50 at most; defeating counts more than escaping.</summary>
        public static int NightReward(int defeats, int escapes)
            => Mathf.Clamp(NightBasePoints + defeats * PointsPerDefeat + escapes * PointsPerEscape, NightBasePoints, NightMaxPoints);
        public const float PlayerRespawnDelay = 4f;
        public const float NpcRespawnDelay = 12f;
        public const float OutOfCombatRegenDelay = 6f;
    }
}
