using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RelaxingGame
{
    [Serializable] public class SavedItem { public int kind; public int count; }
    [Serializable] public class SavedBag { public List<SavedItem> items = new List<SavedItem>(); }

    /// <summary>
    /// A player. The account itself (e-mail, user name, password) lives in the shop's database and is the same one the shop web site uses;
    /// this only holds what the game remembers on this computer for that account: points, backpacks and so on.
    /// </summary>
    [Serializable]
    public class Account
    {
        public int userId;
        public string username;
        public string email;
        public string created;
        public int lastAnimal = -1;
        public int timesPlayed;
        public int points;
        public int nightsSurvived;
        /// <summary>Points earned or spent while the shop server could not be reached; they are sent as soon as it can.</summary>
        public int pendingDelta;
        public List<SavedItem> items = new List<SavedItem>();
        public List<SavedBag> bags = new List<SavedBag>();

        /// <summary>The login token the shop server gave us. Kept in memory only, never written to disk.</summary>
        [NonSerialized] public string token;

        /// <summary>The backpack of one character (every animal keeps its own).</summary>
        public List<SavedItem> Bag(AnimalKind kind)
        {
            while (bags.Count < 3) bags.Add(new SavedBag());
            if (items != null && items.Count > 0)
            {
                int owner = lastAnimal >= 0 && lastAnimal < 3 ? lastAnimal : 0;
                bags[owner].items = items; items = new List<SavedItem>();
            }
            return bags[(int)kind].items;
        }

        public void SetBag(AnimalKind kind, List<SavedItem> value) { Bag(kind); bags[(int)kind].items = value ?? new List<SavedItem>(); }
    }

    [Serializable] class AccountFile { public List<Account> accounts = new List<Account>(); }

    /// <summary>
    /// Sign up and log in go through the shop's back end (<see cref="IAuthBackend"/>), so an account made in the shop works in the game
    /// and an account made in the game works in the shop. Passwords are never stored by the game.
    /// </summary>
    public static class AccountStore
    {
        /// <summary>Tests set this to use a throw-away file.</summary>
        public static string PathOverride;
        /// <summary>Where the accounts live. The shop's Web API by default; the tests swap in a fake.</summary>
        public static IAuthBackend Backend = new ApiBackend();
        public static Account Current { get; private set; }
        /// <summary>The e-mail or user name that was used last, to pre-fill the sign-in screen.</summary>
        public static string LastIdentifier = "";

        static AccountFile data;

        static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "accounts.json");

        static void Load()
        {
            if (data != null) return;
            try { data = File.Exists(FilePath) ? JsonUtility.FromJson<AccountFile>(File.ReadAllText(FilePath)) : null; }
            catch (Exception e) { Debug.LogWarning("Could not read accounts: " + e.Message); }
            data ??= new AccountFile();
        }

        public static void ResetCache() { data = null; Current = null; }

        static void Write()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e) { Debug.LogWarning("Could not save accounts: " + e.Message); }
        }

        public static string ValidateUsername(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Please choose a user name.";
            name = name.Trim();
            if (name.Length < 3 || name.Length > 20) return "The user name must have 3 to 20 characters.";
            foreach (char c in name) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) return "Use only letters, numbers and _ in the user name.";
            return null;
        }

        public static string ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return "Please enter your e-mail address.";
            if (!Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return "That does not look like an e-mail address.";
            return null;
        }

        public static string ValidatePassword(string password)
            => string.IsNullOrEmpty(password) || password.Length < 8 ? "The password must have at least 8 characters." : null;

        /// <summary>Runs nested coroutines without waiting a frame between them, so an instant answer finishes at once.</summary>
        public static IEnumerator Flatten(IEnumerator root)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(root);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) stack.Push(inner); else yield return top.Current;
            }
        }

        /// <summary>Creates the account in the shop's database and logs in. done gets an error text, or null when it worked.</summary>
        public static IEnumerator Register(string email, string username, string password, Action<string> done)
        {
            Load();
            string err = ValidateEmail(email) ?? ValidateUsername(username) ?? ValidatePassword(password);
            if (err != null) { done(err); yield break; }
            AuthResult result = null;
            yield return Backend.Register(email.Trim(), username.Trim(), password, r => result = r);
            done(Finish(result));
        }

        /// <summary>Logs in with the e-mail address or the user name. done gets an error text, or null when it worked.</summary>
        public static IEnumerator Login(string identifier, string password, Action<string> done)
        {
            Load();
            if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrEmpty(password)) { done("Enter your e-mail or user name and your password."); yield break; }
            AuthResult result = null;
            yield return Backend.Login(identifier.Trim(), password, r => result = r);
            done(Finish(result));
        }

        static string Finish(AuthResult result)
        {
            if (result == null) return "The shop server did not answer.";
            if (!result.Ok) return result.Error ?? "Could not log in.";
            var account = data.accounts.Find(a => a.userId == result.UserId);
            if (account == null) { account = new Account { userId = result.UserId, created = DateTime.UtcNow.ToString("o") }; data.accounts.Add(account); }
            account.username = result.Username; account.email = result.Email; account.token = result.Token;
            account.points = result.GamePoints + account.pendingDelta;
            Current = account; LastIdentifier = result.Username;
            Write();
            return null;
        }

        /// <summary>
        /// Sends a change of the game points to the shop server (delta = 0 only asks for the real total) together with anything that
        /// could not be sent earlier. The server's total replaces the local one.
        /// </summary>
        public static IEnumerator SyncPoints(int delta, Action<PointsResult> done)
        {
            var account = Current;
            if (account == null || string.IsNullOrEmpty(account.token)) { done(new PointsResult { Offline = true, Error = "Not logged in." }); yield break; }
            int total = account.pendingDelta + delta;
            PointsResult result = null;
            yield return total == 0 ? Backend.GetPoints(account.token, r => result = r) : Backend.AdjustPoints(account.token, total, r => result = r);
            if (result == null) result = new PointsResult { Offline = true };
            if (result.Ok) { account.pendingDelta = 0; account.points = result.Points; }
            else if (result.Offline) account.pendingDelta = total;
            else if (result.Rejected)
            {
                account.pendingDelta = 0;
                PointsResult truth = null;
                yield return Backend.GetPoints(account.token, r => truth = r);
                if (truth != null && truth.Ok) account.points = truth.Points;
            }
            Save();
            done(result);
        }

        public static void Logout() { Save(); if (Current != null) Current.token = null; Current = null; }
        public static void Save() { if (data != null && Current != null) Write(); }
        public static int Count { get { Load(); return data.accounts.Count; } }
    }
}
