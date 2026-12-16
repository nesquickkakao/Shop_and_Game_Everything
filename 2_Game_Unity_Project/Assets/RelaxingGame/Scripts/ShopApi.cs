using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace RelaxingGame
{
    /// <summary>The answer of the shop server to a sign-up or a log-in.</summary>
    public class AuthResult
    {
        public bool Ok;
        public string Error;
        public int UserId;
        public string Username, Email, Token;
        /// <summary>The player's game points as the shop's database has them (earned in the game, bought in the shop).</summary>
        public int GamePoints;
    }

    /// <summary>The answer of the shop server about the player's game points.</summary>
    public class PointsResult
    {
        public bool Ok;
        public int Points;
        /// <summary>The server said no (for example: not enough points).</summary>
        public bool Rejected;
        /// <summary>The server could not be reached; the change is kept and sent later.</summary>
        public bool Offline;
        public string Error;
    }

    /// <summary>Where the accounts live. The real one is the shop's Web API; the tests use a fake one.</summary>
    public interface IAuthBackend
    {
        IEnumerator Register(string email, string username, string password, Action<AuthResult> done);
        /// <summary>"identifier" is the e-mail address or the user name.</summary>
        IEnumerator Login(string identifier, string password, Action<AuthResult> done);
        /// <summary>The game points of the logged-in player (the shop sells them too).</summary>
        IEnumerator GetPoints(string token, Action<PointsResult> done);
        /// <summary>Adds (earned) or takes (spent) game points on the server and returns the new total.</summary>
        IEnumerator AdjustPoints(string token, int delta, Action<PointsResult> done);
    }

    /// <summary>
    /// Talks to the shop's back end (ASP.NET Web API), so one account works in the shop and in the game.
    /// The address is http://localhost:5007 unless the file server.txt next to the game (or the Unity project folder) names another one.
    /// </summary>
    public class ApiBackend : IAuthBackend
    {
        public const string DefaultUrl = "http://localhost:5007";
        static string baseUrl;

        public static string BaseUrl
        {
            get
            {
                if (baseUrl != null) return baseUrl;
                baseUrl = DefaultUrl;
                try
                {
                    string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "server.txt"));
                    if (File.Exists(file)) { var line = File.ReadAllText(file).Trim(); if (line.StartsWith("http")) baseUrl = line.TrimEnd('/'); }
                }
                catch (Exception) {  }
                return baseUrl;
            }
        }

        [Serializable] class RegisterBody { public string email, username, password; }
        [Serializable] class LoginBody { public string email, password; }
        [Serializable] class AuthResponse { public int userId; public string username, email, token; public int gamePoints; }
        [Serializable] class PointsBody { public int points; }
        [Serializable] class DeltaBody { public int delta; }

        public IEnumerator Register(string email, string username, string password, Action<AuthResult> done)
            => Post("/api/Auth/register", JsonUtility.ToJson(new RegisterBody { email = email, username = username, password = password }), done);

        public IEnumerator Login(string identifier, string password, Action<AuthResult> done)
            => Post("/api/Auth/login", JsonUtility.ToJson(new LoginBody { email = identifier, password = password }), done);

        static IEnumerator Post(string path, string json, Action<AuthResult> done)
        {
            using var request = new UnityWebRequest(BaseUrl + path, "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 12;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                done(new AuthResult { Error = $"Cannot reach the shop server at {BaseUrl}. Start the shop back end and try again." });
                yield break;
            }
            string text = request.downloadHandler != null ? request.downloadHandler.text : "";
            if (request.responseCode == 200 || request.responseCode == 201)
            {
                var r = JsonUtility.FromJson<AuthResponse>(text);
                if (r == null || string.IsNullOrEmpty(r.token)) { done(new AuthResult { Error = "The shop server sent an answer the game does not understand." }); yield break; }
                done(new AuthResult { Ok = true, UserId = r.userId, Username = r.username, Email = r.email, Token = r.token, GamePoints = r.gamePoints });
                yield break;
            }
            done(new AuthResult { Error = ErrorText(request.responseCode, text) });
        }

        public IEnumerator GetPoints(string token, Action<PointsResult> done) => PointsCall("GET", "/api/Game/points", null, token, done);

        public IEnumerator AdjustPoints(string token, int delta, Action<PointsResult> done)
            => PointsCall("POST", "/api/Game/points", JsonUtility.ToJson(new DeltaBody { delta = delta }), token, done);

        static IEnumerator PointsCall(string method, string path, string json, string token, Action<PointsResult> done)
        {
            using var request = new UnityWebRequest(BaseUrl + path, method);
            if (json != null) { request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)); request.SetRequestHeader("Content-Type", "application/json"); }
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.ConnectionError) { done(new PointsResult { Offline = true, Error = "Cannot reach the shop server." }); yield break; }
            string text = request.downloadHandler != null ? request.downloadHandler.text : "";
            if (request.responseCode == 200) { var b = JsonUtility.FromJson<PointsBody>(text); done(new PointsResult { Ok = true, Points = b != null ? b.points : 0 }); yield break; }
            done(new PointsResult { Rejected = request.responseCode == 400 || request.responseCode == 409, Error = ErrorText(request.responseCode, text) });
        }

        /// <summary>The server answers {"message": "..."} or a validation list; pull out the first readable sentence.</summary>
        static string ErrorText(long code, string body)
        {
            var m = Regex.Match(body ?? "", "\"message\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (!m.Success) m = Regex.Match(body ?? "", "\"errors\"\\s*:\\s*\\{[^\\[]*\\[\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (m.Success) return m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
            return code == 401 ? "Wrong e-mail, user name or password." : $"The shop server answered with error {code}.";
        }
    }
}
