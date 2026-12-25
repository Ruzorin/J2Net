// Locale-dependent text: number symbols per locale and upper/lower case mapping. The tables were made by asking the JVM
// (String.format("%,.1f") for every locale, toUpperCase for every char); the case rules are Unicode's SpecialCasing.
using System.Globalization;
using System.Text;

namespace J2Net;

public static partial class Rt
{
    /// decimal separator, grouping separator, zero digit, digits per group
    public sealed class NumSymbols(char dec, char group, char zero, int size)
    {
        public readonly char Dec = dec, Group = group, Zero = zero; public readonly int Size = size;
        public bool Plain => Dec == '.' && Group == ',' && Zero == '0' && Size == 3;
        public static readonly NumSymbols Root = new('.', ',', '0', 3);

        // sample of 1234567.5 with grouping and one decimal | locales; anything else is like its parent
        static readonly (string Sample, string Tags)[] Table =
        {
            ("1,234,567.5", "es-419 es-BR es-BZ es-CU es-DO es-GT es-HN es-MX es-NI es-PA es-PE es-PR es-SV es-US ff-Adlm ks-Deva sd-Deva und"),
            ("1.234.567,5", "ar-DZ ar-LY ar-MA ar-TN ast az bs ca da de dsb el en-AT en-BE en-DE en-DK en-ES en-ID en-IT en-NL en-PL en-RO en-SI es eu fo fr-LU fr-MA fur fy gl hr hsb ia id is it jgo jv kgp kkj kl ku lb lij ln lo lu mgh mk ms-BN ms-ID mua nds nl nnh pt qu-BO rn ro rw sc seh sg sl sr su sw-CD tr vi vmw wo yrl"),
            ("1\u00A0234\u00A0567,5", "af agq bas be bg blo br cs cv de-AT dua dyo en-CZ en-FI en-HU en-NO en-PT en-SE en-SK en-ZA eo es-CR et ewo ff fi fr-CA ht hu hy ie ka kab kea kk ksf ksh ky lt lv nb nmg nn no oc os pl pt-AO pt-CH pt-CV pt-GQ pt-GW pt-LU pt-MO pt-MZ pt-PT pt-ST pt-TL ru sah se shi sk smn sq sv szl tg tk tt tzm uk uz yav zgh"),
            ("1\u00A0234\u00A0567.5", "dje khq mfe nso ses twq xh"),
            ("1\u00A023\u00A045\u00A067,5", "tok"),
            ("1\u2019234\u2019567,5", "lmo wae"),
            ("1\u2019234\u2019567.5", "de-CH de-LI en-CH gsw it-CH rm tn"),
            ("1\u202F234\u202F567,5", "en-FR fr vec"),
            ("\u0661\u066C\u0662\u0663\u0664\u066C\u0665\u0666\u0667.\u0665", "sd"),
            ("\u0661\u066C\u0662\u0663\u0664\u066C\u0665\u0666\u0667\u066B\u0665", "ar-Arab-EG ar-BH ar-DJ ar-EG ar-ER ar-IL ar-IQ ar-JO ar-KM ar-KW ar-LB ar-MR ar-OM ar-PS ar-QA ar-SA ar-SD ar-SO ar-SS ar-SY ar-TD ar-YE ckb"),
            ("\u06F1\u066C\u06F2\u06F3\u06F4\u066C\u06F5\u06F6\u06F7\u066B\u06F5", "fa ks lrc mzn pa-Arab ps ur-IN uz-Arab"),
            ("\u07C1\u060C\u07C2\u07C3\u07C4\u060C\u07C5\u07C6\u07C7.\u07C5", "nqo"),
            ("\u0967,\u0968\u0969\u096A,\u096B\u096C\u096D.\u096B", "bgc bho mr ne raj sa"),
            ("\u09E7,\u09E8\u09E9\u09EA,\u09EB\u09EC\u09ED.\u09EB", "as bn mni"),
            ("\u0F21,\u0F22\u0F23\u0F24,\u0F25\u0F26\u0F27.\u0F25", "dz"),
            ("\u1041,\u1042\u1043\u1044,\u1045\u1046\u1047.\u1045", "my"),
            ("\u1C51,\u1C52\u1C53\u1C54,\u1C55\u1C56\u1C57.\u1C55", "sat")
        };
        static readonly Dictionary<string, NumSymbols> ByTag = Load();
        static Dictionary<string, NumSymbols> Load()
        {
            var d = new Dictionary<string, NumSymbols>(StringComparer.OrdinalIgnoreCase);
            foreach (var (s, tags) in Table)
            {
                // the grouping separator is the last non-digit before the decimal separator
                int i = s.Length - 3, size = 0; while (IsDigit(s[i], s[0])) { i--; size++; }
                var n = new NumSymbols(s[^2], s[i], (char)(s[0] - 1), size);
                foreach (var t in tags.Split(' ')) d[t] = n;
            }
            return d;
        }
        static bool IsDigit(char c, char one) => c >= one - 1 && c <= one + 8;
        /// null = no localisation (a null Locale)
        public static NumSymbols Of(java.util.Locale? l)
        {
            if (l is null) return Root;
            if (l.Symbols is { } known) return known;
            NumSymbols? n = null;
            for (var t = l.toLanguageTag(); !ByTag.TryGetValue(t, out n); ) { int i = t.LastIndexOf('-'); if (i < 0) break; t = t[..i]; }
            return l.Symbols = n ?? Root;
        }
    }

