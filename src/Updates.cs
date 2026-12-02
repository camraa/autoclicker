using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoClic;

/// <summary>
/// Mises à jour depuis les Releases GitHub du dépôt (public : rien à régler).
/// Rien n'est installé sans clic : le nouvel exe est téléchargé, vérifié avec le SHA256.txt de la Release,
/// mis à la place de l'actuel (l'ancien devient .old, effacé au lancement suivant), puis Auto Clic redémarre.
/// </summary>
internal static class Updates
{
    public const string Repo = "camraa/autoclicker";
    public const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";
    public const string AfterUpdateArg = "--apres-maj";

    public static Version Current => ParseVersion(Application.ProductVersion) ?? new Version(0, 0, 0);

    /// <summary>Le fichier de la Release qui correspond à cet exe : avec la config perso intégrée ou sans.</summary>
    public static string AssetName => Config.HasPreset(Config.DefaultPreset) ? "AutoClic.exe" : "AutoClic-client.exe";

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

    /// <summary>Empreinte (minuscules) d'un fichier dans un SHA256.txt au format de sha256sum ; null s'il n'y est pas.</summary>
    public static string ExpectedHash(string sums, string name)
    {
        foreach (string line in (sums ?? "").Split('\n'))
        {
            var m = Regex.Match(line.Trim(), @"^([0-9a-fA-F]{64}) [ *](.+)$");
            if (m.Success && m.Groups[2].Value.Trim() == name) return m.Groups[1].Value.ToLowerInvariant();
        }
        return null;
    }

    public static string Sha256File(string path)
    {
        using var sha = SHA256.Create();
        using var f = File.OpenRead(path);
        return string.Concat(sha.ComputeHash(f).Select(b => b.ToString("x2")));
    }

    static HttpClient NewClient(int seconds)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(seconds) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("AutoClic/" + Current);
        return http;
    }

    /// <summary>Dernière version publiée ; null si GitHub ne répond pas (hors ligne, limite de l'API...).</summary>
    public static async Task<Version> FetchLatestAsync()
    {
        try
        {
            using var http = NewClient(10);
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

    /// <summary>
    /// Télécharge la version « latest », la vérifie et la met à la place de l'exe actuel.
    /// Renvoie null si tout est prêt (il reste à redémarrer), sinon la raison de l'échec.
    /// </summary>
    public static async Task<string> InstallAsync(Version latest, IProgress<int> progress)
    {
        string exe = Application.ExecutablePath, part = exe + ".new", old = exe + ".old";
        string baseUrl = $"https://github.com/{Repo}/releases/download/v{latest}/";
        try
        {
            using var http = NewClient(600);
            string expected = ExpectedHash(await http.GetStringAsync(baseUrl + "SHA256.txt").ConfigureAwait(false), AssetName);
            if (expected == null) return $"empreinte de {AssetName} absente de SHA256.txt";

            using (var resp = await http.GetAsync(baseUrl + AssetName, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
            {
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? 0, got = 0;
                using var src = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var dst = File.Create(part);
                var buf = new byte[81920];
                int n, last = -1;
                while ((n = await src.ReadAsync(buf, 0, buf.Length).ConfigureAwait(false)) > 0)
                {
                    await dst.WriteAsync(buf, 0, n).ConfigureAwait(false);
                    got += n;
                    int pct = total > 0 ? (int)(got * 100 / total) : 0;
                    if (pct != last) { last = pct; progress?.Report(pct); }
                }
            }
            if (Sha256File(part) != expected)
            {
                File.Delete(part);
                return "fichier téléchargé modifié ou abîmé (empreinte différente)";
            }
            // Windows permet de renommer un exe en cours d'exécution : l'ancien devient .old
            if (File.Exists(old)) File.Delete(old);
            File.Move(exe, old);
            try { File.Move(part, exe); }
            catch { File.Move(old, exe); throw; }
            Log.Info($"Mise à jour : version {latest} installée, redémarrage à faire");
            return null;
        }
        catch (Exception ex)
        {
            try { if (File.Exists(part)) File.Delete(part); } catch { }
            Log.Error("mise à jour", ex);
            return ex is UnauthorizedAccessException || ex is IOException
                ? "dossier de l'exe protégé ou fichier bloqué"
                : ex.GetBaseException().Message;
        }
    }

    /// <summary>Efface l'ancien exe laissé par la mise à jour précédente.</summary>
    public static void CleanupOld()
    {
        try { File.Delete(Application.ExecutablePath + ".old"); } catch { }
    }

    /// <summary>Lance la nouvelle version avec les mêmes options ; elle attend que celle-ci soit fermée.</summary>
    public static void StartNewVersion()
    {
        var args = Environment.GetCommandLineArgs().Skip(1).Where(a => a != AfterUpdateArg)
            .Select(a => a.Contains(' ') ? "\"" + a + "\"" : a).Append(AfterUpdateArg);
        Process.Start(new ProcessStartInfo(Application.ExecutablePath, string.Join(" ", args)) { UseShellExecute = false });
    }
}
