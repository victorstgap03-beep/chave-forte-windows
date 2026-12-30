using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Cryptography;

namespace ChaveForte
{
    internal static class Checks
    {
        static int assertions, scenarios, possibilities;
        static void Check(bool ok, string message)
        {
            assertions++;
            if (!ok) throw new Exception(message);
        }

        static void Reject(Profile p)
        {
            try { new Generator(p); }
            catch (RuleError) { assertions++; return; }
            throw new Exception("Regra impossível aceita: " + p.Id);
        }

        // Validador independente. Nenhum teste registra as senhas.
        static bool Valid(Profile p, string text)
        {
            if (text.Length != p.Length || p.Length < p.Min || p.Length > p.Max) return false;
            if (p.First && !Char.IsLetter(text[0])) return false;
            string quota = p.Mode == "github" && p.Length < 15 ? "0110" : p.Quota;
            int[] counts = new int[4];
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int g = c >= 'A' && c <= 'Z' ? 0 : c >= 'a' && c <= 'z' ? 1 :
                    c >= '0' && c <= '9' ? 2 : p.Symbols.IndexOf(c) >= 0 ? 3 : -1;
                if (g < 0 || quota[g] == '-' || p.Exclude.IndexOf(c) >= 0) return false;
                if (p.Avoid && Generator.Similar.IndexOf(c) >= 0) return false;
                if (p.Run == 1 && i > 0 && text[i - 1] == c) return false;
                if (p.Run == 2 && i > 1 && text[i - 1] == c && text[i - 2] == c) return false;
                counts[g]++;
            }
            int groups = 0;
            for (int i = 0; i < 4; i++)
            {
                if (counts[i] > 0) groups++;
                if (quota[i] != '-' && counts[i] < quota[i] - '0') return false;
            }
            if (p.Mode == "nintendo" && counts[0] > 0 && counts[1] > 0) groups--;
            if (groups < p.Types) return false;
            if (p.Mode == "paypal" && counts[2] + counts[3] == 0) return false;
            return true;
        }

        static void Profiles(RandomNumberGenerator rng)
        {
            var ids = new HashSet<string>();
            foreach (Profile model in Profile.All)
            {
                Check(ids.Add(model.Id), "Perfil repetido.");
                Profile p = model.Clone();
                Check(p.Min <= p.Length && p.Length <= p.Max, "Tamanho inicial inválido.");
                var sizes = new HashSet<int> { p.Min, p.Length, p.Max, 14, 15 };
                foreach (int size in sizes)
                {
                    if (size < p.Min || size > p.Max) continue;
                    p.Length = size;
                    foreach (bool avoid in new HashSet<bool> { model.Avoid, true })
                    {
                        p.Avoid = avoid;
                        var g = new Generator(p);
                        Check(Valid(p, g.At(BigInteger.Zero)), "Primeiro índice inválido: " + p.Id);
                        Check(Valid(p, g.At(g.Total - 1)), "Último índice inválido: " + p.Id);
                        for (int j = 0; j < 32; j++)
                        {
                            string result = g.Generate(rng);
                            Check(Valid(p, result), "Falha de composição: " + p.Id);
                            Check(Generator.PassesFilter(p.Mode, result), "Falha de filtro: " + p.Id);
                        }
                        scenarios++;
                    }
                }
                p.Length = p.Min - 1; Reject(p);
                p.Length = p.Max + 1; Reject(p);
            }
            Check(ids.Count == 24, "Catálogo incompleto.");
        }

        // Enumera as 256 cadeias de quatro caracteres do alfabeto A a 0 !.
        // Confere se o gerador visita cada cadeia válida exatamente uma vez.
        static void Exhaustive()
        {
            const string alphabet = "Aa0!";
            string ban = (Generator.Upper + Generator.Lower + Generator.Digits)
                .Replace("A", "").Replace("a", "").Replace("0", "");
            foreach (string quota in new string[] { "0000","1111","1000","0210","0022","---0","110-","--11","00-0","3110","0330" })
            foreach (int run in new int[] { 0, 1, 2 })
            foreach (bool first in new bool[] { true, false })
            foreach (int types in new int[] { 0, 2, 3, 4 })
            foreach (string mode in new string[] { "normal", "paypal", "nintendo" })
            {
                Profile p = Profile.ById("custom");
                p.Quota = quota; p.Symbols = "!!"; p.Exclude = ban; p.Length = 4;
                p.Run = run; p.First = first; p.Types = types; p.Mode = mode;
                var expected = new HashSet<string>();
                for (int i = 0; i < 256; i++)
                {
                    int k = i;
                    char[] x = new char[4];
                    for (int j = 0; j < 4; j++) { x[j] = alphabet[k & 3]; k >>= 2; }
                    string candidate = new string(x);
                    if (Valid(p, candidate)) expected.Add(candidate);
                    possibilities++;
                }
                if (expected.Count < 2) { Reject(p); continue; }
                Generator g = new Generator(p);
                Check(g.Total == expected.Count, "Contagem incorreta.");
                for (int j = 0; j < (int)g.Total; j++)
                    Check(expected.Remove(g.At(j)), "Índice repetido ou inválido.");
                Check(expected.Count == 0, "Combinação ausente.");
            }
        }