    /// String.toUpperCase / toLowerCase
    public static class CaseMap
    {
        const string Longer = "\u00DFSS \u0149\u02BCN \u01F0J\u030C \u0390\u0399\u0308\u0301 \u03B0\u03A5\u0308\u0301 \u0587\u0535\u0552 \u1E96H\u0331 \u1E97T\u0308 \u1E98W\u030A \u1E99Y\u030A \u1E9AA\u02BE \u1F50\u03A5\u0313 \u1F52\u03A5\u0313\u0300 \u1F54\u03A5\u0313\u0301 \u1F56\u03A5\u0313\u0342 \u1F80\u1F08\u0399 \u1F81\u1F09\u0399 \u1F82\u1F0A\u0399 \u1F83\u1F0B\u0399 \u1F84\u1F0C\u0399 \u1F85\u1F0D\u0399 \u1F86\u1F0E\u0399 \u1F87\u1F0F\u0399 \u1F88\u1F08\u0399 \u1F89\u1F09\u0399 \u1F8A\u1F0A\u0399 \u1F8B\u1F0B\u0399 \u1F8C\u1F0C\u0399 \u1F8D\u1F0D\u0399 \u1F8E\u1F0E\u0399 \u1F8F\u1F0F\u0399 \u1F90\u1F28\u0399 \u1F91\u1F29\u0399 \u1F92\u1F2A\u0399 \u1F93\u1F2B\u0399 \u1F94\u1F2C\u0399 \u1F95\u1F2D\u0399 \u1F96\u1F2E\u0399 \u1F97\u1F2F\u0399 \u1F98\u1F28\u0399 \u1F99\u1F29\u0399 \u1F9A\u1F2A\u0399 \u1F9B\u1F2B\u0399 \u1F9C\u1F2C\u0399 \u1F9D\u1F2D\u0399 \u1F9E\u1F2E\u0399 \u1F9F\u1F2F\u0399 \u1FA0\u1F68\u0399 \u1FA1\u1F69\u0399 \u1FA2\u1F6A\u0399 \u1FA3\u1F6B\u0399 \u1FA4\u1F6C\u0399 \u1FA5\u1F6D\u0399 \u1FA6\u1F6E\u0399 \u1FA7\u1F6F\u0399 \u1FA8\u1F68\u0399 \u1FA9\u1F69\u0399 \u1FAA\u1F6A\u0399 \u1FAB\u1F6B\u0399 \u1FAC\u1F6C\u0399 \u1FAD\u1F6D\u0399 \u1FAE\u1F6E\u0399 \u1FAF\u1F6F\u0399 \u1FB2\u1FBA\u0399 \u1FB3\u0391\u0399 \u1FB4\u0386\u0399 \u1FB6\u0391\u0342 \u1FB7\u0391\u0342\u0399 \u1FBC\u0391\u0399 \u1FC2\u1FCA\u0399 \u1FC3\u0397\u0399 \u1FC4\u0389\u0399 \u1FC6\u0397\u0342 \u1FC7\u0397\u0342\u0399 \u1FCC\u0397\u0399 \u1FD2\u0399\u0308\u0300 \u1FD3\u0399\u0308\u0301 \u1FD6\u0399\u0342 \u1FD7\u0399\u0308\u0342 \u1FE2\u03A5\u0308\u0300 \u1FE3\u03A5\u0308\u0301 \u1FE4\u03A1\u0313 \u1FE6\u03A5\u0342 \u1FE7\u03A5\u0308\u0342 \u1FF2\u1FFA\u0399 \u1FF3\u03A9\u0399 \u1FF4\u038F\u0399 \u1FF6\u03A9\u0342 \u1FF7\u03A9\u0342\u0399 \u1FFC\u03A9\u0399 \uFB00FF \uFB01FI \uFB02FL \uFB03FFI \uFB04FFL \uFB05ST \uFB06ST \uFB13\u0544\u0546 \uFB14\u0544\u0535 \uFB15\u0544\u053B \uFB16\u054E\u0546 \uFB17\u0544\u053D";
        static readonly Dictionary<char, string> Up = Longer.Split(' ').ToDictionary(x => x[0], x => x[1..]);

