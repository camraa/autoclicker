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

        Console.WriteLine();
        Console.WriteLine(_fails == 0 ? "TOUT EST OK" : $"{_fails} ÉCHEC(S)");
        return _fails;
    }
}
