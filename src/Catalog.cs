using System;

namespace ChaveForte
{
    internal sealed class Profile
    {
        public string Id, Group, Label, Quota, Info, Symbols, Mode, Sources;
        public int Min, Max, Length, Types, Run;
        public bool First, Avoid;
        public string Exclude = "";

        // Quotas em ordem A–Z, a–z, 0–9 e símbolos. Traço exclui e zero permite.
        public Profile(string id, string group, string label, int min, int max, int length,
            string quota, string info, string symbols, int types, bool first, int run,
            string mode, bool avoid, string sources)
        {
            Id = id; Group = group; Label = label; Min = min; Max = max;
            Length = length; Quota = quota; Info = info; Symbols = symbols;
            Types = types; First = first; Run = run; Mode = mode;
            Avoid = avoid; Sources = sources;
        }

        public Profile Clone() { return (Profile)MemberwiseClone(); }

        public string EffectiveQuota()
        {
            return Mode == "github" && Length < 15 ? "0110" : Quota;
        }

        public bool Filtered { get { return Mode == "pin" || Mode == "caixa"; } }

        public static readonly Profile[] All = new Profile[] {
            new Profile("default", "Uso diário", "Recomendada", 15, 128, 24, "1111", "Uma de cada classe, com símbolos comuns. Os limites de 15 a 128 são do app. Prefira uma senha diferente por conta.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, "NIST SP 800-63B-4 • https://pages.nist.gov/800-63-4/sp800-63b.html"),
            new Profile("custom", "Uso diário", "Personalizada", 4, 256, 24, "1111", "Defina o tamanho exato e as classes aceitas pelo site. Use o mínimo zero para tornar uma classe opcional.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, ""),
            new Profile("read", "Uso diário", "Fácil de transcrever", 15, 128, 24, "111-", "Letras e números sem caracteres parecidos, como O e 0. O perfil também evita repetições seguidas.", "!@#$%&*+-_=?", 0, false, 1, "normal", true, ""),
            new Profile("four", "PIN numérico", "PIN de 4 dígitos", 4, 4, 4, "--1-", "Para campos de quatro dígitos, como o PIN de compras do cartão Itaú. Evita sequências e repetições imediatas.", "!@#$%&*+-_=?", 0, false, 1, "pin", false, "Itaú • https://www.itau.com.br/atendimento-itau/para-voce/acessos/o-que-e-a-senha-de-acesso-itau"),
            new Profile("six", "PIN numérico", "Itaú · acesso", 6, 6, 6, "--1-", "Senha de acesso aos canais digitais do Itaú. O app evita sequências e repetições imediatas.", "!@#$%&*+-_=?", 0, false, 1, "pin", false, "Itaú • https://www.itau.com.br/atendimento-itau/para-voce/acessos/o-que-e-a-senha-de-acesso-itau"),
            new Profile("eight", "PIN numérico", "Banco do Brasil", 8, 8, 8, "--1-", "Acesso ao app e ao site do BB. Confira no banco se a operação pede outra senha.", "!@#$%&*+-_=?", 0, false, 1, "pin", false, "Banco do Brasil • https://www.bb.com.br/site/pra-voce/seguranca/solucoes-de-seguranca/senhas-pf/"),
            new Profile("alnum", "Sem símbolos", "Letras e números", 8, 128, 24, "111-", "Ao menos uma maiúscula, uma minúscula e um número. Para formulários que recusam símbolos.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, ""),
            new Profile("caixa", "Sem símbolos", "CAIXA · acesso", 6, 8, 8, "001-", "Acesso ao app e ao Internet Banking CAIXA. De 6 a 8 letras e números. O app também filtra sequências e limita repetições.", "!@#$%&*+-_=?", 2, false, 0, "caixa", false, "CAIXA • https://www.caixa.gov.br/seguranca/app-caixa-internet-banking/Paginas/default.aspx"),
            new Profile("google", "Sites e serviços", "Google · Gmail", 12, 64, 24, "0000", "Para Gmail, YouTube e Conta do Google. Usa ASCII sem acentos ou espaços. O piso de 12 segue a recomendação do Google e o teto de 64 é do app.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, "Conta do Google • https://support.google.com/accounts/answer/32040?hl=pt"),
            new Profile("netflix", "Sites e serviços", "Netflix", 6, 60, 24, "0000", "A ajuda informa de 6 a 60 caracteres. O app usa letras, números e uma seleção de símbolos comuns.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, "Netflix • https://help.netflix.com/pt/node/54078"),
            new Profile("github", "Sites e serviços", "GitHub", 8, 128, 24, "0000", "A partir de 15 caracteres, qualquer combinação. De 8 a 14, exige uma minúscula e um número. O teto de 128 é do app.", "!@#$%&*+-_=?", 0, false, 0, "github", false, "GitHub • https://docs.github.com/pt/authentication/keeping-your-account-and-data-secure/creating-a-strong-password"),
            new Profile("paypal", "Sites e serviços", "PayPal", 8, 20, 20, "0000", "De 8 a 20 caracteres, com pelo menos um número ou símbolo. O app limita os símbolos aos exemplos do PayPal.", "!@#$%^", 0, false, 0, "paypal", false, "PayPal • https://www.paypal.com/br/cshelp/article/por-que-n%C3%A3o-consigo-visualizar-minha-senha-help681"),
            new Profile("apple", "Sites e serviços", "Conta Apple", 8, 128, 24, "1110", "Maiúscula, minúscula e número. Sem três caracteres idênticos seguidos. Mínimo de 8 e teto do app de 128.", "!@#$%&*+-_=?", 0, false, 2, "normal", false, "Conta Apple • https://support.apple.com/pt-br/102614\nApple • repetições • https://support.apple.com/pt-br/guide/security/secbd5822138/web"),
            new Profile("govbr", "Sites e serviços", "gov.br", 8, 70, 24, "1111", "De 8 a 70 caracteres. O perfil combina a faixa da ajuda com os quatro tipos pedidos na redefinição de senha.", "!@#$%&*+-=?", 0, false, 0, "normal", false, "gov.br • tamanho • https://acesso.gov.br/faq/_perguntasdafaq/naoconsigocadastrarsenha.html\ngov.br • composição • https://www.gov.br/pt-br/pwreset_form"),
            new Profile("zoom", "Sites e serviços", "Zoom", 8, 99, 24, "1110", "Para login por e-mail e senha no Zoom. Com maiúscula, minúscula e número. O app evita trincas em sequência, repetições imediatas e espaços.", "!@#$%&*+-_=?", 0, false, 1, "zoom", false, "Zoom • https://support.zoom.com/hc/en/article?id=zm_kb&sysparm_article=KB0061483"),
            new Profile("nintendo", "Jogos", "Conta Nintendo", 8, 20, 20, "0000", "Exige dois entre três grupos. Maiúsculas e minúsculas contam como um só grupo de letras. Os outros são números e pontuação. Sem três iguais seguidos.", "!@#$%&*+-_=?", 2, false, 2, "nintendo", false, "Conta Nintendo • https://pt-americas-support.nintendo.com/app/answers/detail/a_id/26556/c/495"),
            new Profile("ea", "Jogos", "Conta EA", 8, 16, 16, "1111", "Segue a orientação da EA de usar de 8 a 16 caracteres com maiúscula e minúscula. O perfil inclui também um número e um símbolo.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, "Conta EA • https://help.ea.com/pt-br/articles/security-and-rules/secure-your-ea-account/"),
            new Profile("entra", "Empresas e nuvem", "Microsoft Entra ID", 8, 256, 24, "0000", "Contas de nuvem com pelo menos três das quatro classes. A organização pode aplicar outras regras.", "!@#$%&*+-_=?", 3, false, 0, "normal", false, "Microsoft Entra ID • https://learn.microsoft.com/pt-br/entra/identity/authentication/concept-password-ban-bad-combined-policy"),
            new Profile("iam", "Empresas e nuvem", "AWS IAM", 8, 128, 24, "0000", "Política padrão de usuários IAM. Exige três ou mais classes. Confira se a conta usa uma política própria.", "!@#$%^&*()_+-=[]{}", 3, false, 0, "normal", false, "AWS IAM • https://docs.aws.amazon.com/pt_br/IAM/latest/UserGuide/id_credentials_passwords_account-policy.html"),
            new Profile("mysql", "Empresas e nuvem", "RDS · MySQL", 8, 41, 32, "1111", "Senha principal do RDS para MySQL e MariaDB. Exclui barra, aspas duplas, espaço e @. O app usa as quatro classes.", "!#$%&*+-_=?", 0, false, 0, "normal", false, "Amazon RDS • https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/USER_CreateDBInstance.Settings.html"),
            new Profile("postgres", "Empresas e nuvem", "RDS · PostgreSQL", 8, 128, 32, "1111", "Senha principal do RDS para PostgreSQL e SQL Server. Sem barra, aspas duplas, espaço ou @. O app usa as quatro classes.", "!#$%&*+-_=?", 0, false, 0, "normal", false, "Amazon RDS • https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/USER_CreateDBInstance.Settings.html"),
            new Profile("ibm", "Regras especiais", "Início com letra", 8, 16, 16, "0011", "Exemplo da documentação do IBM HMC. De 8 a 16, começa por letra e inclui número e símbolo. É um modelo configurável.", "!@#$%&*+-_=?", 0, true, 0, "normal", false, "IBM HMC, exemplo • https://www.ibm.com/docs/en/module_1707928542006/pdf/HMCVersion2141-15May2024.pdf#page=1591"),
            new Profile("strict", "Regras especiais", "Dois de cada tipo", 8, 128, 24, "2222", "Ao menos duas maiúsculas, duas minúsculas, dois números e dois símbolos. Sem repetições imediatas.", "!@#$%&*+-_=?", 0, false, 1, "normal", false, ""),
            new Profile("long", "Regras especiais", "Senha longa", 32, 256, 48, "1111", "Para serviços que aceitam senhas longas. O app usa as quatro classes. Confira se o site aceita o tamanho escolhido.", "!@#$%&*+-_=?", 0, false, 0, "normal", false, "NIST SP 800-63B-4 • https://pages.nist.gov/800-63-4/sp800-63b.html")
        };

        public static Profile ById(string id)
        {
            foreach (Profile item in All) if (item.Id == id) return item.Clone();
            throw new ArgumentException("Perfil desconhecido.");
        }
    }
}