        // simple mappings of the Basic Multilingual Plane as the JVM has them (Unicode 16), independent of the .NET version:
        // first char, how many, distance between them, difference to the mapped char
        const string UpRuns = "61,26,1,-32 b5,1,1,743 e0,23,1,-32 f8,7,1,-32 ff,1,1,121 101,24,2,-1 131,1,1,-232 133,3,2,-1 13a,8,2,-1 " +
            "14b,23,2,-1 17a,3,2,-1 17f,1,1,-300 180,1,1,195 183,2,2,-1 188,1,1,-1 18c,1,1,-1 192,1,1,-1 195,1,1,97 " +
            "199,1,1,-1 19a,1,1,163 19b,1,1,42561 19e,1,1,130 1a1,3,2,-1 1a8,1,1,-1 1ad,1,1,-1 1b0,1,1,-1 1b4,2,2,-1 " +
            "1b9,1,1,-1 1bd,1,1,-1 1bf,1,1,56 1c5,1,1,-1 1c6,1,1,-2 1c8,1,1,-1 1c9,1,1,-2 1cb,1,1,-1 1cc,1,1,-2 " +
            "1ce,8,2,-1 1dd,1,1,-79 1df,9,2,-1 1f2,1,1,-1 1f3,1,1,-2 1f5,1,1,-1 1f9,20,2,-1 223,9,2,-1 23c,1,1,-1 " +
            "23f,2,1,10815 242,1,1,-1 247,5,2,-1 250,1,1,10783 251,1,1,10780 252,1,1,10782 253,1,1,-210 254,1,1,-206 " +
            "256,2,1,-205 259,1,1,-202 25b,1,1,-203 25c,1,1,42319 260,1,1,-205 261,1,1,42315 263,1,1,-207 264,1,1,42343 " +
            "265,1,1,42280 266,1,1,42308 268,1,1,-209 269,1,1,-211 26a,1,1,42308 26b,1,1,10743 26c,1,1,42305 26f,1,1,-211 " +
            "271,1,1,10749 272,1,1,-213 275,1,1,-214 27d,1,1,10727 280,1,1,-218 282,1,1,42307 283,1,1,-218 287,1,1,42282 " +
            "288,1,1,-218 289,1,1,-69 28a,2,1,-217 28c,1,1,-71 292,1,1,-219 29d,1,1,42261 29e,1,1,42258 345,1,1,84 " +
            "371,2,2,-1 377,1,1,-1 37b,3,1,130 3ac,1,1,-38 3ad,3,1,-37 3b1,17,1,-32 3c2,1,1,-31 3c3,9,1,-32 3cc,1,1,-64 " +
            "3cd,2,1,-63 3d0,1,1,-62 3d1,1,1,-57 3d5,1,1,-47 3d6,1,1,-54 3d7,1,1,-8 3d9,12,2,-1 3f0,1,1,-86 3f1,1,1,-80 " +
            "3f2,1,1,7 3f3,1,1,-116 3f5,1,1,-96 3f8,1,1,-1 3fb,1,1,-1 430,32,1,-32 450,16,1,-80 461,17,2,-1 48b,27,2,-1 " +
            "4c2,7,2,-1 4cf,1,1,-15 4d1,48,2,-1 561,38,1,-48 10d0,43,1,3008 10fd,3,1,3008 13f8,6,1,-8 1c80,1,1,-6254 " +
            "1c81,1,1,-6253 1c82,1,1,-6244 1c83,2,1,-6242 1c85,1,1,-6243 1c86,1,1,-6236 1c87,1,1,-6181 1c88,1,1,35266 " +
            "1c8a,1,1,-1 1d79,1,1,35332 1d7d,1,1,3814 1d8e,1,1,35384 1e01,75,2,-1 1e9b,1,1,-59 1ea1,48,2,-1 1f00,8,1,8 " +
            "1f10,6,1,8 1f20,8,1,8 1f30,8,1,8 1f40,6,1,8 1f51,4,2,8 1f60,8,1,8 1f70,2,1,74 1f72,4,1,86 1f76,2,1,100 " +
            "1f78,2,1,128 1f7a,2,1,112 1f7c,2,1,126 1f80,8,1,8 1f90,8,1,8 1fa0,8,1,8 1fb0,2,1,8 1fb3,1,1,9 1fbe,1,1,-7205 " +
            "1fc3,1,1,9 1fd0,2,1,8 1fe0,2,1,8 1fe5,1,1,7 1ff3,1,1,9 214e,1,1,-28 2170,16,1,-16 2184,1,1,-1 24d0,26,1,-26 " +
            "2c30,48,1,-48 2c61,1,1,-1 2c65,1,1,-10795 2c66,1,1,-10792 2c68,3,2,-1 2c73,1,1,-1 2c76,1,1,-1 2c81,50,2,-1 " +
            "2cec,2,2,-1 2cf3,1,1,-1 2d00,38,1,-7264 2d27,1,1,-7264 2d2d,1,1,-7264 a641,23,2,-1 a681,14,2,-1 a723,7,2,-1 " +
            "a733,31,2,-1 a77a,2,2,-1 a77f,5,2,-1 a78c,1,1,-1 a791,2,2,-1 a794,1,1,48 a797,10,2,-1 a7b5,8,2,-1 " +
            "a7c8,2,2,-1 a7cd,1,1,-1 a7d1,1,1,-1 a7d7,3,2,-1 a7f6,1,1,-1 ab53,1,1,-928 ab70,80,1,-38864 ff41,26,1,-32";
        const string LowRuns = "41,26,1,32 c0,23,1,32 d8,7,1,32 100,24,2,1 130,1,1,-199 132,3,2,1 139,8,2,1 14a,23,2,1 178,1,1,-121 " +
            "179,3,2,1 181,1,1,210 182,2,2,1 186,1,1,206 187,1,1,1 189,2,1,205 18b,1,1,1 18e,1,1,79 18f,1,1,202 " +
            "190,1,1,203 191,1,1,1 193,1,1,205 194,1,1,207 196,1,1,211 197,1,1,209 198,1,1,1 19c,1,1,211 19d,1,1,213 " +
            "19f,1,1,214 1a0,3,2,1 1a6,1,1,218 1a7,1,1,1 1a9,1,1,218 1ac,1,1,1 1ae,1,1,218 1af,1,1,1 1b1,2,1,217 " +
            "1b3,2,2,1 1b7,1,1,219 1b8,1,1,1 1bc,1,1,1 1c4,1,1,2 1c5,1,1,1 1c7,1,1,2 1c8,1,1,1 1ca,1,1,2 1cb,9,2,1 " +
            "1de,9,2,1 1f1,1,1,2 1f2,2,2,1 1f6,1,1,-97 1f7,1,1,-56 1f8,20,2,1 220,1,1,-130 222,9,2,1 23a,1,1,10795 " +
            "23b,1,1,1 23d,1,1,-163 23e,1,1,10792 241,1,1,1 243,1,1,-195 244,1,1,69 245,1,1,71 246,5,2,1 370,2,2,1 " +
            "376,1,1,1 37f,1,1,116 386,1,1,38 388,3,1,37 38c,1,1,64 38e,2,1,63 391,17,1,32 3a3,9,1,32 3cf,1,1,8 " +
            "3d8,12,2,1 3f4,1,1,-60 3f7,1,1,1 3f9,1,1,-7 3fa,1,1,1 3fd,3,1,-130 400,16,1,80 410,32,1,32 460,17,2,1 " +
            "48a,27,2,1 4c0,1,1,15 4c1,7,2,1 4d0,48,2,1 531,38,1,48 10a0,38,1,7264 10c7,1,1,7264 10cd,1,1,7264 " +
            "13a0,80,1,38864 13f0,6,1,8 1c89,1,1,1 1c90,43,1,-3008 1cbd,3,1,-3008 1e00,75,2,1 1e9e,1,1,-7615 1ea0,48,2,1 " +
            "1f08,8,1,-8 1f18,6,1,-8 1f28,8,1,-8 1f38,8,1,-8 1f48,6,1,-8 1f59,4,2,-8 1f68,8,1,-8 1f88,8,1,-8 1f98,8,1,-8 " +
            "1fa8,8,1,-8 1fb8,2,1,-8 1fba,2,1,-74 1fbc,1,1,-9 1fc8,4,1,-86 1fcc,1,1,-9 1fd8,2,1,-8 1fda,2,1,-100 " +
            "1fe8,2,1,-8 1fea,2,1,-112 1fec,1,1,-7 1ff8,2,1,-128 1ffa,2,1,-126 1ffc,1,1,-9 2126,1,1,-7517 212a,1,1,-8383 " +
            "212b,1,1,-8262 2132,1,1,28 2160,16,1,16 2183,1,1,1 24b6,26,1,26 2c00,48,1,48 2c60,1,1,1 2c62,1,1,-10743 " +
            "2c63,1,1,-3814 2c64,1,1,-10727 2c67,3,2,1 2c6d,1,1,-10780 2c6e,1,1,-10749 2c6f,1,1,-10783 2c70,1,1,-10782 " +
            "2c72,1,1,1 2c75,1,1,1 2c7e,2,1,-10815 2c80,50,2,1 2ceb,2,2,1 2cf2,1,1,1 a640,23,2,1 a680,14,2,1 a722,7,2,1 " +
            "a732,31,2,1 a779,2,2,1 a77d,1,1,-35332 a77e,5,2,1 a78b,1,1,1 a78d,1,1,-42280 a790,2,2,1 a796,10,2,1 " +
            "a7aa,1,1,-42308 a7ab,1,1,-42319 a7ac,1,1,-42315 a7ad,1,1,-42305 a7ae,1,1,-42308 a7b0,1,1,-42258 " +
            "a7b1,1,1,-42282 a7b2,1,1,-42261 a7b3,1,1,928 a7b4,8,2,1 a7c4,1,1,-48 a7c5,1,1,-42307 a7c6,1,1,-35384 " +
            "a7c7,2,2,1 a7cb,1,1,-42343 a7cc,1,1,1 a7d0,1,1,1 a7d6,3,2,1 a7dc,1,1,-42561 a7f5,1,1,1 ff21,26,1,32";
        // lower/upper case by property although the general category is another one
        const string OtherLower = "aa-aa ba-ba 2b0-2b8 2c0-2c1 2e0-2e4 345-345 37a-37a 10fc-10fc 1c8a-1c8a 1d2c-1d6a 1d78-1d78 1d9b-1dbf " +
            "2071-2071 207f-207f 2090-209c 2170-217f 24d0-24e9 2c7c-2c7d a69c-a69d a770-a770 a7cd-a7cd a7db-a7db " +
            "a7f2-a7f4 a7f8-a7f9 ab5c-ab5f ab69-ab69";
        const string OtherUpper = "1c89-1c89 2160-216f 24b6-24cf a7cb-a7cc a7da-a7da a7dc-a7dc";

