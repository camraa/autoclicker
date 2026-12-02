using System;
using System.Linq;
using AutoClic;

/// <summary>Tests d'Auto Clic (sans écran ni jeu) : texte lu, sujet ntfy, réglages par défaut, touches.</summary>
internal static class Program
{
    static int _fails;

    static void Check(string what, bool ok)
    {
        Console.WriteLine((ok ? "[OK]   " : "[ÉCHEC] ") + what);
        if (!ok) _fails++;
    }

    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        // ---------- Texte lu à l'écran (bug 2.5.1 : clic sur « SIGNALER JOUEUR ») ----------
        Check("« JOUER » trouvé sur le bouton JOUER", TextFinder.Matches("JOUER", ["JOUER"]));
        Check("« JOUER » trouvé malgré une lettre mal lue (J0UER)", TextFinder.Matches("JOUER", ["J0UER"]));
        Check("« JOUER » trouvé dans « REJOUER »", TextFinder.Matches("JOUER", ["REJOUER"]));
        Check("« JOUER » PAS trouvé dans « SIGNALER JOUEUR »", !TextFinder.Matches("JOUER", ["SIGNALER", "JOUEUR"]));
        Check("« JOUER » PAS trouvé dans « joué »", !TextFinder.Matches("JOUER", ["joué"]));
        Check("texte en deux mots trouvé (« PRÊT À JOUER »)", TextFinder.Matches("prêt à jouer", ["PRET", "A", "JOUER"]));
        Check("deux lignes différentes ne se combinent pas", !TextFinder.Matches("pretajouer", ["PRET", "A"], ["JOUER"]));
        Check("accents et majuscules ignorés", TextFinder.Normalize("Réessayer !") == "reessayer");

        // ---------- Sujet ntfy (télécommande, captures) ----------
        var topics = Enumerable.Range(0, 2000).Select(_ => AlertSettings.NewTopic()).ToList();
        Check("nouveau sujet : 25 caractères, jamais deux fois le même", topics.All(t => t.Length == 25) && topics.Distinct().Count() == topics.Count);
        Check("nouveau sujet : jamais jugé faible", topics.All(t => !AlertSettings.IsWeakTopic(t)));
        Check("sujet court refusé", AlertSettings.IsWeakTopic("autoclic1"));
        Check("sujet sans chiffre refusé", AlertSettings.IsWeakTopic("autoclic-monsujetsecret"));
        Check("sujet long avec chiffres accepté", !AlertSettings.IsWeakTopic("autoclic-k3v9qmx2hz7p"));
        var a = new AlertSettings { Service = AlertSettings.Ntfy, NtfyTopic = "test", Photo = false };
        Check("sujet faible + télécommande : bloqué", a.WeakTopicExposed(remote: true, captures: false));
        Check("sujet faible + captures : bloqué", a.WeakTopicExposed(remote: false, captures: true));
        Check("sujet faible sans capture ni télécommande : permis", !a.WeakTopicExposed(remote: false, captures: false));
        Check("Telegram : pas concerné", !new AlertSettings { Service = AlertSettings.Telegram, NtfyTopic = "x" }.WeakTopicExposed(true, true));

        // ---------- Réglages par défaut (AUDIT.md) ----------
        var c = new Config();
        Check("seuil de ressemblance par défaut : 88 %", c.Similarity == 88);
        Check("alerte d'inactivité par défaut : 25 min", c.IdleMin == 25);
        if (Config.HasPreset("AFK config auto farm"))
        {
            var p = Config.LoadPreset("AFK config auto farm");
            Check("config perso intégrée : lisible, 4 boutons", p != null && p.Boutons.Count == 4);
            Check("config perso : réglages absents = valeurs par défaut", p != null && p.Similarity == 88 && p.IdleMin == 25);
        }

        // ---------- Touches de la macro ----------
        Check("macro par défaut lisible (Alt ; Maj+Z ; Inser)", KeyCombo.TryParseList(Config.DefaultMacroKeys, out var keys, out _) && keys.Count == 3);
        Check("touche inconnue refusée", !KeyCombo.TryParseList("Alt ; Truc", out _, out string bad) && bad.Contains("Truc"));

        // ---------- Mises à jour (Releases GitHub) ----------
        Check("version lue dans un tag « v2.7.0 »", Updates.ParseVersion("v2.7.0") == new Version(2, 7, 0));
        Check("version lue dans « 2.6.2.0 »", Updates.ParseVersion("2.6.2.0") == new Version(2, 6, 2));
        Check("tag sans version : ignoré", Updates.ParseVersion("installateur") == null);
        Check("tag_name lu dans la réponse de GitHub", Updates.LatestTag("{\"url\":\"x\",\"tag_name\": \"v2.8.1\",\"name\":\"Auto Clic 2.8.1\"}") == "v2.8.1");
        Check("réponse sans tag_name : rien", Updates.LatestTag("{\"message\":\"Not Found\"}") == null);
        Check("2.10.0 plus récente que 2.9.9", Updates.IsNewer(new Version(2, 10, 0), new Version(2, 9, 9)));
        Check("même version : pas de mise à jour", !Updates.IsNewer(new Version(2, 7, 0), new Version(2, 7, 0)));
        Check("version plus ancienne : pas de mise à jour", !Updates.IsNewer(new Version(2, 6, 2), new Version(2, 7, 0)));
        Check("GitHub injoignable : pas de mise à jour", !Updates.IsNewer(null, new Version(2, 7, 0)));
        string h1 = new string('a', 64), h2 = new string('B', 63) + "c";
        string sums = h1 + "  AutoClic.exe\n" + h2 + " *AutoClic-client.exe\r\n";
        Check("empreinte lue dans SHA256.txt", Updates.ExpectedHash(sums, "AutoClic.exe") == h1);
        Check("empreinte (mode binaire *) mise en minuscules", Updates.ExpectedHash(sums, "AutoClic-client.exe") == new string('b', 63) + "c");
        Check("fichier absent de SHA256.txt : rien", Updates.ExpectedHash(sums, "Autre.exe") == null);
        Check("nom proche refusé", Updates.ExpectedHash(sums, "Clic.exe") == null);
        Check("empreinte non hexadécimale refusée", Updates.ExpectedHash(new string('z', 64) + "  a.exe", "a.exe") == null);
        var tmp = System.IO.Path.GetTempFileName();
        System.IO.File.WriteAllText(tmp, "abc");
        Check("SHA-256 d'un fichier", Updates.Sha256File(tmp) == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        System.IO.File.Delete(tmp);

        Console.WriteLine();
        Console.WriteLine(_fails == 0 ? "TOUT EST OK" : $"{_fails} ÉCHEC(S)");
        return _fails;
    }
}
