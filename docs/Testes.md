# Verificação no Windows

## Verificações incluídas

Abra um terminal na raiz do projeto e execute `.\Compilar.cmd --somente-testar`. O comando deve retornar código zero e gerar `bin\ChaveForte.exe`. O script para na primeira falha e não inicia a interface normal no modo de teste.

1. Compila o programa de testes em `obj\Verificar.exe`.
2. Testa os 24 perfis, 187 pares de tamanho e configuração, limites de tamanho, filtros de PIN, CAIXA e Zoom, exclusões, mínimos e regras impossíveis. Um validador separado compara o sorteio por índice com uma enumeração de 792 políticas em um alfabeto de quatro caracteres. Ao todo são 202.752 possibilidades enumeradas. Há também testes com bytes controlados para o caminho de rejeição do sorteio. Esses bytes só existem no programa de testes.
3. Compila a janela WPF e incorpora o XAML e o manifesto ao executável.
4. Executa `obj\ChaveForte.exe --verificar` em uma thread STA. Esse modo carrega o XAML, vincula os controles, alterna perfis, testa mostrar e ocultar, busca sem acentos, personalização e invalidação de cópia. Não coloca uma senha na área de transferência. O script só copia o programa para `bin` quando todas as verificações terminam com sucesso.

Os testes não imprimem os resultados de geração. O programa normal não grava arquivos de diagnóstico. Os testes de repetição e de contagem não substituem a avaliação da fonte de aleatoriedade do sistema operacional.

## Testes com a janela visível

Use dados descartáveis e não reutilize os resultados em contas reais.

| Ação | Resultado esperado |
| --- | --- |
| Abrir sem internet. | Perfil Recomendada, 24 caracteres ocultos e indicador de 148 bits. |
| Usar Ctrl+F, digitar `itau` e pressionar Enter. | Perfil Itaú, exatamente 6 dígitos, tamanho fixo e aviso sobre PIN. |
| Procurar `gov.br`, ativar Mostrar e aguardar 15 segundos. | A senha contém as quatro classes e volta a ficar oculta. |
| Mostrar outra vez e alternar para o Bloco de Notas. | O conteúdo do gerador volta a ficar oculto. |
| Ajustar GitHub para 14 e depois 15. | A minúscula e o número obrigatórios passam a opcionais aos 15. |
| Selecionar Conta Nintendo. | Letras maiúsculas e minúsculas pertencem ao mesmo grupo. A senha tem pelo menos dois grupos entre letras, números e pontuação. |
| Selecionar Zoom. | Senha com maiúsculas, minúsculas e número. O indicador de bits começa com ≥ porque o cálculo é conservador. |
| Abrir Personalizada e exigir três de cada classe com tamanho 8. | Mensagem de erro, resultado anterior descartado e cópia desabilitada. |
| Ajustar para 20 e aceitar somente `!@` como símbolos. | O resultado atende aos mínimos e não inclui outros símbolos. |
| Excluir todos os símbolos permitidos mantendo essa classe ativa. | O app explica por que não é possível gerar. |
| Gerar, copiar e colar imediatamente no Bloco de Notas. | O texto colado é igual ao revelado. Após 30 s, uma nova colagem não reapresenta aquela senha se o Windows permitiu a limpeza. |
| Copiar uma senha e logo em seguida copiar um texto diferente em outro app. | Após 30 s o segundo texto continua disponível. |
| Copiar, fechar normalmente e tentar colar. | O app tenta limpar a própria cópia ao encerrar. |
| Descartar com Ctrl+L e gerar com Ctrl+G. | Primeiro a cópia é desabilitada. Depois o novo resultado está disponível e oculto. |
| Verificar 100%, 125% e 150% de escala, com a janela maximizada e reduzida. | Busca, lista, rolagem, regras e botões continuam acessíveis. |

Ao terminar, feche o documento de teste sem salvar e remova eventuais cópias de gerenciadores externos. O Windows pode impedir a limpeza enquanto outro aplicativo bloqueia a área de transferência.