        static readonly char[]?[] UpPages = Pages(UpRuns), LowPages = Pages(LowRuns);
        static char[]?[] Pages(string runs)
        {
            var p = new char[]?[256];
            foreach (var r in runs.Split(' '))
            {
                var f = r.Split(','); int c = Convert.ToInt32(f[0], 16), n = int.Parse(f[1], CultureInfo.InvariantCulture), step = int.Parse(f[2], CultureInfo.InvariantCulture), d = int.Parse(f[3], CultureInfo.InvariantCulture);
                for (; n > 0; n--, c += step)
                {
                    var page = p[c >> 8]; if (page is null) { p[c >> 8] = page = new char[256]; for (int i = 0; i < 256; i++) page[i] = (char)((c & ~255) + i); }
                    page[c & 255] = (char)(c + d);
                }
            }
            return p;
        }
        static readonly (int A, int B)[] Lowers = Ranges(OtherLower), Uppers = Ranges(OtherUpper);
        static (int, int)[] Ranges(string s) => s.Split(' ').Select(x => (Convert.ToInt32(x.Split('-')[0], 16), Convert.ToInt32(x.Split('-')[1], 16))).ToArray();
        static bool In((int A, int B)[] r, char c) { foreach (var (a, b) in r) if (c <= b) return c >= a; return false; }

