using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace ChaveForte
{
    internal sealed class RuleError : Exception
    {
        public RuleError(string message) : base(message) { }
    }

    // Contagem exata de sufixos. Cada índice corresponde a uma só senha.
    // O estado de cada classe ocupa 3 bits. 0 = opcional ainda ausente.
    // 1 = presente e satisfeita. 2, 3, 4 = faltam 1, 2, 3 ocorrências.
    internal sealed class Generator
    {
        internal const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        internal const string Lower = "abcdefghijklmnopqrstuvwxyz";
        internal const string Digits = "0123456789";
        internal const string Similar = "0O1Ilio|!5S2Z8B";
        internal static readonly string[] Classes = { "maiúsculas", "minúsculas", "números", "símbolos" };
        readonly Dictionary<int, BigInteger> ways = new Dictionary<int, BigInteger>();
        readonly string[] pool = new string[4];
        readonly Profile p;
        readonly int initial;
        public readonly BigInteger Total;
        public readonly int DisplayBits;

        public Generator(Profile settings)
        {
            p = settings.Clone();
            if (p.Length < p.Min || p.Length > p.Max || p.Length < 4 || p.Length > 256)
                throw new RuleError("O tamanho está fora do intervalo deste perfil.");
            if (p.Run < 0 || p.Run > 2 || p.Types < 0 || p.Types > 4)
                throw new RuleError("Confira o limite de repetições e o número de classes.");
            string q = p.EffectiveQuota();
            if (q.Length != 4) throw new RuleError("Informe as quatro classes.");
            string[] raw = { Upper, Lower, Digits, p.Symbols };
            string ban = p.Exclude + (p.Avoid ? Similar : "");
            int active = 0, required = 0, k = 0, size = 0;
            for (int g = 0; g < 4; g++)
            {
                pool[g] = "";
                if (q[g] == '-') continue;
                int n = q[g] - '0';
                if (n < 0 || n > 3) throw new RuleError("Cada mínimo deve ficar entre 0 e 3.");
                foreach (char c in raw[g])
                {
                    if (g == 3 && (c < 33 || c > 126 || Char.IsLetterOrDigit(c)))
                        throw new RuleError("Use apenas pontuação ASCII no campo de símbolos, sem espaços ou letras.");
                    if (ban.IndexOf(c) < 0 && pool[g].IndexOf(c) < 0) pool[g] += c;
                }
                if (pool[g].Length == 0)
                    throw new RuleError("A classe de " + Classes[g] + " ficou vazia. Revise as exclusões ou desative a classe.");
                size += pool[g].Length;
                active++;
                if (n > 0) { required += n; k |= (n + 1) << (3 * g); }
            }
            initial = k;
            if (size < 2) throw new RuleError("Habilite pelo menos dois caracteres diferentes.");
            if (active < p.Types) throw new RuleError("Habilite mais classes ou reduza o mínimo de classes distintas.");
            if (p.First && pool[0].Length + pool[1].Length == 0)
                throw new RuleError("Para iniciar com letra, habilite maiúsculas ou minúsculas.");
            if (required > p.Length) throw new RuleError("Os mínimos somam " + required + ". Aumente o tamanho ou reduza os mínimos.");
            Total = Count(p.Length, initial, 0);
            if (Total < 2) throw new RuleError("As regras deixam menos de duas combinações. Revise o tamanho e as repetições.");
            DisplayBits = Bits(Total);
            if (p.Mode == "zoom")
            {
                // Para exibir só um limite inferior, conte um subconjunto que
                // certamente passa no filtro. Retirar cada terceira letra e cada
                // terceiro dígito impede trincas consecutivas em ambas as direções.
                Profile subset = p.Clone();
                subset.Mode = "normal";
                subset.Quota = "111-";
                subset.Exclude += "CFILORUXcfilorux258";
                DisplayBits = Bits(new Generator(subset).Total);
            }
        }

        static int Advance(int state, int g)
        {
            int shift = g * 3;
            int value = (state >> shift) & 7;
            if (value == 0) return state | (1 << shift);
            if (value > 1) return state - (1 << shift);
            return state;
        }

        bool CanEnd(int state)
        {
            int groups = 0;
            for (int g = 0; g < 4; g++)
            {
                int value = (state >> (g * 3)) & 7;
                if (value > 1) return false;
                if (value == 1) groups++;
            }
            if (p.Mode == "paypal" && (state & (7 << 6 | 7 << 9)) == 0) return false;
            // Para a Nintendo, A–Z e a–z contam juntas como letras.
            if (p.Mode == "nintendo" && (state & 7) != 0 && (state & 56) != 0) groups--;
            return groups >= p.Types;
        }

        // last é 0 se livre, 1..4 após uma ocorrência, 5..8 após duas iguais.
        // Todas as letras de uma mesma classe são intercambiáveis na contagem.
        BigInteger Count(int left, int state, int last)
        {
            if (left == 0) return CanEnd(state) ? BigInteger.One : BigInteger.Zero;
            int key = (left << 16) | (state << 4) | last;
            BigInteger result;
            if (ways.TryGetValue(key, out result)) return result;
            result = BigInteger.Zero;
            for (int g = 0; g < 4; g++)
            {
                if (pool[g].Length == 0 || (p.First && left == p.Length && g >= 2)) continue;
                int next = Advance(state, g);
                bool prior = last == g + 1 || last == g + 5;
                int choices = pool[g].Length - (prior ? 1 : 0);
                if (choices > 0) result += choices * Count(left - 1, next, p.Run == 0 ? 0 : g + 1);
                if (p.Run == 2 && last == g + 1) result += Count(left - 1, next, g + 5);
            }
            ways.Add(key, result);
            return result;
        }

        internal string At(BigInteger index)
        {
            if (index < 0 || index >= Total) throw new ArgumentOutOfRangeException("index");
            StringBuilder result = new StringBuilder(p.Length);
            int state = initial, last = 0;
            for (int left = p.Length; left > 0; left--)
            {
                bool found = false;
                for (int g = 0; g < 4; g++)
                {
                    string chars = pool[g];
                    if (chars.Length == 0 || (p.First && left == p.Length && g >= 2)) continue;
                    int next = Advance(state, g);
                    bool prior = last == g + 1 || last == g + 5;
                    int choices = chars.Length - (prior ? 1 : 0);
                    int marker = p.Run == 0 ? 0 : g + 1;
                    if (choices > 0)
                    {
                        BigInteger step = Count(left - 1, next, marker);
                        BigInteger block = choices * step;
                        if (index < block)
                        {
                            int pick = (int)(index / step);
                            index %= step;
                            if (prior && pick >= chars.IndexOf(result[result.Length - 1])) pick++;
                            result.Append(chars[pick]);
                            state = next; last = marker; found = true;
                            break;
                        }
                        index -= block;
                    }
                    if (p.Run == 2 && last == g + 1)
                    {
                        BigInteger same = Count(left - 1, next, g + 5);
                        if (index < same)
                        {
                            result.Append(result[result.Length - 1]);
                            state = next; last = g + 5; found = true;
                            break;
                        }
                        index -= same;
                    }
                }
                if (!found) throw new InvalidOperationException("Índice inválido.");
            }
            return result.ToString();
        }

        static bool HasSequence(string x)
        {
            for (int i = 2; i < x.Length; i++)
            {
                int a = x[i-1] - x[i-2], b = x[i] - x[i-1];
                if (a == b && (a == 1 || a == -1)) return true;
            }
            return false;
        }

        internal static bool PassesFilter(string mode, string text)
        {
            if (mode == "pin")
            {
                int n = text.Length / 2;
                return !HasSequence(text) && text.Substring(0, n) != text.Substring(n);
            }
            if (mode == "zoom") return !HasSequence(text.ToUpperInvariant());
            if (mode != "caixa") return true;
            int[] seen = new int[128];
            string letters = "", digits = "";
            foreach (char c in text.ToUpperInvariant())
            {
                if (++seen[c] > 2) return false;
                if (c >= '0' && c <= '9') digits += c;
                else letters += c;
            }
            return !HasSequence(letters) && !HasSequence(digits);
        }

        internal static int Bits(BigInteger n)
        {
            if (n <= 0) return 0;
            byte[] b = n.ToByteArray();
            int pos = b.Length - 1;
            while (pos > 0 && b[pos] == 0) pos--;
            int top = b[pos], bits = pos * 8;
            while (top > 1) { top >>= 1; bits++; }
            return bits;
        }

        // Rejeição, sem módulo sobre bytes aleatórios. BigInteger lê little endian
        // com sinal. Um byte zero adicional mantém o índice positivo.
        internal static BigInteger Draw(RandomNumberGenerator rng, BigInteger limit)
        {
            if (limit < 2) throw new ArgumentOutOfRangeException("limit");
            int bits = Bits(limit - 1) + 1;
            int count = (bits + 7) / 8;
            byte mask = (byte)(255 >> (count * 8 - bits));
            byte[] buffer = new byte[count + 1];
            try
            {
                for (int attempts = 0; attempts < 128; attempts++)
                {
                    rng.GetBytes(buffer);
                    buffer[count] = 0;
                    buffer[count - 1] &= mask;
                    BigInteger index = new BigInteger(buffer);
                    if (index < limit) return index;
                }
                throw new CryptographicException("Falha na fonte aleatória.");
            }
            finally { Array.Clear(buffer, 0, buffer.Length); }
        }

        public string Generate(RandomNumberGenerator random)
        {
            for (int attempts = 0; attempts < 256; attempts++)
            {
                string candidate = At(Draw(random, Total));
                if (PassesFilter(p.Mode, candidate)) return candidate;
            }
            throw new RuleError("Nenhuma combinação passou pelos filtros. Tente novamente ou ajuste as regras.");
        }
    }
}
