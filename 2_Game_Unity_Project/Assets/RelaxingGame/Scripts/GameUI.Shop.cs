using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RelaxingGame
{
    /// <summary>The fox merchant's shop screen and the list of active potion effects.</summary>
    public partial class GameUI
    {
        RectTransform shop;
        Text shopPoints, shopTalk, buffText;

        class ShopCard { public ItemKind kind; public Image frame, icon; public Text letter, name, desc; public Button buy; public Text buyLabel; }
        readonly List<ShopCard> shopCards = new List<ShopCard>();
        public bool ShopVisible => shop != null && shop.gameObject.activeSelf;

        /// <summary>The order of the goods: potions first, then food.</summary>
        public static readonly ItemKind[] ShopGoods =
        {
            ItemKind.SpeedPotion, ItemKind.VitalityPotion, ItemKind.StrengthPotion, ItemKind.EndurancePotion,
            ItemKind.Berries, ItemKind.Carrot, ItemKind.Mushroom, ItemKind.Meat, ItemKind.Honey
        };

        void BuildShop()
        {
            shop = Screen("Shop");
            var dim = Ui.Box(shop, "Dim", new Color(0, 0, 0, 0.55f), false); Ui.Stretch(dim.rectTransform);
            var panel = Ui.Box(shop, "Panel", Ui.Panel);
            Ui.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1580, 920), new Vector2(0.5f, 0.5f));

            var title = Ui.Label(panel.transform, "The Fox's Wares", 58, Ui.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(40, -24), new Vector2(800, 76), new Vector2(0, 1));
            shopTalk = Ui.Label(panel.transform, "", 26, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Place(shopTalk.rectTransform, new Vector2(0, 1), new Vector2(42, -100), new Vector2(1000, 44), new Vector2(0, 1));

            shopPoints = Ui.Label(panel.transform, "", 40, Ui.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            Ui.Place(shopPoints.rectTransform, new Vector2(1, 1), new Vector2(-250, -34), new Vector2(460, 56), new Vector2(1, 1));
            var close = Ui.Button(panel.transform, "Close  (E)", Ui.PanelLight, () => game.CloseShop(), 26);
            Ui.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-36, -32), new Vector2(200, 58), new Vector2(1, 1));
            close.GetComponentInChildren<Text>().color = Ui.Cream;

            for (int i = 0; i < ShopGoods.Length; i++)
            {
                var kind = ShopGoods[i]; int col = i % 3, row = i / 3;
                var card = new ShopCard { kind = kind };
                card.frame = Ui.Box(panel.transform, "Card_" + kind, Ui.PanelLight);
                Ui.Place(card.frame.rectTransform, new Vector2(0, 1), new Vector2(40 + col * 512, -168 - row * 244), new Vector2(490, 224), new Vector2(0, 1));
                card.icon = Ui.Box(card.frame.transform, "Icon", ItemDef.Get(kind).Color);
                Ui.Place(card.icon.rectTransform, new Vector2(0, 1), new Vector2(20, -20), new Vector2(104, 104), new Vector2(0, 1));
                card.letter = Ui.Label(card.icon.transform, ItemDef.Get(kind).Letter, 52, new Color(0.1f, 0.12f, 0.08f), TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(card.letter.rectTransform);
                card.name = Ui.Label(card.frame.transform, ItemDef.Get(kind).Name, 32, Ui.Cream, TextAnchor.UpperLeft, FontStyle.Bold);
                Ui.Place(card.name.rectTransform, new Vector2(0, 1), new Vector2(140, -16), new Vector2(334, 42), new Vector2(0, 1));
                card.desc = Ui.Label(card.frame.transform, "", 21, Ui.Muted, TextAnchor.UpperLeft);
                Ui.Place(card.desc.rectTransform, new Vector2(0, 1), new Vector2(140, -58), new Vector2(334, 90), new Vector2(0, 1));
                var k = kind;
                card.buy = Ui.Button(card.frame.transform, "Buy", Ui.Leaf, () => game.Buy(k), 26);
                Ui.Place(card.buy.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(140, 16), new Vector2(334, 54), new Vector2(0, 0));
                card.buyLabel = card.buy.GetComponentInChildren<Text>();
                shopCards.Add(card);
            }
        }

        public void ShowShop(bool show, Animal p, int points, Inventory inv)
        {
            if (shop == null) return;
            shop.gameObject.SetActive(show);
            hud.gameObject.SetActive(!show);
            if (show) RefreshShop(p, points, inv, null);
        }

        public void RefreshShop(Animal p, int points, Inventory inv, string message)
        {
            if (!ShopVisible || p == null) return;
            shopPoints.text = "Your points:  " + points;
            shopTalk.text = message ?? "Psst, traveller... the night is long, and my potions are strong. Anything catch your eye?";
            foreach (var c in shopCards)
            {
                var def = ItemDef.Get(c.kind);
                bool usable = ItemDef.CanEat(p.Def.Kind, c.kind), afford = points >= def.Price, room = inv.CanAdd(c.kind);
                c.desc.text = def.IsPotion ? def.Description + "\n" + def.Effect : def.Description;
                c.buy.interactable = usable && afford && room;
                c.buyLabel.text = !usable ? (def.IsPotion ? "Useless for a rabbit" : "Not for rabbits") : !afford ? $"Need {def.Price} points" : !room ? "Backpack full" : $"Buy for {def.Price} points";
                c.frame.color = usable ? Ui.PanelLight : new Color(0.10f, 0.14f, 0.12f, 0.9f);
                c.icon.color = usable ? def.Color : def.Color * 0.45f;
            }
        }

        void BuildBuffText()
        {
            buffText = Ui.Label(hud, "", 25, new Color(0.75f, 0.92f, 0.75f), TextAnchor.UpperRight, FontStyle.Bold);
            Ui.Place(buffText.rectTransform, new Vector2(1, 1), new Vector2(-36, -130), new Vector2(520, 160), new Vector2(1, 1));
            var sh = buffText.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.9f); sh.effectDistance = new Vector2(2, -2);
        }

        void TickBuffs(Animal p)
        {
            if (buffText == null) return;
            if (p == null || p.Buffs.Count == 0) { if (buffText.text.Length > 0) buffText.text = ""; return; }
            var sb = new System.Text.StringBuilder();
            foreach (var b in p.Buffs)
            {
                int left = Mathf.CeilToInt(b.Remaining);
                sb.Append(Animal.BuffName(b.Kind)).Append("   ").Append(left / 60).Append(':').Append((left % 60).ToString("00")).Append('\n');
            }
            buffText.text = sb.ToString();
        }
    }
}