        /// Character.toUpperCase / toLowerCase / isUpperCase / isLowerCase of one char
        public static char Up1(char c) => c < 128 ? c is >= 'a' and <= 'z' ? (char)(c - 32) : c : UpPages[c >> 8] is { } p ? p[c & 255] : c;
        public static char Low1(char c) => c < 128 ? c is >= 'A' and <= 'Z' ? (char)(c + 32) : c : LowPages[c >> 8] is { } p ? p[c & 255] : c;
        public static bool IsUp(char c) => c < 128 ? c is >= 'A' and <= 'Z' : char.IsUpper(c) || Up1(c) == c && Low1(c) != c && char.GetUnicodeCategory(c) != UnicodeCategory.TitlecaseLetter || In(Uppers, c);
        public static bool IsLow(char c) => c < 128 ? c is >= 'a' and <= 'z' : char.IsLower(c) || Low1(c) == c && Up1(c) != c && char.GetUnicodeCategory(c) is not (UnicodeCategory.TitlecaseLetter or UnicodeCategory.NonSpacingMark) || In(Lowers, c);

        static string Language(object? locale) => ((java.util.Locale)Nn(locale)!).getLanguage();
        static bool Ascii(string s) { foreach (var c in s) if (c >= 128) return false; return true; }

        public static string Upper(string s, object? locale)
        {
            var lang = Language(locale); bool tr = lang is "tr" or "az", lt = lang == "lt";
            if (!tr && Ascii(s)) return s.ToUpperInvariant();
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (tr && c == 'i') sb.Append('\u0130');
                else if (lt && c == '\u0307' && AfterSoftDotted(s, i)) { }
                else if (c >= 0xDF && Up.TryGetValue(c, out var more)) sb.Append(more);
                else if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { sb.Append(s.Substring(i, 2).ToUpperInvariant()); i++; }
                else sb.Append(Up1(c));
            }
            return sb.ToString();
        }

