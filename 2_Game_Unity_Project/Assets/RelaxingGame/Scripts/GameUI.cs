using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RelaxingGame
{
    /// <summary>All the menus and the in-game display (built from code): sign in, choose an animal, HUD, backpack, pause.</summary>
    public partial class GameUI : MonoBehaviour
    {
        GameManager game;
        Canvas canvas;
        RectTransform loading, auth, select, hud, inventoryPanel, pause, death;
        Image loadingFill; Text loadingText;

        bool registerMode;
        InputField userField, nameField, passField;
        Text authError, authTitleHint;
        Button authSubmit, tabLogin, tabRegister;
        readonly List<InputField> fields = new List<InputField>();

        readonly Dictionary<AnimalKind, Image> cardFrames = new Dictionary<AnimalKind, Image>();
        Text selectName, selectPlayBtnLabel; Button playButton;
        public AnimalKind Selected { get; private set; } = AnimalKind.Wolf;

        Image healthFill, staminaFill; Text healthText, staminaText, nameText, statsText, hintText;
        readonly Image[] hotIcon = new Image[9]; readonly Text[] hotLetter = new Text[9]; readonly Text[] hotCount = new Text[9];
        float hintUntil;
        Text clockText, pointsText;

        readonly Image[] slotBg = new Image[Tuning.InventorySlots]; readonly Image[] slotIcon = new Image[Tuning.InventorySlots];
        readonly Text[] slotLetter = new Text[Tuning.InventorySlots]; readonly Text[] slotCount = new Text[Tuning.InventorySlots];
        Text detailName, detailText, detailEffect, invStats; Button eatButton, dropButton;
        int selectedSlot = -1;

        Text deathText;

        class NoticeItem { public Transform target; public Animal npc; public bool persistent; public Color color; public float height, born; public RectTransform root; public Image bg; public Text mark, arrow; }
        readonly List<NoticeItem> notices = new List<NoticeItem>();
        public int NoticeCount => notices.FindAll(n => !n.persistent).Count;
        const float NoticeSeconds = 4.5f;

        class ToastItem { public Text text; public float born; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        RectTransform toastRoot;

        public bool InventoryVisible => inventoryPanel != null && inventoryPanel.gameObject.activeSelf;
        public bool AuthVisible => auth != null && auth.gameObject.activeSelf;

        public void Build(GameManager manager)
        {
            game = manager;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            }
            var go = new GameObject("Canvas", typeof(RectTransform)); go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            BuildHud(); BuildBuffText(); BuildToasts(); BuildInventory(); BuildShop(); BuildPause(); BuildDeath(); BuildSelect(); BuildAuth(); BuildLoading();
            HideAll();
        }

        RectTransform Screen(string name)
        {
            var rt = Ui.Rect(canvas.transform, name); Ui.Stretch(rt); return rt;
        }

        void HideAll()
        {
            foreach (var s in new[] { loading, auth, select, hud, inventoryPanel, pause, death, shop }) if (s != null) s.gameObject.SetActive(false);
        }

        void BuildLoading()
        {
            loading = Screen("Loading");
            var bg = Ui.Box(loading, "Bg", new Color(0.05f, 0.11f, 0.08f, 1f), false); Ui.Stretch(bg.rectTransform);
            var title = Ui.Label(loading, "Relaxing Valley", 96, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1400, 130));
            loadingText = Ui.Label(loading, "Loading...", 34, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Place(loadingText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1000, 50));
            loadingFill = Ui.Bar(loading, Ui.Leaf, new Color(0, 0, 0, 0.4f), out var back);
            Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(700, 26));
        }

        public void ShowLoading(string text, float progress)
        {
            if (!loading.gameObject.activeSelf) { HideAll(); loading.gameObject.SetActive(true); }
            loadingText.text = text; Ui.SetFraction(loadingFill, Mathf.Max(0.02f, progress));
        }

        void BuildAuth()
        {
            auth = Screen("Auth");
            var panel = Ui.Box(auth, "Panel", Ui.Panel);
            Ui.Place(panel.rectTransform, new Vector2(0f, 0.5f), new Vector2(90, 0), new Vector2(700, 960), new Vector2(0f, 0.5f));

            var title = Ui.Label(panel.transform, "Relaxing Valley", 70, Ui.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(50, -40), new Vector2(600, 90), new Vector2(0, 1));
            authTitleHint = Ui.Label(panel.transform, "A calm valley to explore as a wolf, a rabbit or a bear.", 24, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Place(authTitleHint.rectTransform, new Vector2(0, 1), new Vector2(50, -128), new Vector2(600, 70), new Vector2(0, 1));

            tabLogin = Ui.Button(panel.transform, "Log in", Ui.Accent, () => SetAuthMode(false), 28);
            Ui.Place(tabLogin.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(50, -230), new Vector2(290, 64), new Vector2(0, 1));
            tabRegister = Ui.Button(panel.transform, "Create account", Ui.PanelLight, () => SetAuthMode(true), 28);
            Ui.Place(tabRegister.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(360, -230), new Vector2(290, 64), new Vector2(0, 1));

            userField = MakeField(panel.transform, "Email or user name", false, -340);
            nameField = MakeField(panel.transform, "User name", false, -440);
            passField = MakeField(panel.transform, "Password", true, -540);

            authError = Ui.Label(panel.transform, "", 26, new Color(1f, 0.6f, 0.5f), TextAnchor.UpperLeft);
            Ui.Place(authError.rectTransform, new Vector2(0, 1), new Vector2(50, -626), new Vector2(600, 80), new Vector2(0, 1));

            authSubmit = Ui.Button(panel.transform, "Log in", Ui.Leaf, () => SubmitAuth(), 34);
            Ui.Place(authSubmit.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(50, 130), new Vector2(600, 84), new Vector2(0, 0));

            var note = Ui.Label(panel.transform, "The same account as the online shop. Points and backpacks are saved on this computer.", 22, Ui.Muted, TextAnchor.MiddleLeft);
            Ui.Place(note.rectTransform, new Vector2(0, 0), new Vector2(50, 80), new Vector2(600, 36), new Vector2(0, 0));
            var quit = Ui.Button(panel.transform, "Quit game", Ui.PanelLight, () => game.Quit(), 24);
            Ui.Place(quit.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(50, 24), new Vector2(180, 48), new Vector2(0, 0));
            SetAuthMode(false);
        }

        InputField MakeField(Transform parent, string placeholder, bool password, float y)
        {
            var f = Ui.Field(parent, placeholder, password);
            Ui.Place(f.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(50, y), new Vector2(600, 76), new Vector2(0, 1));
            fields.Add(f); return f;
        }

        public void SetAuthMode(bool register)
        {
            registerMode = register;
            nameField.gameObject.SetActive(register);
            ((Text)userField.placeholder).text = register ? "Email" : "Email or user name";
            passField.GetComponent<RectTransform>().anchoredPosition = new Vector2(50, register ? -540 : -440);
            authSubmit.GetComponentInChildren<Text>().text = register ? "Create my account" : "Log in";
            tabLogin.GetComponent<Image>().color = register ? Ui.PanelLight : Ui.Accent;
            tabRegister.GetComponent<Image>().color = register ? Ui.Accent : Ui.PanelLight;
            authError.text = register ? "User name: 3-20 letters, numbers or _.  Password: at least 8 characters." : "";
            authError.color = register ? Ui.Muted : new Color(1f, 0.6f, 0.5f);
        }

        public bool RegisterMode => registerMode;
        /// <summary>Sign-up: (email, user name, password). Log-in: (email or user name, password, unused).</summary>
        public void SetFields(string a, string b, string c)
        {
            if (registerMode) { userField.text = a; nameField.text = b; passField.text = c; }
            else { userField.text = a; passField.text = b; nameField.text = ""; }
        }

        public bool AuthBusy { get; private set; }

        public void SubmitAuth() { if (!AuthBusy) StartCoroutine(SubmitRoutine()); }

        /// <summary>Asks the shop server to sign up / log in (the account is the same one the shop web site uses).</summary>
        IEnumerator SubmitRoutine()
        {
            AuthBusy = true; authSubmit.interactable = false;
            var label = authSubmit.GetComponentInChildren<Text>(); string old = label.text; label.text = "Please wait...";
            authError.text = "Contacting the shop server..."; authError.color = Ui.Muted;
            string err = null;
            var routine = AccountStore.Flatten(registerMode ? AccountStore.Register(userField.text, nameField.text, passField.text, e => err = e)
                                                           : AccountStore.Login(userField.text, passField.text, e => err = e));
            while (routine.MoveNext()) yield return routine.Current;
            AuthBusy = false; authSubmit.interactable = true; label.text = old;
            if (err != null) { authError.text = err; authError.color = new Color(1f, 0.6f, 0.5f); yield break; }
            passField.text = ""; authError.text = "";
            game.OnLoggedIn();
        }

        /// <summary>True if the red message could be covered by the main button or the Quit button (used by the tests).</summary>
        public bool AuthMessageOverlapsButtons()
        {
            Rect Box(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
            var err = Box(authError.rectTransform);
            float h = authError.preferredHeight * authError.canvas.scaleFactor; err.yMin = err.yMax - Mathf.Min(err.height, h);
            return err.Overlaps(Box(authSubmit.GetComponent<RectTransform>())) || err.Overlaps(Box(authError.transform.parent.Find("Button_Quit game") as RectTransform));
        }

        public string AuthMessage => authError != null ? authError.text : "";

        public void FocusNextField()
        {
            var visible = fields.FindAll(f => f.gameObject.activeInHierarchy);
            int i = visible.FindIndex(f => f.isFocused);
            visible[(i + 1) % visible.Count].ActivateInputField();
        }

        public void ShowAuth()
        {
            HideAll(); auth.gameObject.SetActive(true);
            if (string.IsNullOrEmpty(userField.text)) userField.text = AccountStore.LastIdentifier;
            passField.text = nameField.text = "";
            SetAuthMode(false);
            (string.IsNullOrEmpty(userField.text) ? userField : passField).ActivateInputField();
        }

        void BuildSelect()
        {
            select = Screen("Select");
            var title = Ui.Label(select, "Choose your animal", 72, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1400, 100), new Vector2(0.5f, 1f));
            var sub = Ui.Label(select, "The other two animals will walk around the valley as NPCs.", 30, Ui.Cream, TextAnchor.MiddleCenter);
            Ui.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(1400, 50), new Vector2(0.5f, 1f));
            var sh = sub.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f);
            var sh2 = title.gameObject.AddComponent<Shadow>(); sh2.effectColor = new Color(0, 0, 0, 0.8f); sh2.effectDistance = new Vector2(3, -3);

            selectName = Ui.Label(select, "", 28, Ui.Cream, TextAnchor.MiddleLeft);
            Ui.Place(selectName.rectTransform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(600, 44), new Vector2(0, 1));
            var logout = Ui.Button(select, "Log out", Ui.PanelLight, () => game.Logout(), 26);
            Ui.Place(logout.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(200, 56), new Vector2(1, 1));

            float x0 = -(3 * 470 + 2 * 24) / 2f + 235f; int i = 0;
            foreach (var kind in AnimalDef.Kinds)
            {
                var def = AnimalDef.Get(kind);
                var frame = Ui.Box(select, "Card_" + kind, new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0f));
                Ui.Place(frame.rectTransform, new Vector2(0.5f, 0f), new Vector2(x0 + i * 494, 190), new Vector2(470, 400), new Vector2(0.5f, 0f));
                cardFrames[kind] = frame;
                var card = Ui.Box(frame.transform, "Card", Ui.Panel); Ui.Stretch(card.rectTransform, 6, 6, 6, 6);
                var btn = card.gameObject.AddComponent<Button>(); btn.targetGraphic = card; var k = kind; btn.onClick.AddListener(() => game.SelectStage(k));
                var bc = btn.colors; bc.highlightedColor = new Color(1.25f, 1.25f, 1.25f); bc.pressedColor = new Color(0.85f, 0.85f, 0.85f); btn.colors = bc;

                var name = Ui.Label(card.transform, def.Name, 50, def.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
                Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(28, -16), new Vector2(400, 60), new Vector2(0, 1));
                var tag = Ui.Label(card.transform, def.CanAttack ? "Can fight" : "Peaceful - cannot attack", 21, def.CanAttack ? Ui.Gold : Ui.Leaf, TextAnchor.UpperRight, FontStyle.Bold);
                Ui.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(-24, -30), new Vector2(330, 36), new Vector2(1, 1));
                var desc = Ui.Label(card.transform, def.Description, 23, Ui.Muted, TextAnchor.UpperLeft);
                Ui.Place(desc.rectTransform, new Vector2(0, 1), new Vector2(28, -84), new Vector2(414, 96), new Vector2(0, 1));

                StatRow(card.transform, "Health", def.MaxHealth / 200f, new Color(0.90f, 0.35f, 0.32f), -190, $"{def.MaxHealth:0}");
                StatRow(card.transform, "Stamina", def.MaxStamina / 150f, new Color(0.45f, 0.78f, 0.40f), -232, $"{def.MaxStamina:0}");
                StatRow(card.transform, "Speed", def.RunSpeed / 20f, new Color(0.40f, 0.65f, 0.95f), -274, $"{def.RunSpeed:0}");
                StatRow(card.transform, "Attack", def.Damage / 25f, new Color(0.95f, 0.65f, 0.25f), -316, def.CanAttack ? $"{def.Damage:0}" : "none");
                i++;
            }

            playButton = Ui.Button(select, "Play", Ui.Leaf, () => game.StartPlaying(Selected), 46);
            Ui.Place(playButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(520, 96), new Vector2(0.5f, 0f));
            selectPlayBtnLabel = playButton.GetComponentInChildren<Text>();
        }

        void StatRow(Transform parent, string label, float fraction, Color color, float y, string valueText)
        {
            var l = Ui.Label(parent, label, 24, Ui.Cream, TextAnchor.MiddleLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(28, y), new Vector2(120, 34), new Vector2(0, 1));
            var fill = Ui.Bar(parent, color, new Color(0, 0, 0, 0.45f), out var back);
            Ui.Place(back.rectTransform, new Vector2(0, 1), new Vector2(150, y - 4), new Vector2(210, 26), new Vector2(0, 1));
            Ui.SetFraction(fill, Mathf.Clamp(fraction, 0.04f, 1f));
            var v = Ui.Label(parent, valueText, 24, Ui.Cream, TextAnchor.MiddleRight);
            Ui.Place(v.rectTransform, new Vector2(1, 1), new Vector2(-26, y), new Vector2(90, 34), new Vector2(1, 1));
        }

        public void ShowSelect(AnimalKind preselect)
        {
            HideAll(); select.gameObject.SetActive(true);
            selectName.text = AccountStore.Current != null ? "Signed in as  " + AccountStore.Current.username : "";
            SetSelected(preselect);
        }

        public void SetSelected(AnimalKind kind)
        {
            Selected = kind;
            foreach (var kv in cardFrames) kv.Value.color = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, kv.Key == kind ? 1f : 0f);
            selectPlayBtnLabel.text = "Play as the " + AnimalDef.Get(kind).Name;
        }

        void BuildHud()
        {
            hud = Screen("Hud");
            var panel = Ui.Box(hud, "StatusPanel", Ui.Panel);
            Ui.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(30, -30), new Vector2(560, 190), new Vector2(0, 1));
            nameText = Ui.Label(panel.transform, "", 32, Ui.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Place(nameText.rectTransform, new Vector2(0, 1), new Vector2(24, -12), new Vector2(510, 44), new Vector2(0, 1));
            healthFill = Ui.Bar(panel.transform, new Color(0.90f, 0.33f, 0.30f), new Color(0, 0, 0, 0.5f), out var hb);
            Ui.Place(hb.rectTransform, new Vector2(0, 1), new Vector2(24, -64), new Vector2(512, 34), new Vector2(0, 1));
            healthText = Ui.Label(hb.transform, "", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(healthText.rectTransform);
            staminaFill = Ui.Bar(panel.transform, new Color(0.48f, 0.80f, 0.35f), new Color(0, 0, 0, 0.5f), out var sb);
            Ui.Place(sb.rectTransform, new Vector2(0, 1), new Vector2(24, -108), new Vector2(512, 34), new Vector2(0, 1));
            staminaText = Ui.Label(sb.transform, "", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(staminaText.rectTransform);
            statsText = Ui.Label(panel.transform, "", 22, Ui.Muted, TextAnchor.MiddleLeft);
            Ui.Place(statsText.rectTransform, new Vector2(0, 1), new Vector2(24, -150), new Vector2(512, 32), new Vector2(0, 1));

            for (int i = 0; i < 9; i++)
            {
                var slot = Ui.Box(hud, "Hot" + i, Ui.Panel);
                Ui.Place(slot.rectTransform, new Vector2(0.5f, 0), new Vector2((i - 4) * 92, 28), new Vector2(84, 84), new Vector2(0.5f, 0));
                hotIcon[i] = Ui.Box(slot.transform, "Icon", Color.clear); Ui.Stretch(hotIcon[i].rectTransform, 10, 10, 10, 10);
                hotLetter[i] = Ui.Label(hotIcon[i].transform, "", 36, new Color(0.1f, 0.12f, 0.08f), TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(hotLetter[i].rectTransform);
                var key = Ui.Label(slot.transform, (i + 1).ToString(), 20, Ui.Muted, TextAnchor.UpperLeft);
                Ui.Place(key.rectTransform, new Vector2(0, 1), new Vector2(7, -4), new Vector2(30, 26), new Vector2(0, 1));
                hotCount[i] = Ui.Label(slot.transform, "", 24, Ui.Cream, TextAnchor.LowerRight, FontStyle.Bold);
                Ui.Place(hotCount[i].rectTransform, new Vector2(1, 0), new Vector2(-8, 4), new Vector2(60, 30), new Vector2(1, 0));
            }

            clockText = Ui.Label(hud, "", 34, Ui.Cream, TextAnchor.MiddleRight, FontStyle.Bold);
            Ui.Place(clockText.rectTransform, new Vector2(1, 1), new Vector2(-36, -34), new Vector2(420, 50), new Vector2(1, 1));
            pointsText = Ui.Label(hud, "", 30, Ui.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            Ui.Place(pointsText.rectTransform, new Vector2(1, 1), new Vector2(-36, -84), new Vector2(420, 44), new Vector2(1, 1));
            var ps = pointsText.gameObject.AddComponent<Shadow>(); ps.effectColor = new Color(0, 0, 0, 0.9f); ps.effectDistance = new Vector2(2, -2);
            var cs = clockText.gameObject.AddComponent<Shadow>(); cs.effectColor = new Color(0, 0, 0, 0.9f); cs.effectDistance = new Vector2(2, -2);

            var help = Ui.Label(hud, "WASD move   Shift run   Space jump   F or click attack   I backpack   Esc menu", 22, Ui.Cream, TextAnchor.LowerLeft);
            Ui.Place(help.rectTransform, new Vector2(0, 0), new Vector2(30, 20), new Vector2(900, 34), new Vector2(0, 0));
            var hs = help.gameObject.AddComponent<Shadow>(); hs.effectColor = new Color(0, 0, 0, 0.9f);

            hintText = Ui.Label(hud, "", 36, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Place(hintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(1300, 60));
            var hts = hintText.gameObject.AddComponent<Shadow>(); hts.effectColor = new Color(0, 0, 0, 0.9f); hts.effectDistance = new Vector2(2, -2);
        }

        void BuildToasts()
        {
            toastRoot = Ui.Rect(canvas.transform, "Toasts"); Ui.Stretch(toastRoot);
        }

        public void SetPoints(int points) { if (pointsText != null) pointsText.text = "Points  " + points; }

        /// <summary>The day / night clock in the top right corner.</summary>
        public void SetClock(string text, bool night)
        {
            if (clockText == null) return;
            clockText.text = text; clockText.color = night ? new Color(0.62f, 0.72f, 1f) : new Color(1f, 0.90f, 0.55f);
        }

        public void ShowHud() { HideAll(); ClearNotices(); hud.gameObject.SetActive(true); }

        void ClearNotices() { foreach (var n in notices) if (n.root != null) Destroy(n.root.gameObject); notices.Clear(); }

        /// <summary>A small icon that shows where an NPC that just noticed the player is (above it, or on the screen edge pointing to it).</summary>
        public void AddNotice(Animal npc, bool hostile)
        {
            if (npc == null) return;
            AddIcon(npc.transform, npc, "!", hostile ? Ui.Bad : Ui.Gold, npc.Def.ModelHeight + 2.2f, false);
        }

        /// <summary>A marker that stays until it is removed (used for the merchant), with an arrow at the screen edge when it is off-screen.</summary>
        public void AddMarker(Transform target, string symbol, Color color, float height) => AddIcon(target, null, symbol, color, height, true);

        public void RemoveMarker(Transform target)
        {
            for (int i = notices.Count - 1; i >= 0; i--)
                if (notices[i].persistent && notices[i].target == target) { if (notices[i].root != null) Destroy(notices[i].root.gameObject); notices.RemoveAt(i); }
        }

        void AddIcon(Transform target, Animal npc, string symbol, Color color, float height, bool persistent)
        {
            if (target == null || hud == null) return;
            var item = notices.Find(n => n.target == target && n.persistent == persistent);
            if (item == null)
            {
                if (!persistent && notices.FindAll(n => !n.persistent).Count >= 8) { var old = notices.Find(n => !n.persistent); Destroy(old.root.gameObject); notices.Remove(old); }
                item = new NoticeItem { target = target, persistent = persistent };
                item.root = Ui.Rect(hud, "Notice"); Ui.Place(item.root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60), new Vector2(0.5f, 0.5f));
                item.bg = Ui.Box(item.root, "Bg", color); Ui.Stretch(item.bg.rectTransform);
                item.mark = Ui.Label(item.bg.transform, symbol, 44, new Color(0.12f, 0.08f, 0.06f), TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(item.mark.rectTransform);
                item.arrow = Ui.Label(item.root, ">", 44, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Place(item.arrow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 50), new Vector2(0.5f, 0.5f));
                notices.Add(item);
            }
            item.npc = npc; item.born = Time.unscaledTime; item.height = height; item.color = color; item.mark.text = symbol; item.bg.color = color;
        }

        void TickNotices()
        {
            var cam = Camera.main; if (cam == null) { ClearNotices(); return; }
            float marginX = 0.06f, marginY = 0.16f;
            for (int i = notices.Count - 1; i >= 0; i--)
            {
                var n = notices[i]; float age = Time.unscaledTime - n.born;
                if (n.target == null || (n.npc != null && !n.npc.Alive) || (!n.persistent && age > NoticeSeconds)) { if (n.root != null) Destroy(n.root.gameObject); notices.RemoveAt(i); continue; }
                var vp = cam.WorldToViewportPoint(n.target.position + Vector3.up * n.height);
                bool behind = vp.z < 0f;
                if (behind) { vp.x = 1f - vp.x; vp.y = 1f - vp.y; }
                var off = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                float hx = 0.5f - marginX, hy = 0.5f - marginY;
                bool onScreen = !behind && Mathf.Abs(off.x) < hx && Mathf.Abs(off.y) < hy;
                if (!onScreen)
                {
                    if (off.sqrMagnitude < 1e-6f) off = Vector2.down;
                    off *= Mathf.Min(hx / Mathf.Max(0.0001f, Mathf.Abs(off.x)), hy / Mathf.Max(0.0001f, Mathf.Abs(off.y)));
                }
                n.root.anchorMin = n.root.anchorMax = off + new Vector2(0.5f, 0.5f); n.root.anchoredPosition = Vector2.zero;
                n.arrow.gameObject.SetActive(!onScreen);
                if (!onScreen)
                {
                    float ang = Mathf.Atan2(off.y * 1080f, off.x * 1920f);
                    n.arrow.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 46f;
                    n.arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
                    n.arrow.color = n.color;
                }
                float pop = Mathf.Clamp01(age / 0.15f), pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 9f);
                n.root.localScale = Vector3.one * (Mathf.Lerp(0.3f, 1f, pop) * pulse);
                float al = n.persistent ? 1f : Mathf.Clamp01((NoticeSeconds - age) / 0.8f);
                var c = n.bg.color; c.a = al; n.bg.color = c; var m = n.mark.color; m.a = al; n.mark.color = m; var ac = n.arrow.color; ac.a = al; n.arrow.color = ac;
            }
        }

        public void Hint(string text, float seconds = 2.5f) { hintText.text = text; hintUntil = Time.unscaledTime + seconds; }

        public void Toast(string text)
        {
            var t = Ui.Label(toastRoot, text, 30, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1200, 44), new Vector2(0.5f, 1f));
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.9f); sh.effectDistance = new Vector2(2, -2);
            toasts.Add(new ToastItem { text = t, born = Time.unscaledTime });
            if (toasts.Count > 5) { Destroy(toasts[0].text.gameObject); toasts.RemoveAt(0); }
        }

        /// <summary>Called every frame while playing.</summary>
        public void Tick(Animal p, Inventory inv)
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - toasts[i].born;
                if (age > 3.6f) { Destroy(toasts[i].text.gameObject); toasts.RemoveAt(i); }
            }
            for (int i = 0; i < toasts.Count; i++)
            {
                var rt = toasts[i].text.rectTransform; int fromTop = toasts.Count - 1 - i;
                rt.anchoredPosition = new Vector2(0, -40 - fromTop * 46);
                float age = Time.unscaledTime - toasts[i].born;
                var c = toasts[i].text.color; c.a = Mathf.Clamp01((3.6f - age) / 0.8f); toasts[i].text.color = c;
            }
            if (hintText != null && Time.unscaledTime > hintUntil) hintText.text = "";

            if (p == null || !hud.gameObject.activeSelf) { if (notices.Count > 0 && (p == null || !p.Alive)) ClearNotices(); return; }
            TickNotices(); TickBuffs(p);
            nameText.text = $"{AccountStore.Current?.username ?? p.DisplayName}  the {p.Def.Name}";
            Ui.SetFraction(healthFill, p.Health / p.MaxHealth);
            healthText.text = $"Health  {Mathf.CeilToInt(p.Health)} / {p.MaxHealth:0}";
            Ui.SetFraction(staminaFill, p.Stamina / p.Def.MaxStamina);
            staminaFill.color = p.Exhausted ? new Color(0.95f, 0.60f, 0.25f) : new Color(0.48f, 0.80f, 0.35f);
            staminaText.text = p.Exhausted ? "Out of breath..." : $"Stamina  {Mathf.CeilToInt(p.Stamina)} / {p.Def.MaxStamina:0}";
            statsText.text = $"Walk {p.Def.WalkSpeed:0}   Run {p.Def.RunSpeed:0}   " + (p.Def.CanAttack ? $"Bite {p.Def.Damage:0}" : "Peaceful");
            if (inv != null) RefreshHotbar(inv);
        }

        void RefreshHotbar(Inventory inv)
        {
            for (int i = 0; i < 9; i++)
            {
                var kind = inv.Kind[i];
                hotIcon[i].color = kind.HasValue ? ItemDef.Get(kind.Value).Color : Color.clear;
                hotLetter[i].text = kind.HasValue ? ItemDef.Get(kind.Value).Letter : "";
                hotCount[i].text = kind.HasValue && inv.Count[i] > 1 ? inv.Count[i].ToString() : "";
            }
        }

        void BuildInventory()
        {
            inventoryPanel = Screen("Inventory");
            var dim = Ui.Box(inventoryPanel, "Dim", new Color(0, 0, 0, 0.45f), false); Ui.Stretch(dim.rectTransform);
            var panel = Ui.Box(inventoryPanel, "Panel", Ui.Panel);
            Ui.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 760));
            var title = Ui.Label(panel.transform, "Backpack", 56, Ui.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(40, -24), new Vector2(500, 70), new Vector2(0, 1));
            var close = Ui.Button(panel.transform, "Close  (I)", Ui.PanelLight, () => game.ToggleInventory(), 26);
            Ui.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(200, 56), new Vector2(1, 1));

            for (int i = 0; i < Tuning.InventorySlots; i++)
            {
                int col = i % 4, row = i / 4; int idx = i;
                var bg = Ui.Box(panel.transform, "Slot" + i, Ui.PanelLight);
                Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(40 + col * 132, -120 - row * 132), new Vector2(120, 120), new Vector2(0, 1));
                var b = bg.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => SelectSlot(idx));
                slotBg[i] = bg;
                slotIcon[i] = Ui.Box(bg.transform, "Icon", Color.clear); Ui.Stretch(slotIcon[i].rectTransform, 22, 22, 22, 22);
                slotLetter[i] = Ui.Label(slotIcon[i].transform, "", 44, new Color(0.1f, 0.12f, 0.08f), TextAnchor.MiddleCenter, FontStyle.Bold); Ui.Stretch(slotLetter[i].rectTransform);
                slotCount[i] = Ui.Label(bg.transform, "", 28, Ui.Cream, TextAnchor.LowerRight, FontStyle.Bold);
                Ui.Place(slotCount[i].rectTransform, new Vector2(1, 0), new Vector2(-8, 4), new Vector2(70, 34), new Vector2(1, 0));
            }

            var side = Ui.Box(panel.transform, "Details", new Color(0, 0, 0, 0.25f));
            Ui.Place(side.rectTransform, new Vector2(1, 1), new Vector2(-36, -120), new Vector2(560, 590), new Vector2(1, 1));
            detailName = Ui.Label(side.transform, "Select an item", 40, Ui.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            Ui.Place(detailName.rectTransform, new Vector2(0, 1), new Vector2(26, -20), new Vector2(510, 52), new Vector2(0, 1));
            detailText = Ui.Label(side.transform, "Click a slot to see what it does.", 26, Ui.Cream, TextAnchor.UpperLeft);
            Ui.Place(detailText.rectTransform, new Vector2(0, 1), new Vector2(26, -76), new Vector2(510, 80), new Vector2(0, 1));
            detailEffect = Ui.Label(side.transform, "", 26, Ui.Leaf, TextAnchor.UpperLeft, FontStyle.Bold);
            Ui.Place(detailEffect.rectTransform, new Vector2(0, 1), new Vector2(26, -150), new Vector2(510, 40), new Vector2(0, 1));
            eatButton = Ui.Button(side.transform, "Eat", Ui.Leaf, () => game.UseSlot(selectedSlot), 30);
            Ui.Place(eatButton.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(26, -200), new Vector2(240, 62), new Vector2(0, 1));
            dropButton = Ui.Button(side.transform, "Drop", Ui.PanelLight, () => game.DropSlot(selectedSlot), 30);
            Ui.Place(dropButton.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(286, -200), new Vector2(240, 62), new Vector2(0, 1));
            invStats = Ui.Label(side.transform, "", 25, Ui.Cream, TextAnchor.UpperLeft);
            Ui.Place(invStats.rectTransform, new Vector2(0, 1), new Vector2(26, -300), new Vector2(510, 270), new Vector2(0, 1));
        }

        public void ShowInventory(bool show, Animal p, Inventory inv)
        {
            inventoryPanel.gameObject.SetActive(show);
            hud.gameObject.SetActive(!show);
            if (show) { RefreshInventory(p, inv); if (selectedSlot < 0 || inv.Kind[selectedSlot] == null) selectedSlot = FirstFilled(inv); RefreshDetails(inv, p); }
        }

        int FirstFilled(Inventory inv) { for (int i = 0; i < inv.Kind.Length; i++) if (inv.Kind[i] != null) return i; return -1; }

        void SelectSlot(int i) { selectedSlot = i; RefreshDetails(game.Inventory, game.Player); }
        public int SelectedSlot => selectedSlot;

        public void RefreshInventory(Animal p, Inventory inv)
        {
            for (int i = 0; i < Tuning.InventorySlots; i++)
            {
                var kind = inv.Kind[i];
                slotIcon[i].color = kind.HasValue ? ItemDef.Get(kind.Value).Color : Color.clear;
                slotLetter[i].text = kind.HasValue ? ItemDef.Get(kind.Value).Letter : "";
                slotCount[i].text = kind.HasValue && inv.Count[i] > 1 ? inv.Count[i].ToString() : "";
                slotBg[i].color = i == selectedSlot ? new Color(0.35f, 0.55f, 0.35f, 1f) : Ui.PanelLight;
            }
        }

        void RefreshDetails(Inventory inv, Animal p)
        {
            RefreshInventory(p, inv);
            bool has = selectedSlot >= 0 && selectedSlot < inv.Kind.Length && inv.Kind[selectedSlot] != null;
            if (has)
            {
                var d = ItemDef.Get(inv.Kind[selectedSlot].Value);
                detailName.text = $"{d.Name}  x{inv.Count[selectedSlot]}"; detailText.text = d.Description;
                detailEffect.text = d.IsPotion ? d.Effect : (d.Health > 0 ? $"+{d.Health:0} health   " : "") + (d.Stamina > 0 ? $"+{d.Stamina:0} stamina" : "");
            }
            else { detailName.text = "Select an item"; detailText.text = "Click a slot to see what it does."; detailEffect.text = ""; }
            eatButton.interactable = has; dropButton.interactable = has;
            if (p != null)
                invStats.text = $"{p.Def.Name} stats\nHealth {Mathf.CeilToInt(p.Health)} / {p.MaxHealth:0}\nStamina {Mathf.CeilToInt(p.Stamina)} / {p.Def.MaxStamina:0}\n" +
                                $"Walk speed {p.Def.WalkSpeed:0}   Run speed {p.Def.RunSpeed:0}\n" + (p.Def.CanAttack ? $"Attack {p.Def.Damage:0}   Range {p.Def.AttackRange:0.#}" : "Attack  none (peaceful)") +
                                $"\nItems carried: {inv.Total}";
        }

        public void InventoryChanged(Animal p, Inventory inv) { if (InventoryVisible) RefreshDetails(inv, p); }

        void BuildPause()
        {
            pause = Screen("Pause");
            var dim = Ui.Box(pause, "Dim", new Color(0, 0, 0, 0.5f), false); Ui.Stretch(dim.rectTransform);
            var panel = Ui.Box(pause, "Panel", Ui.Panel);
            Ui.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 640));
            var t = Ui.Label(panel.transform, "Paused", 64, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(560, 90), new Vector2(0.5f, 1f));
            string[] names = { "Resume", "Change animal", "Log out", "Quit game" };
            Color[] colors = { Ui.Leaf, Ui.Accent, Ui.PanelLight, Ui.PanelLight };
            UnityEngine.Events.UnityAction[] actions = { () => game.TogglePause(), () => game.ChangeAnimal(), () => game.Logout(), () => game.Quit() };
            for (int i = 0; i < 4; i++)
            {
                var b = Ui.Button(panel.transform, names[i], colors[i], actions[i], 34);
                Ui.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0, -150 - i * 110), new Vector2(480, 86), new Vector2(0.5f, 1f));
            }
        }

        public void ShowPause(bool show) { pause.gameObject.SetActive(show); }

        void BuildDeath()
        {
            death = Screen("Death");
            var tint = Ui.Box(death, "Tint", new Color(0.35f, 0.04f, 0.04f, 0.45f), false); Ui.Stretch(tint.rectTransform);
            var t = Ui.Label(death, "You fainted...", 90, Ui.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 130));
            deathText = Ui.Label(death, "", 40, Ui.Cream, TextAnchor.MiddleCenter);
            Ui.Place(deathText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1400, 60));
        }

        public void ShowDeath(bool show, string text = "") { death.gameObject.SetActive(show); if (show) deathText.text = text; }
        public void SetDeathText(string text) { if (deathText != null) deathText.text = text; }
    }
}

