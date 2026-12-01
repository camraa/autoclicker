using System;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoClic;

/// <summary>
/// Prévient quand une nouvelle version est publiée dans les Releases GitHub du dépôt (public : rien à régler).
/// Ne télécharge rien tout seul : ouvre seulement la page de la Release.
/// </summary>
internal static class Updates
{
    public const string Repo = "camraa/autoclicker";
    public const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";

    public static Version Current => ParseVersion(Application.ProductVersion) ?? new Version(0, 0, 0);

    /// <summary>« v2.6.2 », « 2.6.2 » ou « 2.6.2.0 » -> 2.6.2 ; autre chose -> null.</summary>
    public static Version ParseVersion(string text)
    {
        var m = Regex.Match(text ?? "", @"(\d+)\.(\d+)\.(\d+)");
        return m.Success
            ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value))
            : null;
    }

    /// <summary>Le « tag_name » de la réponse de l'API GitHub (releases/latest) ; null s'il n'y en a pas.</summary>
    public static string LatestTag(string json)
    {
        var m = Regex.Match(json ?? "", "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        return m.Success ? m.Groups[1].Value : null;
    }

    public static bool IsNewer(Version latest, Version current) => latest != null && current != null && latest > current;

    /// <summary>Dernière version publiée ; null si GitHub ne répond pas (hors ligne, limite de l'API...).</summary>
    public static async Task<Version> FetchLatestAsync()
    {
        try
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AutoClic/" + Current);
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            string json = await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/latest").ConfigureAwait(false);
            return ParseVersion(LatestTag(json));
        }
        catch (Exception ex)
        {
            Log.Info("Mise à jour : vérification impossible (" + ex.GetBaseException().Message + ")");
            return null;
        }
    }
}