        public static string Lower(string s, object? locale)
        {
            var lang = Language(locale); bool tr = lang is "tr" or "az", lt = lang == "lt";
            if (!tr && !lt && Ascii(s)) return s.ToLowerInvariant();
            var sb = new StringBuilder(s.Length + 4);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\u03A3') sb.Append(FinalSigma(s, i) ? '\u03C2' : '\u03C3');
                else if (tr && c == '\u0130') sb.Append('i');
                else if (tr && c == 'I') sb.Append(BeforeDot(s, i) ? 'i' : '\u0131');
                else if (tr && c == '\u0307' && AfterCapitalI(s, i)) { }
                else if (c == '\u0130') sb.Append("i\u0307");
                else if (lt && c is '\u00CC' or '\u00CD' or '\u0128') sb.Append("i\u0307").Append(c == '\u00CC' ? '\u0300' : c == '\u00CD' ? '\u0301' : '\u0303');
                else if (lt && c is 'I' or 'J' or '\u012E' && MoreAbove(s, i)) sb.Append(Low1(c)).Append('\u0307');
                else if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { sb.Append(s.Substring(i, 2).ToLowerInvariant()); i++; }
                else sb.Append(Low1(c));
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------ contexts of SpecialCasing.txt
        static readonly string SoftDotted = "ij\u012F\u0249\u0268\u029D\u02B2\u03F3\u0456\u0458\u1D62\u1D96\u1DA4\u1DA8\u1E2D\u1ECB\u2071\u2148\u2149\u2C7C";
        static bool Mark(char c) => char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;
        static bool Ignorable(char c) => Mark(c) || char.GetUnicodeCategory(c) is UnicodeCategory.Format or UnicodeCategory.ModifierLetter or UnicodeCategory.ModifierSymbol
            || c is '\'' or '.' or ':' or '\u00AD' or '\u00B7' or '\u2018' or '\u2019' or '\u2024' or '\u2027';
        static bool Cased(char c) => IsUp(c) || IsLow(c) || char.GetUnicodeCategory(c) == UnicodeCategory.TitlecaseLetter;
        static bool FinalSigma(string s, int i)
        {
            int a = i - 1; while (a >= 0 && Ignorable(s[a])) a--; if (a < 0 || !Cased(s[a])) return false;
            int b = i + 1; while (b < s.Length && Ignorable(s[b])) b++; return b >= s.Length || !Cased(s[b]);
        }
        static bool BeforeDot(string s, int i) { for (i++; i < s.Length; i++) { if (s[i] == '\u0307') return true; if (!Mark(s[i]) || Above(s[i])) return false; } return false; }
        static bool AfterCapitalI(string s, int i) { for (i--; i >= 0; i--) { if (s[i] == 'I') return true; if (!Mark(s[i]) || Above(s[i])) return false; } return false; }
        static bool AfterSoftDotted(string s, int i) { for (i--; i >= 0; i--) { if (SoftDotted.Contains(s[i])) return true; if (!Mark(s[i]) || Above(s[i])) return false; } return false; }
        static bool MoreAbove(string s, int i) { for (i++; i < s.Length && Mark(s[i]); i++) if (Above(s[i])) return true; return false; }
        /// combining class 230 within the common range
        static bool Above(char c) => c is >= '\u0300' and <= '\u0314' or >= '\u033D' and <= '\u0344' or '\u0346' or >= '\u034A' and <= '\u034C' or >= '\u0350' and <= '\u0352' or '\u0357' or '\u035B' or >= '\u0363' and <= '\u036F';
    }
}
