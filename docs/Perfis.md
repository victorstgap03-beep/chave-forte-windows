# Como os perfis foram definidos

As regras abaixo foram consultadas em 30 de dezembro de 2026. Cada perfil trabalha localmente com a parte pública dos requisitos. Um serviço pode ter políticas diferentes por região ou produto, rejeitar senhas já usadas, consultar listas de vazamentos ou bloquear referências ao nome do usuário.

A orientação do [NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b.html) para verificadores distingue uma senha usada sozinha, com mínimo de 15 caracteres, de uma usada sempre com múltiplos fatores, para a qual o mínimo pode cair a 8. A publicação recomenda suportar pelo menos 64 caracteres de comprimento máximo e desaconselha impor misturas arbitrárias de classes. O app usa quatro classes no perfil inicial como opção de geração compatível com muitos formulários. Um PIN continua tendo poucas combinações mesmo quando é aleatório.

## Perfis baseados em regras publicadas

| Categoria | Perfil | Caracteres | O que o perfil considera |
| --- | --- | ---: | --- |
| PIN numérico | PIN de 4 dígitos | 4 | Código de compras com cartão, como no [Itaú](https://www.itau.com.br/atendimento-itau/para-voce/acessos/o-que-e-a-senha-de-acesso-itau). O app evita repetições imediatas, trincas em sequência e metades iguais. |
| PIN numérico | Itaú · acesso | 6 | O [Itaú](https://www.itau.com.br/atendimento-itau/para-voce/acessos/o-que-e-a-senha-de-acesso-itau) informa seis dígitos para os canais digitais. O gerador aplica os mesmos filtros do PIN de quatro dígitos. |
| PIN numérico | Banco do Brasil | 8 | Acesso ao app e ao site do [Banco do Brasil](https://www.bb.com.br/site/pra-voce/seguranca/solucoes-de-seguranca/senhas-pf/). Para confirmar transações o banco pode pedir outra senha. Aplicam-se os filtros de PIN. |
| Sem símbolos | CAIXA · acesso | 6–8 | O acesso ao aplicativo e ao Internet Banking da [CAIXA](https://www.caixa.gov.br/seguranca/app-caixa-internet-banking/Paginas/default.aspx) usa letras e números. Como precaução adicional, o app limita cada caractere a duas ocorrências e evita trincas em sequência mesmo entre letras ou dígitos intercalados. |
| Sites e serviços | Google · Gmail | 12–64² | A [Conta do Google](https://support.google.com/accounts/answer/32040?hl=pt) aceita letras, números e símbolos em ASCII. A ajuda recomenda ao menos 12 caracteres. O app exclui acentos e espaços, inclusive no início e no fim. |
| Sites e serviços | Netflix | 6–60 | A [Netflix](https://help.netflix.com/pt/node/54078) informa esse intervalo em sua central de ajuda. O app permite as quatro classes sem impor uma quantidade mínima por classe. |
| Sites e serviços | GitHub | 8–128¹ | O [GitHub](https://docs.github.com/pt/authentication/keeping-your-account-and-data-secure/creating-a-strong-password) exige uma minúscula e um número se o tamanho for inferior a 15. A partir de 15 o perfil aceita qualquer combinação do alfabeto do app. |
| Sites e serviços | PayPal | 8–20 | A orientação do [PayPal](https://www.paypal.com/br/cshelp/article/por-que-n%C3%A3o-consigo-visualizar-minha-senha-help681) pede ao menos um número ou símbolo. O perfil usa somente os símbolos dos exemplos da ajuda. |
| Sites e serviços | Conta Apple | 8–128¹ | A [Conta Apple](https://support.apple.com/pt-br/102614) inclui maiúscula, minúscula e número. A [documentação de segurança](https://support.apple.com/pt-br/guide/security/secbd5822138/web) também restringe três ou mais caracteres iguais consecutivos. |
| Sites e serviços | gov.br | 8–70 | O perfil combina a [faixa da ajuda](https://acesso.gov.br/faq/_perguntasdafaq/naoconsigocadastrarsenha.html) com a [regra de redefinição](https://www.gov.br/pt-br/pwreset_form) que pede maiúscula, minúscula, número e símbolo. |
| Sites e serviços | Zoom | 8–99 | Para login com e-mail, o [Zoom](https://support.zoom.com/hc/en/article?id=zm_kb&sysparm_article=KB0061483) pede maiúscula, minúscula e número e restringe sequências e espaços. O app filtra trincas crescentes e decrescentes e evita repetições imediatas. |
| Jogos | Conta Nintendo | 8–20 | A [Conta Nintendo](https://pt-americas-support.nintendo.com/app/answers/detail/a_id/26556/c/495) pede dois dos três grupos (letras, números e pontuação) e proíbe três caracteres iguais seguidos. Maiúsculas e minúsculas fazem parte de um só grupo. |
| Jogos | Conta EA | 8–16 | A orientação da [Conta EA](https://help.ea.com/pt-br/articles/security-and-rules/secure-your-ea-account/) indica maiúsculas e minúsculas e recomenda misturar letras, números e símbolos. O app usa as quatro classes. |
| Empresas e nuvem | Microsoft Entra ID | 8–256 | A política geral de nuvem do [Microsoft Entra ID](https://learn.microsoft.com/pt-br/entra/identity/authentication/concept-password-ban-bad-combined-policy) exige pelo menos três das quatro classes. Há exceções para educação e para identidades sincronizadas. |
| Empresas e nuvem | AWS IAM | 8–128 | A política padrão para usuários do [AWS IAM](https://docs.aws.amazon.com/pt_br/IAM/latest/UserGuide/id_credentials_passwords_account-policy.html) exige três classes ou mais. A organização pode personalizá-la. |
| Empresas e nuvem | RDS · MySQL | 8–41 | Senha principal para MySQL e MariaDB no [Amazon RDS](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/USER_CreateDBInstance.Settings.html). O gerador exclui barra, aspas duplas, espaço e arroba, e inclui as quatro classes por escolha do app. |
| Empresas e nuvem | RDS · PostgreSQL | 8–128 | Senha principal para PostgreSQL e SQL Server no [Amazon RDS](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/USER_CreateDBInstance.Settings.html). O perfil adota as mesmas exclusões e quatro classes. |
| Regras especiais | Início com letra | 8–16 | O [exemplo configurável do IBM HMC](https://www.ibm.com/docs/en/module_1707928542006/pdf/HMCVersion2141-15May2024.pdf#page=1591) começa com letra e pede número e símbolo. O perfil reproduz o formato do exemplo. |

¹ O teto de 128 para GitHub e Conta Apple é do gerador. As fontes consultadas para esses dois serviços descrevem os mínimos.

² Para Google, o piso de 12 é uma recomendação e 64 é o teto escolhido pelo app. A faixa não representa limites obrigatórios da conta.

## Perfis gerais do aplicativo

| Categoria | Perfil | Caracteres | Ao abrir | Composição |
| --- | --- | ---: | ---: | --- |
| Uso diário | Recomendada | 15–128 | 24 | Pelo menos um caractere de cada classe. |
| Uso diário | Personalizada | 4–256 | 24 | Mínimos por classe, exclusões, início com letra, classes distintas e repetições. |
| Uso diário | Fácil de transcrever | 15–128 | 24 | Letras e números, sem repetições imediatas e sem caracteres parecidos por padrão. |
| Sem símbolos | Letras e números | 8–128 | 24 | Maiúsculas, minúsculas e números. |
| Regras especiais | Dois de cada tipo | 8–128 | 24 | Pelo menos dois caracteres de cada classe e nenhuma repetição imediata. |
| Regras especiais | Senha longa | 32–256 | 48 | Quatro classes, para serviços com limites mais altos. |

## Personalização

- As classes são maiúsculas de A a Z, minúsculas de a a z, números de 0 a 9 e símbolos. O app usa ASCII imprimível sem espaços para manter a contagem e a digitação previsíveis. Sites que exigem Unicode, espaços, prefixos fixos ou formatos próprios podem exigir outra solução.
- Uma classe desmarcada fica proibida. Uma classe marcada com mínimo zero é opcional. Os mínimos disponíveis vão de 0 a 3. O mínimo de classes distintas se aplica ao resultado completo.
- Em **Símbolos aceitos pelo site**, digite apenas a pontuação permitida, por exemplo `!@#$`. O campo de exclusão trata cada caractere literalmente. O app remove duplicatas antes de sortear.
- **Personalizar** copia os ajustes básicos para o perfil editável. Regras especiais do serviço deixam de valer, incluindo filtros de sequências, a contagem conjunta de letras da Nintendo e condições alternativas. Ao partir do PayPal, o app usa um número obrigatório como opção compatível.
- O filtro de caracteres parecidos retira `0O1Ilio|!5S2Z8B`. Em um PIN, ele também reduz o conjunto de dígitos. Prefira manter todos os dígitos se conseguir distingui-los.

## Como interpretar a força

O programa conta as combinações válidas com inteiros de precisão arbitrária. Cada senha recebe um índice único, sorteado com [RandomNumberGenerator.GetBytes](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.randomnumbergenerator.getbytes) e amostragem por rejeição. Não há redução por módulo sobre uma faixa incompatível, nem posições fixas para caracteres obrigatórios. A condição de começo por letra é aplicada somente quando selecionada.

O número mostrado é a parte inteira do logaritmo na base 2 da quantidade de resultados equiprováveis. As faixas são convenções do app. A classificação é limitada abaixo de 50 bits, moderada de 50 a 79, forte de 80 a 111 e muito forte a partir de 112. O perfil inicial de 24 caracteres resulta em **148 bits**. Para PINs e CAIXA o app aplica filtros adicionais depois do sorteio e mostra só a classificação limitada. Para o Zoom, o símbolo ≥ indica um limite inferior. O cálculo conta um subconjunto permitido de letras e números sem cada terceira letra ou dígito, de modo que nenhuma trinca em sequência seja possível. O gerador pode sortear outras combinações que também passem no filtro. O indicador não estima tempo para descobrir uma senha nem garante a segurança da conta.

Aumentar o tamanho costuma ser a forma mais simples de ampliar o conjunto de possibilidades. Use uma senha diferente por conta, prefira um gerenciador e ative autenticação em duas etapas.
