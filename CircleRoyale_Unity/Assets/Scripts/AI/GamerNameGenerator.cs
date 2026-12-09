using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public static class GamerNameGenerator
    {
        private static readonly string[] PresetNames =
        {
            "xX_KuchenLP_Xx", "NoScopeNiklas", "PizzaBaecker99", "DerEchteToast", "LaggingSince2012",
            "TryHard_Tim", "SaltyPretzel", "AimBotExe_Not", "BrotMitSenf", "TaktikSchnitzel",
            "KeksKiller_DE", "WLAN_Kabel", "BuschCamper3000", "SchwitzigerKevin", "OmaMitSniper",
            "Toastbrot_HD", "LukasHatLag", "PingVon999", "MausradDreher", "KaffeeJunkie77",
            "PixelWurst", "Gummibaer_GG", "HeadshotHannes", "KellerKind_TV", "PfannkuchenPro",
            "CurrywurstKing", "Nudelsuppe_42", "Schlafmuetze", "DonnerDöner", "Bananenbieger",
            "SockenInSandalen", "KartoffelAim", "TastaturHeld", "KühlschrankLP", "MettigelUltra",
            "Blitzbirne", "ZockerZitrone", "VollkornNinja", "SchnellfeuerMax", "LootGoblin_X",
            "ZoneRunner99", "SchildBürger", "GranatenGeorg", "CampingCarl", "RechtsklickRalf",
            "LeertasteLukas", "FPS_Frosch", "Waschbaer_YT", "KaktusInDerEcke", "RuckelRudi",
            "Suppenkasper_1", "BrezelBoss", "Honigkuchen", "EisbeinElite", "MarmeladenMoped",
            "SchinkenShogun", "DachdeckerDan", "Wackelkontakt", "Turboschnecke", "PuddingPanzer"
        };

        private static readonly string[] Prefixes =
        {
            "Dark", "Turbo", "Hyper", "Salty", "Crispy", "Toxic", "Sneaky", "Mega",
            "Ultra", "Lazy", "Crazy", "Pro", "Noob", "Chilli", "Shadow", "Pixel"
        };

        private static readonly string[] Nouns =
        {
            "Wurst", "Keks", "Dachs", "Fuchs", "Tiger", "Toast", "Goblin", "Panda",
            "Krieger", "Camper", "Sniper", "Lama", "Gurke", "Nudel", "Drache", "Biber"
        };

        public static List<string> GenerateUniqueNames(int count)
        {
            List<string> pool = new List<string>(PresetNames);
            // Fisher-Yates shuffle
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            List<string> result = new List<string>(count);
            HashSet<string> used = new HashSet<string>();

            foreach (var name in pool)
            {
                if (result.Count >= count) break;
                if (used.Add(name)) result.Add(name);
            }

            while (result.Count < count)
            {
                string gen = $"{Prefixes[Random.Range(0, Prefixes.Length)]}{Nouns[Random.Range(0, Nouns.Length)]}_{Random.Range(10, 999)}";
                if (used.Add(gen)) result.Add(gen);
            }

            return result;
        }
    }
}
