# Chave Forte

Gerador de senhas para Windows 10 e 11, em português. Escolha um dos **24 perfis** nas sete categorias ou adapte as regras ao formulário que está usando. O app gera a senha no computador, sem cadastro, histórico ou consulta a serviços externos.

**[Baixar o projeto em ZIP](https://github.com/victorstgap03-beep/chave-forte-windows/archive/refs/heads/main.zip)** · [Gerar o executável no GitHub](https://github.com/victorstgap03-beep/chave-forte-windows/actions/workflows/windows.yml) · [Regras e fontes](docs/Perfis.md)

## Abrir no Windows

1. Baixe o ZIP e escolha **Extrair Tudo**. Abra a pasta que contém `Compilar.cmd`.
2. Dê dois cliques em **Compilar.cmd**. O script usa o compilador do .NET Framework do Windows para verificar os perfis, compilar o app e carregar a interface em modo de teste. Se alguma etapa falhar, a janela exibe a mensagem.
3. Depois dos testes, o Chave Forte abre. Nas próximas vezes, execute **`bin\ChaveForte.exe`**. Você pode copiar apenas esse arquivo para outra pasta do computador.

O projeto usa WPF e [.NET Framework 4.8 ou 4.8.1](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-and-server). O script não instala componentes, não pede privilégios de administrador e não faz downloads. A pasta extraída precisa permitir gravação. Em um computador corporativo, respeite as regras de execução da organização. Este projeto não inclui certificado de assinatura de código.

### Obter um ZIP só com o executável e sua soma de verificação

Com acesso de escrita, abra [Compilar e testar o Chave Forte](https://github.com/victorstgap03-beep/chave-forte-windows/actions/workflows/windows.yml), selecione **Run workflow**, mantenha a branch `main` e confirme. Após a conclusão com sucesso, abra a execução e baixe **ChaveForte-Windows** na seção **Artifacts**. O GitHub exige uma sessão iniciada para baixar o artefato, que fica disponível por até 30 dias. [Instruções oficiais de download](https://docs.github.com/pt/actions/how-tos/manage-workflow-runs/download-workflow-artifacts)

Extraia o ZIP e abra `ChaveForte.exe`. Para conferir o arquivo, abra o PowerShell na pasta extraída, execute `Get-FileHash .\ChaveForte.exe -Algorithm SHA256` e compare com o resumo da execução. Recompilações podem produzir somas diferentes.

## Escolher uma senha

O perfil **Recomendada** começa com 24 caracteres aleatórios. Alterar uma regra descarta o resultado atual e gera outro. Use **Copiar senha** e guarde a senha em um gerenciador antes de sair. Cada conta deve ter sua própria senha.

| Categoria | Quando usar |
| --- | --- |
| Uso diário | Senha recomendada, regras personalizadas ou caracteres fáceis de distinguir. |
| PIN numérico | Campos restritos a 4, 6 ou 8 dígitos, incluindo os formatos de acesso do Itaú e do BB. |
| Sem símbolos | Formulários que aceitam apenas letras e números, incluindo acesso CAIXA. |
| Sites e serviços | Google, Netflix, GitHub, PayPal, Conta Apple, gov.br e Zoom. |
| Jogos | Conta Nintendo e Conta EA. |
| Empresas e nuvem | Microsoft Entra ID, AWS IAM e senhas principais do Amazon RDS. |
| Regras especiais | Início com letra, dois caracteres de cada tipo ou senha longa. |

**Exemplo de regra personalizada.** Para um site que aceita 18 caracteres, exige duas maiúsculas e um número e só permite os símbolos `!@#`, abra **Personalizada**. Use tamanho 18, mínimo 2 para as maiúsculas, mínimo 1 para números e mínimo 0 para as outras classes permitidas. Em **Símbolos aceitos pelo site**, digite `!@#`. Se o site exigir um símbolo, mude também o mínimo dessa classe para 1.

O gerador não consegue consultar o histórico da conta nem as listas internas de bloqueio do site. Confira o texto do formulário. Um PIN curto serve para os campos que o exigem. [Tabela completa das regras, fontes e limitações](docs/Perfis.md)

## Privacidade e atalhos

A senha começa oculta. **Mostrar** revela o resultado por 15 segundos ou até a janela perder o foco. **Limpar** descarta o resultado. O programa procura remover a sua cópia da área de transferência após 30 segundos, ao trocar a senha ou ao fechar a janela. Preserva conteúdo copiado em seguida.

O app usa a [marca de exclusão do Windows](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats#cloud-clipboard-and-clipboard-history-formats) para solicitar que a cópia não entre no histórico nem na sincronização em nuvem. Outros programas, inclusive gerenciadores de área de transferência, ainda podem ler o texto. Uma interrupção do app pode impedir a limpeza. O programa não garante apagar da memória todas as cópias internas de uma string. Os links das fontes só abrem no navegador por escolha do usuário.

| Ação | Teclas |
| --- | --- |
| Buscar perfil | Ctrl + F |
| Gerar outra senha | Ctrl + G |
| Mostrar ou ocultar | Ctrl + M |
| Ocultar | Esc |
| Copiar o resultado | Ctrl + Shift + C |
| Descartar | Ctrl + L |

## Compilar e testar

Em um terminal do Windows, execute `.\Compilar.cmd --somente-testar` a partir desta pasta. A compilação usa o compilador C# do .NET Framework e arquivos do próprio Windows. Não depende de pacotes NuGet. Consulte o [roteiro de testes no Windows](docs/Testes.md) para o que é verificado e para as interações que exigem um desktop.

Se a janela de preparação indicar componentes ausentes, verifique a instalação do .NET Framework 4.8 ou use o pacote portátil gerado no GitHub. Se houver um erro ao gravar em `bin`, feche a cópia anterior e extraia o ZIP em uma pasta pessoal com permissão de escrita.
