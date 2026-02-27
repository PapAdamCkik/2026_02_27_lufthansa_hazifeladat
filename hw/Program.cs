using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;

namespace LufthansaCargo
{
    struct Csomag
    {
        public string Azonosito;
        public double Suly;
        public double Terfogat;
    }

    struct CsaladiCsomagok
    {
        public string CsaladId;
        public double OsszSuly;
        public double OsszTerfogat;
        public List<Csomag> Csomagok;
    }

    struct Kontener
    {
        public int Azonosito;
        public int Erokar;
        public double Suly;
        public double Terfogat;
        public List<CsaladiCsomagok> Csaladok;
    }

    class Program
    {
        static Kontener[] InitKontenerek()
        {
            Kontener[] k = new Kontener[5];
            int[] erokarok = { -2, -1, 0, 1, 2 };
            for (int i = 0; i < 5; i++)
            {
                k[i].Azonosito = i + 1;
                k[i].Erokar = erokarok[i];
                k[i].Suly = 0;
                k[i].Terfogat = 0;
                k[i].Csaladok = new List<CsaladiCsomagok>();
            }
            return k;
        }

        static bool Belefere(Kontener k, CsaladiCsomagok cs)
        {
            return (k.Suly + cs.OsszSuly <= 1500.0) && (k.Terfogat + cs.OsszTerfogat <= 6.0);
        }

        static double SzamolCG(Kontener[] kontenerek)
        {
            double sulyOssz = 0;
            double szorzatOssz = 0;
            foreach (Kontener k in kontenerek)
            {
                sulyOssz += k.Suly;
                szorzatOssz += (k.Suly * k.Erokar);
            }
            return sulyOssz == 0 ? 0 : szorzatOssz / sulyOssz;
        }

        static void Main()
        {
            CultureInfo hun = new CultureInfo("hu-HU");
            System.Threading.Thread.CurrentThread.CurrentCulture = hun;

            Dictionary<string, CsaladiCsomagok> szotar = new Dictionary<string, CsaladiCsomagok>();
            List<string> csaladSorrend = new List<string>();

            if (!File.Exists("csomagok.csv")) return;

            string[] sorok = File.ReadAllLines("csomagok.csv");

            foreach (string sor in sorok)
            {
                if (string.IsNullOrWhiteSpace(sor)) continue;
                string[] r = sor.Split(';');

                Csomag c = new Csomag();
                c.Azonosito = r[0];
                c.Suly = Convert.ToDouble(r[2].Replace(',', '.'), CultureInfo.InvariantCulture);
                c.Terfogat = Convert.ToDouble(r[3].Replace(',', '.'), CultureInfo.InvariantCulture);

                string csId = r[1];
                if (!szotar.ContainsKey(csId))
                {
                    csaladSorrend.Add(csId);
                    CsaladiCsomagok ujCsalad = new CsaladiCsomagok();
                    ujCsalad.CsaladId = csId;
                    ujCsalad.Csomagok = new List<Csomag>();
                    ujCsalad.OsszSuly = 0;
                    ujCsalad.OsszTerfogat = 0;
                    szotar[csId] = ujCsalad;
                }

                CsaladiCsomagok akt = szotar[csId];
                akt.Csomagok.Add(c);
                akt.OsszSuly += c.Suly;
                akt.OsszTerfogat += c.Terfogat;
                szotar[csId] = akt;
            }

            Kontener[] kontenerek = InitKontenerek();

            foreach (string id in csaladSorrend)
            {
                CsaladiCsomagok csalad = szotar[id];
                int legjobbIndex = -1;
                double legkisebbCGHiba = double.MaxValue;

                for (int i = 0; i < kontenerek.Length; i++)
                {
                    if (Belefere(kontenerek[i], csalad))
                    {
                        double regiSuly = kontenerek[i].Suly;
                        kontenerek[i].Suly += csalad.OsszSuly;

                        double tesztCG = Math.Abs(SzamolCG(kontenerek));
                        if (tesztCG < legkisebbCGHiba)
                        {
                            legkisebbCGHiba = tesztCG;
                            legjobbIndex = i;
                        }
                        kontenerek[i].Suly = regiSuly;
                    }
                }

                if (legjobbIndex != -1)
                {
                    kontenerek[legjobbIndex].Suly += csalad.OsszSuly;
                    kontenerek[legjobbIndex].Terfogat += csalad.OsszTerfogat;
                    kontenerek[legjobbIndex].Csaladok.Add(csalad);
                }
            }

            Console.WriteLine("--- LUFTHANSA JÁRAT RAKODÁSI TERV ---");
            foreach (Kontener k in kontenerek)
            {
                Console.WriteLine($"Konténer {k.Azonosito} (Erőkar: {k.Erokar,2}): {k.Suly,8:F2} kg / {k.Terfogat:F2} m^3 - {k.Csaladok.Count} család");
            }

            double vegsoCG = SzamolCG(kontenerek);
            Console.WriteLine($"\nA repülőgép VÉGSŐ súlypontja (CG): {vegsoCG:F4}");

            if (Math.Abs(vegsoCG) < 0.5)
            {
                Console.WriteLine("A gép tökéletes egyensúlyban van. Felszállás engedélyezve!");
            }
            else
            {
                Console.WriteLine("FIGYELEM: Súlypont hiba!");
            }
        }
    }
}