        sealed class BytesForTest : RandomNumberGenerator
        {
            public int Calls;
            readonly byte[] series;
            public BytesForTest(params byte[] values) { series = values; }
            public override void GetBytes(byte[] buffer)
            {
                byte b = series[Calls++ % series.Length];
                for (int i = 0; i < buffer.Length; i++) buffer[i] = b;
            }
            public override void GetNonZeroBytes(byte[] data) { throw new NotSupportedException(); }
        }

        static void Edges()
        {
            Profile p = Profile.ById("custom");
            p.Quota = "----"; Reject(p);
            p.Quota = "3333"; p.Length = 11; Reject(p);
            p.Quota = "--1-"; p.First = true; Reject(p);
            p.First = false; p.Types = 2; Reject(p);
            p.Types = 0; p.Exclude = "0123456789"; Reject(p);
            p.Exclude = ""; p.Quota = "1111";
            foreach (string s in new string[] { "A!", " ", "1", "", "ç", "\n" }) { p.Symbols = s; Reject(p); }
            p = Profile.ById("custom"); p.Quota = "---1"; p.Symbols = "!"; Reject(p);
            p.Symbols = "!@"; p.Length = 256; p.Run = 1;
            var two = new Generator(p);
            Check(two.Total == 2 && two.At(0) != two.At(1), "Alternância obrigatória.");
            Check(Generator.Bits(1) == 0 && Generator.Bits(255) == 7 && Generator.Bits(256) == 8, "Bits incorretos.");
            Check(Generator.Bits(BigInteger.Pow(2, 1527) - 1) == 1526, "Erro de arredondamento.");
            Check(Generator.Bits(new Generator(Profile.ById("default")).Total) == 148, "Entropia padrão inesperada.");
            Check(!Generator.PassesFilter("pin", "1234") && !Generator.PassesFilter("pin", "7654"), "Sequência de PIN.");
            Check(!Generator.PassesFilter("pin", "8181") && Generator.PassesFilter("pin", "8259"), "Repetição de PIN.");
            Check(!Generator.PassesFilter("caixa", "a1d2h3") && !Generator.PassesFilter("caixa", "a1b8c4"), "Sequência intercalada.");
            Check(!Generator.PassesFilter("caixa", "a3Ar5a"), "Limite de repetição sem diferenciar caixa.");
            Check(Generator.PassesFilter("caixa", "G8yX3A"), "Filtro excessivo.");
            Check(!Generator.PassesFilter("zoom", "xYZW9vcR") && !Generator.PassesFilter("zoom", "Wb7321xc"), "Sequência Zoom.");
            Check(Generator.PassesFilter("zoom", "YrA8p4Bv"), "Filtro Zoom excessivo.");
            Profile nintendo = Profile.ById("nintendo");
            nintendo.Length = 8;
            Check(!Valid(nintendo, "AbCdEfGh") && Valid(nintendo, "AbCdEfG1"), "Grupos Nintendo.");
            var zoom = new Generator(Profile.ById("zoom"));
            Check(zoom.DisplayBits >= 112 && zoom.DisplayBits < Generator.Bits(zoom.Total), "Limite inferior Zoom.");
            using (var seq = new BytesForTest(255, 1))
                Check(Generator.Draw(seq, 3) == 1 && seq.Calls == 2, "Falha na amostragem por rejeição.");
            using (var seq = new BytesForTest(255))
            {
                Check(Generator.Draw(seq, 256) == 255, "Byte de sinal.");
                bool failed = false;
                try { Generator.Draw(seq, 3); }
                catch (CryptographicException) { failed = true; }
                Check(failed, "Fonte inválida deveria falhar.");
            }
        }

        public static int Main()
        {
            try
            {
                using (var rng = RandomNumberGenerator.Create()) Profiles(rng);
                Exhaustive();
                Edges();
                Console.WriteLine("OK: {0} perfis, {1} cenarios, {2} possibilidades, {3} verificacoes.",
                    Profile.All.Length, scenarios, possibilities, assertions);
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Falha nos testes: " + e.Message);
                return 1;
            }
        }
    }
}
